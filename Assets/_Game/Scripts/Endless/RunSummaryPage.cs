using ShadowStrike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.Endless
{
    /// <summary>What a run came to.</summary>
    public struct RunResult
    {
        public int Distance, BestDistance, Zone, Kills, Bosses, Coins;
        public bool BestKills, BestBosses, BestZone;
        public string Felled; // by what
        public bool Hard;
        public bool IsRecord => Distance > BestDistance;
    }

    /// <summary>The end of a run: the distance counts up, then the rest lands beat by beat.</summary>
    public class RunSummaryPage : MonoBehaviour
    {
        private const float CountSeconds = 0.9f;
        private const float Beat = 0.16f;

        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text felled;
        [SerializeField] private TMP_Text distance;
        [SerializeField] private TMP_Text best;
        [SerializeField] private Image bestBar;
        [Tooltip("Zone, kills, bosses.")]
        [SerializeField] private TMP_Text[] figures = new TMP_Text[0];
        [SerializeField] private GameObject[] medals = new GameObject[0];
        [SerializeField] private TMP_Text coins;
        [Tooltip("What springs in after the count, one after another.")]
        [SerializeField] private CanvasGroup[] beats = new CanvasGroup[0];

        private RunResult _run;
        private float _age;
        private int _landed;

        public void Fill(RunResult run)
        {
            _run = run;
            title.text = run.IsRecord ? "NEW RECORD" : "FALLEN";
            title.color = run.IsRecord ? UITheme.Gold : UITheme.Text;
            felled.text = string.IsNullOrEmpty(run.Felled) ? string.Empty : $"Defeated by {run.Felled}";
            if (run.Hard) felled.text += felled.text.Length > 0 ? "  -  HARD" : "HARD";
            best.text = run.IsRecord ? run.BestDistance > 0 ? $"{run.Distance - run.BestDistance:N0} m past your record" : string.Empty : $"Your best: {run.BestDistance:N0} m";
            figures[0].text = run.Zone.ToString();
            figures[1].text = run.Kills.ToString();
            figures[2].text = run.Bosses.ToString();
            medals[0].SetActive(run.BestZone);
            medals[1].SetActive(run.BestKills);
            medals[2].SetActive(run.BestBosses);
            coins.text = $"+{run.Coins}";
        }

        private void OnEnable()
        {
            _age = 0f;
            _landed = 0;
            Show();
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            Show();
        }

        private void Show()
        {
            float t = Mathf.Clamp01(_age / CountSeconds), eased = 1f - (1f - t) * (1f - t) * (1f - t);
            int now = Mathf.RoundToInt(_run.Distance * eased);
            distance.text = $"{now:N0}<size=45%> m</size>";
            int goal = Mathf.Max(1, Mathf.Max(_run.BestDistance, _run.Distance));
            bestBar.fillAmount = (float)now / goal;
            for (int i = 0; i < beats.Length; i++)
            {
                float land = Mathf.Clamp01((_age - CountSeconds - i * Beat) / 0.2f);
                beats[i].alpha = land;
                beats[i].transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, land * (2f - land));
                if (land <= 0f || _landed > i) continue;
                _landed = i + 1;
                UiSounds.Play(i == beats.Length - 1 && _run.Coins > 0 ? UiSound.Buy : UiSound.Tap);
            }
        }
    }
}
