using System;
using System.Collections.Generic;
using ShadowStrike.Guards;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>
    /// The guards of an endless run. Rooms borrow them as the player draws near and give them back once
    /// they are left behind, so a few dozen serve a run of any length.
    /// </summary>
    public class GuardPool : MonoBehaviour
    {
        [Serializable]
        private struct Kind
        {
            public GuardKind kind;
            public GuardBase prefab;
            public int ready; // made while loading
        }

        [SerializeField] private Kind[] kinds = new Kind[0];

        private readonly Dictionary<GuardKind, Stack<GuardBase>> _idle = new Dictionary<GuardKind, Stack<GuardBase>>();
        private readonly Dictionary<GuardBase, GuardKind> _kindOf = new Dictionary<GuardBase, GuardKind>();

        /// <summary>Every guard ever made, at work or resting.</summary>
        public int Count => _kindOf.Count;

        private void Awake()
        {
            foreach (Kind entry in kinds)
            {
                for (int i = 0; i < entry.ready; i++) Put(Create(entry.kind));
            }
        }

        public GuardBase Rent(GuardKind kind, Transform parent)
        {
            GuardBase guard = null;
            if (_idle.TryGetValue(kind, out Stack<GuardBase> idle) && idle.Count > 0) guard = idle.Pop();
            if (guard == null) guard = Create(kind);
            guard.transform.SetParent(parent, true);
            guard.gameObject.SetActive(true);
            return guard;
        }

        public void Return(GuardBase guard)
        {
            if (guard != null && _kindOf.ContainsKey(guard)) Put(guard);
        }

        private void Put(GuardBase guard)
        {
            guard.gameObject.SetActive(false);
            guard.transform.SetParent(transform, true);
            GuardKind kind = _kindOf[guard];
            if (!_idle.TryGetValue(kind, out Stack<GuardBase> idle)) _idle[kind] = idle = new Stack<GuardBase>();
            idle.Push(guard);
        }

        private GuardBase Create(GuardKind kind)
        {
            GuardBase guard = Instantiate(Array.Find(kinds, k => k.kind == kind).prefab, transform);
            _kindOf[guard] = kind;
            return guard;
        }
    }
}
