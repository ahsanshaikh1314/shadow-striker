using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// A lobbed bomb: a circle marks where it will land, then it blasts everyone inside who has no
    /// wall in the way, guards included. Pooled.
    /// </summary>
    public class Bomb : MonoBehaviour
    {
        private static readonly Stack<Bomb> Pool = new Stack<Bomb>();
        private static readonly List<Bomb> Live = new List<Bomb>();
        private const float ArcHeight = 2.5f;

        private AttackTelegraph _circle;
        private Material _marker;
        private Vector3 _from;
        private Vector3 _to;
        private float _time;
        private float _fuse;
        private float _radius;
        private int _damage;
        private GuardBase _thrower;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            Pool.Clear();
            Live.Clear();
        }

        public static void Throw(GuardBase thrower, Vector3 target, float radius, float fuse, int damage, Material marker, Material body)
        {
            Bomb bomb = null;
            while (Pool.Count > 0 && bomb == null) bomb = Pool.Pop(); // a scene change destroys pooled bombs
            if (bomb == null) bomb = Create(marker, body);

            bomb._thrower = thrower;
            bomb._from = thrower.transform.position + Vector3.up * 1.4f;
            bomb._to = new Vector3(target.x, 0.2f, target.z);
            bomb._time = 0f;
            bomb._fuse = fuse;
            bomb._radius = radius;
            bomb._damage = damage;
            bomb.transform.position = bomb._from;
            bomb.gameObject.SetActive(true);
            bomb._marker = marker;
            bomb._circle.Wear(marker); // pooled: the last one to throw it may have been another colour
            bomb._circle.Disc(bomb._to, radius);
            Live.Add(bomb);
        }

        private static Bomb Create(Material marker, Material body)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = "Bomb";
            Destroy(obj.GetComponent<Collider>());
            obj.transform.localScale = Vector3.one * 0.4f;
            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = body;
            EffectArt art = EffectArt.Get();
            if (art != null && art.bomb != null)
            {
                obj.transform.localScale = Vector3.one;
                obj.GetComponent<MeshFilter>().sharedMesh = art.bomb;
                renderer.sharedMaterial = art.prop;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Bomb bomb = obj.AddComponent<Bomb>();
            bomb._circle = AttackTelegraph.Create("BombMarker", marker);
            return bomb;
        }

        public static void DespawnAll()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                if (Live[i] != null) Live[i].Despawn();
            }
            Live.Clear();
        }

        public static void ShiftOrigin(Vector3 delta)
        {
            foreach (Bomb bomb in Live)
            {
                if (bomb == null) continue;
                bomb._from += delta;
                bomb._to += delta;
                bomb.transform.position += delta;
                bomb._circle.transform.position += delta;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;

            _time += Time.deltaTime;
            float flight = Mathf.Clamp01(_time / (_fuse * 0.7f));
            transform.position = Vector3.Lerp(_from, _to, flight) + Vector3.up * (ArcHeight * 4f * flight * (1f - flight));
            if (flight < 1f) transform.Rotate(240f * Time.deltaTime, 90f * Time.deltaTime, 0f);
            if (_time >= _fuse) Explode();
        }

        private void Explode()
        {
            CharacterVfxHelper.SpawnSmokePuff(_to, new Color(1f, 0.55f, 0.15f, 1f), 10, _radius);
            FloorImpact.Play(FloorShape.Disc(_to, _radius), _marker);
            int walls = LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);

            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null && Caught(player.transform.position, walls))
            {
                using (DamageTag.As("BOMB")) player.TakeDamage(_damage);
            }

            for (int i = GuardBase.All.Count - 1; i >= 0; i--)
            {
                GuardBase guard = GuardBase.All[i];
                if (guard != _thrower && !guard.IgnoresBlasts && Caught(guard.transform.position, walls))
                {
                    using (DamageTag.As("BOMB")) guard.ForceInstantBackstabKill(null, 1, _to);
                }
            }
            Despawn();
        }

        private bool Caught(Vector3 position, int walls)
        {
            Vector3 offset = position - _to;
            offset.y = 0f;
            return offset.magnitude <= _radius
                && !Physics.Linecast(_to + Vector3.up * 1f, position + Vector3.up * 1f, walls, QueryTriggerInteraction.Ignore);
        }

        private void Despawn()
        {
            _circle.Hide();
            gameObject.SetActive(false);
            Live.Remove(this);
            Pool.Push(this);
        }
    }
}
