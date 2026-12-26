using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>Draws lightning jumping from one guard to another. Each arc lasts a blink and is used again.</summary>
    public class Lightning : MonoBehaviour
    {
        private const float Life = 0.18f;
        private const int Points = 7;
        public const float Height = 1.1f; // every arc is drawn this far above the points it is given

        [SerializeField] private Material material;
        [SerializeField] private AudioClip zap;

        private sealed class Spark { public LineRenderer Line; public Vector3 From, To; public float Left, Width; }

        private readonly List<Spark> _sparks = new List<Spark>();
        private AudioSource _audio;
        private float _quiet;

        private void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
        }

        public void Arc(Vector3 from, Vector3 to, float width = 1f)
        {
            Spark spark = _sparks.Find(s => s.Left <= 0f);
            if (spark == null) _sparks.Add(spark = new Spark { Line = CreateLine() });
            spark.From = from + Vector3.up * Height;
            spark.To = to + Vector3.up * Height;
            spark.Left = Life;
            spark.Width = width;
            spark.Line.enabled = true;
            Crackle(spark);
            Zap();
        }

        // Several at once make one sound.
        private void Zap()
        {
            if (zap == null || _quiet > 0f) return;
            _quiet = 0.08f;
            _audio.PlayOneShot(zap, 0.5f);
        }

        private void Update()
        {
            _quiet -= Time.deltaTime;
            foreach (Spark spark in _sparks)
            {
                if (spark.Left <= 0f) continue;
                spark.Left -= Time.deltaTime;
                if (spark.Left <= 0f) spark.Line.enabled = false;
                else Crackle(spark);
            }
        }

        private static void Crackle(Spark spark)
        {
            for (int i = 0; i < Points; i++)
            {
                float along = i / (Points - 1f);
                Vector3 stray = i == 0 || i == Points - 1 ? Vector3.zero : Random.insideUnitSphere * 0.28f;
                spark.Line.SetPosition(i, Vector3.Lerp(spark.From, spark.To, along) + stray);
            }
            spark.Line.widthMultiplier = 0.16f * spark.Width * Mathf.Clamp01(spark.Left / Life + 0.25f);
        }

        private LineRenderer CreateLine()
        {
            var obj = new GameObject("Arc");
            obj.transform.SetParent(transform, false);
            LineRenderer line = obj.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = Points;
            line.useWorldSpace = true;
            line.numCornerVertices = 0;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }
}
