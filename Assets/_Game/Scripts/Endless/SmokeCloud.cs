using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>A patch of smoke that hides the player for a few seconds. The floor under it shows how far it reaches.</summary>
    public class SmokeCloud : MonoBehaviour
    {
        private const float Radius = 1.6f;
        private const int Puffs = 7;
        private const float FadeSeconds = 0.4f;

        private HidingSpot _spot;
        private AttackTelegraph _floor;
        private Transform[] _puffs;
        private float _left;
        private float _age;

        public static SmokeCloud Create(Transform parent, Material puffMaterial, Material floorMaterial)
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
            cloud._puffs = new Transform[Puffs];
            for (int i = 0; i < Puffs; i++)
            {
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(puff.GetComponent<Collider>());
                puff.transform.SetParent(obj.transform, false);
                MeshRenderer look = puff.GetComponent<MeshRenderer>();
                look.sharedMaterial = puffMaterial;
                look.shadowCastingMode = ShadowCastingMode.Off;
                cloud._puffs[i] = puff.transform;
            }
            return cloud;
        }

        public void Spread(Vector3 at, float seconds)
        {
            Clear();
            at.y = 0f;
            transform.position = at;
            _left = seconds;
            _age = 0f;
            gameObject.SetActive(true);
            _floor.Disc(at, Radius);
            Drift();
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
            _age += Time.deltaTime;
            _left -= Time.deltaTime;
            if (_left <= 0f) Clear();
            else Drift();
        }

        // The puffs circle slowly and shrink away at the end.
        private void Drift()
        {
            _floor.transform.position = transform.position + Vector3.up * 0.05f;
            float size = Mathf.Clamp01(_left / FadeSeconds) * Mathf.Clamp01(_age / 0.2f);
            for (int i = 0; i < _puffs.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / _puffs.Length + _age * 0.7f;
                float out_ = i == 0 ? 0f : Radius * (0.55f + 0.12f * Mathf.Sin(_age * 1.7f + i));
                _puffs[i].localPosition = new Vector3(Mathf.Cos(angle) * out_, 0.32f + 0.12f * Mathf.Sin(_age * 2.1f + i * 1.3f), Mathf.Sin(angle) * out_);
                _puffs[i].localScale = new Vector3(1.15f, 0.7f, 1.15f) * ((0.85f + 0.15f * Mathf.Sin(_age * 1.3f + i * 2f)) * size);
            }
        }
    }
}
