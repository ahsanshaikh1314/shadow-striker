using System;
using System.Collections.Generic;
using ShadowStrike.Core;
using ShadowStrike.Guards;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// Something the player leaves on the floor, a poison cloud or a scatter of spikes, that does its work on
    /// each guard who comes into it, once. Pooled by the Loadout.
    /// </summary>
    public class FloorPatch : MonoBehaviour
    {
        private const float CheckEvery = 0.2f;
        private const int Spikes = 6;

        private readonly HashSet<GuardBase> _done = new HashSet<GuardBase>();
        private AttackTelegraph _disc;
        private Transform _spikes;
        private Action<GuardBase> _effect;
        private float _radius;
        private float _left;
        private float _check;

        public bool IsFree => !gameObject.activeSelf;

        public static FloorPatch Create(Transform parent, Material cloud, Material spike)
        {
            var obj = new GameObject("FloorPatch");
            obj.transform.SetParent(parent, false);
            obj.SetActive(false);
            FloorPatch patch = obj.AddComponent<FloorPatch>();
            patch._disc = AttackTelegraph.Create("FloorPatch_Disc", cloud);
            patch._spikes = new GameObject("Spikes").transform;
            patch._spikes.SetParent(obj.transform, false);
            for (int i = 0; i < Spikes; i++)
            {
                GameObject point = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(point.GetComponent<Collider>());
                point.transform.SetParent(patch._spikes, false);
                float angle = i * Mathf.PI * 2f / Spikes;
                point.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.35f * (1 + i % 2), 0.07f, Mathf.Sin(angle) * 0.35f * (1 + i % 2));
                point.transform.localRotation = Quaternion.Euler(45f, i * 37f, 45f);
                point.transform.localScale = Vector3.one * 0.13f;
                MeshRenderer look = point.GetComponent<MeshRenderer>();
                look.sharedMaterial = spike;
                look.shadowCastingMode = ShadowCastingMode.Off;
            }
            return patch;
        }

        public void Lay(Vector3 at, float radius, float seconds, bool spikes, Action<GuardBase> effect)
        {
            at.y = 0f;
            transform.position = at;
            _radius = radius;
            _left = seconds;
            _check = 0f;
            _effect = effect;
            _done.Clear();
            gameObject.SetActive(true);
            _spikes.gameObject.SetActive(spikes);
            if (spikes) _disc.Hide();
            else _disc.Disc(at, radius);
        }

        public void Clear()
        {
            _disc.Hide();
            gameObject.SetActive(false);
        }

        public void ShiftOrigin(Vector3 delta)
        {
            transform.position += delta;
            _disc.transform.position += delta;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsInputActive) return;
            _left -= Time.deltaTime;
            if (_left <= 0f)
            {
                Clear();
                return;
            }
            _check -= Time.deltaTime;
            if (_check > 0f) return;
            _check = CheckEvery;
            for (int i = GuardBase.All.Count - 1; i >= 0; i--)
            {
                GuardBase guard = GuardBase.All[i];
                if (guard.CurrentState == GuardState.Dead || _done.Contains(guard)) continue;
                Vector3 offset = guard.transform.position - transform.position;
                offset.y = 0f;
                if (offset.sqrMagnitude > _radius * _radius) continue;
                _done.Add(guard);
                _effect(guard);
            }
        }
    }
}
