using System.Collections.Generic;
using ShadowStrike.Endless;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// The buff tree. A tab for each school; in it the cards hang from one trunk by rarity, fusions last. A card
    /// never offered stays a question mark, one only seen is dim, one taken is bright. Tap one to read it.
    /// </summary>
    public class CodexPage : MonoBehaviour
    {
        private const int Across = 3;
        private const float NodeWide = 312f, NodeTall = 140f, Gap = 18f, HeadTall = 62f;

        [SerializeField] private RectTransform content;
        [SerializeField] private Button node;
        [SerializeField] private TMP_Text header;
        [SerializeField] private Image link;
        [SerializeField] private Button[] tabs = new Button[0]; // the schools of CardCatalog, then everything else
        [SerializeField] private Image[] tabMarks = new Image[0];
        [SerializeField] private TMP_Text count;
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private TMP_Text detailKind;
        [SerializeField] private TMP_Text detailText;

        private static readonly CardSchool[] Schools =
            { CardSchool.Shadow, CardSchool.Blade, CardSchool.Storm, CardSchool.Body, CardSchool.Venom, CardSchool.Spirit };

        private readonly List<GameObject> _made = new List<GameObject>();
        private int _tab;
        private float _down;
        private Loadout _run; // the run under way, when the tree is opened from its pause screen

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;
                tabs[i].onClick.AddListener(() => Show(tab));
            }
        }

        private void OnEnable() => Show(_tab);

        private void Show(int tab)
        {
            _tab = tab;
            _run = FindAnyObjectByType<Loadout>();
            foreach (GameObject made in _made) Destroy(made);
            _made.Clear();
            for (int i = 0; i < tabMarks.Length; i++) tabMarks[i].enabled = i == tab;
            _down = 0f;

            if (tab < Schools.Length)
            {
                CardSchool school = Schools[tab];
                foreach (CardRarity rarity in new[] { CardRarity.Common, CardRarity.Rare, CardRarity.Epic, CardRarity.Mastery, CardRarity.Fusion })
                {
                    Row(rarity == CardRarity.Fusion ? "FUSIONS" : rarity.ToString().ToUpperInvariant(), CardCatalog.ColourOf(rarity),
                        System.Array.FindAll(CardCatalog.All, c => c.School == school && c.Rarity == rarity));
                }
            }
            else
            {
                Row("SUPERS", CardCatalog.ColourOf(CardRarity.Epic), System.Array.FindAll(CardCatalog.All, c => c.School == CardSchool.Super));
                Row("DASH FORMS  -  from shrines", CardCatalog.ColourOf(CardSchool.Dash), CardCatalog.DashForms);
                Row("RELICS  -  from bosses", CardCatalog.ColourOf(CardRarity.Relic), CardCatalog.Relics);
            }

            content.sizeDelta = new Vector2(content.sizeDelta.x, _down + 30f);
            content.anchoredPosition = Vector2.zero;
            Count();
            Describe(null);
        }

        private void Row(string title, Color colour, CardInfo[] cards)
        {
            if (cards.Length == 0) return;
            TMP_Text head = Make(header, new Vector2(0f, -_down - HeadTall * 0.5f));
            head.text = title;
            head.color = colour;
            _down += HeadTall;

            for (int first = 0; first < cards.Length; first += Across)
            {
                int here = Mathf.Min(Across, cards.Length - first);
                float middle = -_down - NodeTall * 0.5f;
                float span = (here - 1) * (NodeWide + Gap);
                // The trunk comes down to this row, and its branch runs out to the cards.
                Line(new Vector2(0f, -_down + Gap * 0.5f), new Vector2(6f, Gap + 8f), colour);
                if (here > 1) Line(new Vector2(0f, middle), new Vector2(span, 6f), colour);
                for (int i = 0; i < here; i++) Node(cards[first + i], new Vector2(i * (NodeWide + Gap) - span * 0.5f, middle));
                _down += NodeTall + Gap;
            }
        }

        private void Line(Vector2 at, Vector2 size, Color colour)
        {
            Image line = Make(link, at);
            line.rectTransform.sizeDelta = size;
            line.color = new Color(colour.r, colour.g, colour.b, 0.55f);
            line.transform.SetAsFirstSibling();
        }

        private void Node(CardInfo card, Vector2 at)
        {
            Button button = Make(node, at);
            bool seen = CardLog.Seen(card.Name), used = CardLog.Used(card.Name);
            TMP_Text[] words = button.GetComponentsInChildren<TMP_Text>(true);
            Image edge = button.transform.Find("Edge").GetComponent<Image>();

            int rank = Held(card);
            words[0].text = seen ? card.Name : "? ? ?";
            words[0].color = used || rank > 0 ? UITheme.Text : UITheme.Muted;
            words[1].text = rank > 0 ? card.Ranks > 1 ? $"OWNED {rank}/{card.Ranks}" : "OWNED"
                : card.Needs.Length > 0 ? Recipe(card) : used ? "TAKEN" : seen ? "SEEN" : "NOT FOUND";
            words[1].color = rank > 0 ? CardCatalog.ColourOf(card.School) : used ? UITheme.Gold : UITheme.Muted;
            Color rarity = CardCatalog.ColourOf(card.Rarity);
            edge.color = seen ? new Color(rarity.r, rarity.g, rarity.b, used ? 1f : 0.45f) : new Color(0.4f, 0.4f, 0.45f, 0.35f);
            if (rank > 0) edge.rectTransform.sizeDelta = new Vector2(edge.rectTransform.sizeDelta.x, 14f); // a heavier line for what is in hand
            button.onClick.AddListener(() => Describe(card));
        }

        private int Held(CardInfo card) => _run != null ? _run.RankOf(card) : 0;

        private static string Recipe(CardInfo card) =>
            string.Join(" + ", System.Array.ConvertAll(card.Needs, n => CardLog.Seen(n) ? n : "?"));

        private void Describe(CardInfo card)
        {
            if (card == null)
            {
                detailName.text = "TAP A CARD";
                detailName.color = UITheme.Muted;
                detailKind.text = string.Empty;
                detailText.text = _run != null ? "Cards marked OWNED are yours in this run." : "Bright cards are ones you have taken.";
                return;
            }
            bool seen = CardLog.Seen(card.Name);
            detailName.text = seen ? card.Name : "? ? ?";
            detailName.color = CardCatalog.ColourOf(card.School);
            int held = Held(card);
            detailKind.text = $"{card.Rarity.ToString().ToUpperInvariant()}  -  {CardCatalog.NameOf(card.School)}";
            if (held > 0) detailKind.text += card.Ranks > 1 ? $"  -  YOUR RANK: {held}" : "  -  YOURS";
            detailKind.color = CardCatalog.ColourOf(card.Rarity);
            string text;
            if (!seen)
            {
                text = card.Needs.Length > 0 ? $"Get {Recipe(card)} in the same run."
                    : card.Rarity == CardRarity.Mastery ? $"Get three {CardCatalog.NameOf(card.School)} cards in one run."
                    : "You have not been offered this card yet.";
            }
            else
            {
                var ranks = new List<string>();
                for (int rank = 1; rank <= card.Ranks; rank++) ranks.Add(card.Ranks > 1 ? $"{rank}.  {card.Text(rank)}" : card.Text(rank));
                text = string.Join("\n", ranks);
                if (card.Needs.Length > 0) text += $"\nMade from {Recipe(card)}";
            }
            detailText.text = text;
        }

        private void Count()
        {
            int seen = 0, all = 0;
            foreach (CardInfo[] set in new[] { CardCatalog.All, CardCatalog.DashForms, CardCatalog.Relics })
            {
                foreach (CardInfo card in set)
                {
                    all++;
                    if (CardLog.Seen(card.Name)) seen++;
                }
            }
            count.text = $"FOUND {seen} OF {all}";
        }

        private T Make<T>(T template, Vector2 at) where T : Component
        {
            T made = Instantiate(template, content);
            made.gameObject.SetActive(true);
            var rect = (RectTransform)made.transform;
            rect.pivot = new Vector2(0.5f, 0.5f); // places are given by their middles
            rect.anchoredPosition = at;
            _made.Add(made.gameObject);
            return made;
        }
    }
}
