using ShadowStrike.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>The main menu's super-attack shop: buy with coins, equip one.</summary>
    public class SuperShopController : MonoBehaviour
    {
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private Button openButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private TMP_Text[] cardStates;
        [Tooltip("Lit on the one equipped.")]
        [SerializeField] private Image[] cardMarks;

        private void Awake()
        {
            openButton.onClick.AddListener(() => Show(true));
            backButton.onClick.AddListener(() => Show(false));
            for (int i = 0; i < cardButtons.Length; i++)
            {
                var type = (SuperType)i;
                cardButtons[i].onClick.AddListener(() =>
                {
                    bool bought = !SuperShop.Owns(type);
                    if (SuperShop.BuyOrEquip(type)) UiSounds.Play(bought ? UiSound.Buy : UiSound.Tap);
                    Refresh();
                });
            }
        }

        private void Start() => Refresh();

        private void Show(bool shop)
        {
            shopPanel.SetActive(shop);
            mainPanel.SetActive(!shop);
            Refresh();
        }

        public void Refresh()
        {
            coinsLabel.text = Wallet.Balance.ToString();
            for (int i = 0; i < cardButtons.Length; i++)
            {
                var type = (SuperType)i;
                bool owned = SuperShop.Owns(type);
                bool equipped = SuperShop.Equipped == type;
                cardStates[i].text = equipped ? "EQUIPPED" : owned ? "EQUIP" : SuperShop.Prices[i].ToString();
                cardStates[i].color = equipped || !owned ? UITheme.Gold : UITheme.Text;
                cardMarks[i].enabled = equipped;
                cardButtons[i].interactable = owned || Wallet.Balance >= SuperShop.Prices[i];
            }
        }
    }
}
