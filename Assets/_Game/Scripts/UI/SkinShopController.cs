using ShadowStrike.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// The menu's skins page. A tap on a card only shows that skin on the stage; the button below buys it or
    /// puts it on, so that no coins go by accident.
    /// </summary>
    public class SkinShopController : MonoBehaviour
    {
        [SerializeField] private MenuStage stage;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private Button openButton;
        [SerializeField] private TMP_Text openDetailLabel;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private TMP_Text[] cardStates;
        [SerializeField] private Image[] cardBackgrounds;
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
                bool bought = !SkinShop.Owns(_shown);
                bool done = SkinShop.BuyOrWear(_shown);
                UiSounds.Play(!done ? UiSound.Refuse : bought ? UiSound.Buy : UiSound.Tap);
                Refresh();
            });
        }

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
            stage.Show(_shown, shopPanel.activeSelf);
            openDetailLabel.text = SkinShop.Names[SkinShop.Worn];
            coinsLabel.text = Wallet.Balance.ToString();
            for (int i = 0; i < cardButtons.Length; i++)
            {
                bool worn = SkinShop.Worn == i;
                cardStates[i].text = worn ? "WORN" : SkinShop.Owns(i) ? "OWNED" : $"{SkinShop.Prices[i]} COINS";
                cardStates[i].color = worn ? UITheme.Gold : UITheme.Muted;
                cardBackgrounds[i].color = i == _shown ? UITheme.Crimson : UITheme.PanelRaised;
            }
            bool owned = SkinShop.Owns(_shown), wearing = SkinShop.Worn == _shown;
            int missing = SkinShop.Prices[_shown] - Wallet.Balance;
            wearLabel.text = wearing ? "WEARING" : owned ? "WEAR" : missing > 0 ? $"{missing} MORE COINS NEEDED" : $"BUY FOR {SkinShop.Prices[_shown]} COINS";
            wearButton.interactable = !wearing;
        }
    }
}
