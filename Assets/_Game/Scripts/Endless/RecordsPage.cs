using ShadowStrike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// The trophy wall: the furthest run writ large, the best of each figure, the best with each weapon, and the
    /// five bosses, which stay in the dark until they have fallen once.
    /// </summary>
    public class RecordsPage : MonoBehaviour
    {
        [SerializeField] private TMP_Text distance;
        [SerializeField] private TMP_Text zone;
        [SerializeField] private TMP_Text kills;
        [SerializeField] private TMP_Text bosses;
        [Tooltip("In the order of Weapon.All.")]
        [SerializeField] private TMP_Text[] weapons = new TMP_Text[0];
        [SerializeField] private Image[] weaponIcons = new Image[0];
        [Tooltip("In the order of EndlessProgress.Bosses.")]
        [SerializeField] private Image[] faces = new Image[0];
        [SerializeField] private TMP_Text[] names = new TMP_Text[0];
        [SerializeField] private TMP_Text[] times = new TMP_Text[0];

        private void OnEnable()
        {
            distance.text = $"{EndlessProgress.BestDistance:N0}<size=45%> m</size>";
            zone.text = EndlessProgress.BestZone.ToString();
            kills.text = EndlessProgress.BestKills.ToString();
            bosses.text = EndlessProgress.BestBosses.ToString();
            for (int i = 0; i < weapons.Length; i++)
            {
                int best = EndlessProgress.BestWith(Weapon.All[i]);
                weapons[i].text = best > 0 ? $"{best:N0} m" : "-";
                weaponIcons[i].color = best > 0 ? UITheme.Gold : UITheme.Empty;
            }
            for (int i = 0; i < faces.Length; i++)
            {
                float best = EndlessProgress.FastestKill(EndlessProgress.Bosses[i]);
                bool beaten = best > 0f;
                faces[i].color = beaten ? Color.white : new Color(0.17f, 0.15f, 0.18f, 1f);
                names[i].text = beaten ? EndlessProgress.Bosses[i] : "? ? ?";
                names[i].color = beaten ? UITheme.Text : UITheme.Muted;
                times[i].text = beaten ? $"{best:0.0} s" : string.Empty;
            }
        }
    }
}
