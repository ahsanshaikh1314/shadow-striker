using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>A patch of smoke that hides the player for a few seconds. The floor under it shows how far it reaches.</summary>
    public class SmokeCloud : MonoBehaviour
    {
        private const float Radius = 1.6f;
        private const float FadeSeconds = 0.9f;

        private HidingSpot _spot;
        private AttackTelegraph _floor;
        private ParticleSystem _smoke;
        private float _left;

        public static SmokeCloud Create(Transform parent, Material floorMaterial)
        {
            var obj = new GameObject("SmokeCloud") { tag = GameTagsAndLayers.TagHidingSpot };
            obj.transform.SetParent(parent, false);
            obj.SetActive(false);
            SphereCollider area = obj.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = Radius;
            SmokeCloud cloud = obj.AddComponent<SmokeCloud>();
            cloud._spot = obj.AddComponent<HidingSpot>();
            cloud._floor = AttackTelegraph.Create("SmokeCloud_Floor", floorMaterial);
            EffectArt art = EffectArt.Get();
            if (art != null) cloud._smoke = SoftSmoke.Rise(obj.transform, art.smoke, Radius * 1.7f, 13f, new Color(0.42f, 0.46f, 0.58f, 0.75f), round: true);
            return cloud;
        }

        public void Spread(Vector3 at, float seconds)
        {
            Clear();
            at.y = 0f;
            transform.position = at;
            _left = seconds;
            gameObject.SetActive(true);
            _floor.Disc(at, Radius);
            _floor.transform.position = at + Vector3.up * 0.05f;
            if (_smoke != null)
            {
                _smoke.Clear();
                _smoke.Play();
            }
            CharacterVfxHelper.SpawnSmokePuff(at, new Color(0.30f, 0.33f, 0.42f, 1f), 8, 0.55f);
        }

        public void Clear()
        {
            _spot.ForceEvictOccupant();
            _floor.Hide();
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;
            _left -= Time.deltaTime;
            // It stops rising a little before the end, so that the last of it has thinned when the hiding stops.
            if (_smoke != null && _left <= FadeSeconds && _smoke.isEmitting) _smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_left <= 0f) Clear();
        }
    }
}
