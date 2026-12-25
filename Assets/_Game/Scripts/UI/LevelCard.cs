using ShadowStrike.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>One entry in level select. The builder makes a template that the menu clones.</summary>
    public class LevelCard : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text numberLabel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private GameObject starRow;
        [SerializeField] private Image[] stars;
        [SerializeField] private GameObject lockIcon;

        public Button Button => button;

        public void Show(LevelEntry entry, bool unlocked, bool isCurrent, int starCount)
        {
            numberLabel.text = entry.levelNumber.ToString("D2");
            numberLabel.color = unlocked ? UITheme.Text : UITheme.Muted;
            titleLabel.text = unlocked ? entry.displayTitle : "Locked";
            titleLabel.color = unlocked ? UITheme.Text : UITheme.Muted;
            background.color = isCurrent ? new Color(1f, 0.55f, 0.5f, 1f) : unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
            button.interactable = unlocked;
            starRow.SetActive(unlocked);
            lockIcon.SetActive(!unlocked);

            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].color = i < starCount ? UITheme.Gold : UITheme.Background;
            }
        }
    }
}
