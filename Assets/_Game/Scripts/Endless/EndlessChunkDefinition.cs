using System;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>One room endless mode can deal, written by the builder from EndlessRooms.</summary>
    public class EndlessChunkDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class Lane
        {
            public int seal;
            public RewardType[] rewards;
        }

        public string chunkId;
        public string shape;
        public RoomKind kind;
        public int minZone = 1;
        public float entranceX;
        public float exitX;
        public float lengthZ = 24f;
        [Tooltip("Seconds a quick, unseen way through takes. The storm paces itself by this.")]
        public float bestSeconds = 10f;
        [Tooltip("Guards that must fall before the gate opens.")]
        public int seal;
        [Tooltip("The two sides of a fork; empty for every other room.")]
        public Lane[] lanes = new Lane[0];
        public EndlessChunkInstance prefab;
    }
}
