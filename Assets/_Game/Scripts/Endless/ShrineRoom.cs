using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// A quiet room before the boss. The storm holds its breath while the player picks one of three
    /// offerings: health, a stronger card, or another way to dash.
    /// </summary>
    public class ShrineRoom : MonoBehaviour
    {
        [SerializeField] private RewardPedestal[] offers = new RewardPedestal[0];

        private EndlessProgressionController _progression;
        private ShadowStormController _storm;
        private EndlessRunManager _run;

        public bool HasChosen { get; private set; }

        private void Awake()
        {
            _progression = FindAnyObjectByType<EndlessProgressionController>();
            _storm = FindAnyObjectByType<ShadowStormController>();
            _run = FindAnyObjectByType<EndlessRunManager>();
        }

        public void Begin()
        {
            HasChosen = false;
            foreach (RewardPedestal offer in offers) offer.Withdraw();
        }

        /// <summary>The player has come in: hold the storm and lay out the offerings.</summary>
        public void Welcome()
        {
            if (_storm != null && _run != null) _storm.Hold(_run.Config.shrineSeconds);
            EndlessEvents.RaiseStatusBanner("SHRINE: THE STORM WAITS");

            offers[0].Offer((int)RewardType.Heal, "HEAL", RewardPedestal.ColourOf(RewardType.Heal), () => Take(RewardType.Heal, offers[0]));

            CardInfo card = _progression != null ? _progression.CardToSharpen() : null;
            if (card != null)
            {
                offers[1].Offer(RewardPedestal.RankIcon, $"SHARPEN\n<size=62%>{card.Name}</size>", RewardPedestal.ColourOf(RewardType.RareCard), () =>
                {
                    CardInfo raised = _progression.Sharpen(card);
                    if (raised != null) EndlessEvents.RaiseStatusBanner($"{raised.Name} GROWS STRONGER");
                    else _progression.Give(RewardType.Experience, offers[1].transform.position);
                    Finish(offers[1]);
                });
            }
            else
            {
                offers[1].Offer((int)RewardType.Experience, "BIG XP", RewardPedestal.ColourOf(RewardType.Experience), () => Take(RewardType.Experience, offers[1]));
            }
            CardInfo form = _progression != null ? _progression.DashToOffer() : null;
            if (form != null)
            {
                offers[2].Offer((int)RewardType.Focus, $"NEW DASH\n<size=62%>{form.Name}</size>", RewardPedestal.ColourOf(RewardType.Focus), () =>
                {
                    _progression.TakeDash(form);
                    Finish(offers[2]);
                });
            }
            else
            {
                offers[2].Offer((int)RewardType.Focus, "FULL SUPER", RewardPedestal.ColourOf(RewardType.Focus), () => Take(RewardType.Focus, offers[2]));
            }
        }

        private void Take(RewardType reward, RewardPedestal from)
        {
            if (_progression != null) _progression.Give(reward, from.transform.position);
            Finish(from);
        }

        private void Finish(RewardPedestal taken)
        {
            HasChosen = true;
            foreach (RewardPedestal offer in offers)
            {
                if (offer == taken || !offer.IsOffering) continue;
                CharacterVfxHelper.SpawnSmokePuff(offer.transform.position + Vector3.up * 0.8f, new Color(0.5f, 0.55f, 0.65f, 1f), 6, 0.5f);
                offer.Withdraw();
            }
        }
    }
}
