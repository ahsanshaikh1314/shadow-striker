using ShadowStrike.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// The menu's skins page. A tap on a card only shows that skin on the stage; the button below buys it or
    /// puts it on, so that no coins go by accident. The card after the skins is the light blades, which go with
    /// any of them.
    /// </summary>
    public class SkinShopController : MonoBehaviour
    {
        [SerializeField] private MenuStage stage;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private TMP_Text[] cardStates;
        [Tooltip("Lit on the one being looked at.")]
        [SerializeField] private Image[] cardMarks;
        [SerializeField] private Button wearButton;
        [SerializeField] private TMP_Text wearLabel;

        private int _shown;

        private void Awake()
        {
            openButton.onClick.AddListener(() => Show(true));
            backButton.onClick.AddListener(() => Show(false));
            for (int i = 0; i < cardButtons.Length; i++)
            {
                int skin = i;
                cardButtons[i].onClick.AddListener(() =>
                {
                    _shown = skin;
                    Refresh();
                });
            }
            wearButton.onClick.AddListener(() =>
            {
                bool bought = !(OnBlades ? SkinShop.OwnsLightBlades : SkinShop.Owns(_shown));
                bool done = OnBlades ? SkinShop.BuyOrSwapLightBlades() : SkinShop.BuyOrWear(_shown);
                UiSounds.Play(!done ? UiSound.Refuse : bought ? UiSound.Buy : UiSound.Tap);
                Refresh();
            });
        }

        private bool OnBlades => _shown == SkinShop.Names.Length;

        private void Start()
        {
            _shown = SkinShop.Worn;
            Refresh();
        }

        private void Show(bool shop)
        {
            _shown = SkinShop.Worn;
            shopPanel.SetActive(shop);
            mainPanel.SetActive(!shop);
            GetComponent<MainMenuController>()?.RefreshSummary();
            Refresh();
        }

        /// <summary>Back to whatever is worn, after progress was wiped.</summary>
        public void Wear()
        {
            _shown = SkinShop.Worn;
            Refresh();
        }

        public void Refresh()
        {
            // Looking at the light blades shows them in the worn skin's hands, bought or not.
            stage.Show(OnBlades ? SkinShop.Worn : _shown, shopPanel.activeSelf, OnBlades || SkinShop.LightBlades);
            coinsLabel.text = Wallet.Balance.ToString();
            for (int i = 0; i < cardButtons.Length; i++)
            {
                bool blades = i == SkinShop.Names.Length;
                bool worn = blades ? SkinShop.LightBlades : SkinShop.Worn == i;
                bool owns = blades ? SkinShop.OwnsLightBlades : SkinShop.Owns(i);
                int price = blades ? SkinShop.LightBladesPrice : SkinShop.Prices[i];
                cardStates[i].text = worn ? "WORN" : owns ? "OWNED" : price.ToString();
                cardStates[i].color = worn ? UITheme.Gold : UITheme.Muted;
                cardMarks[i].enabled = i == _shown;
            }

            bool owned = OnBlades ? SkinShop.OwnsLightBlades : SkinShop.Owns(_shown);
            bool wearing = OnBlades ? SkinShop.LightBlades : SkinShop.Worn == _shown;
            int cost = OnBlades ? SkinShop.LightBladesPrice : SkinShop.Prices[_shown];
            int missing = cost - Wallet.Balance;
            // The blades can be put away again for steel; a skin is left only by wearing another.
            wearLabel.text = wearing ? (OnBlades ? "USE STEEL" : "WEARING") : owned ? "WEAR" : missing > 0 ? $"{missing} COINS SHORT" : $"BUY  {cost}";
            wearButton.interactable = OnBlades || !wearing;
        }
    }
}
