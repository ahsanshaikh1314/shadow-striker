using UnityEngine;

namespace ShadowStrike.Endless
{
    public enum EndlessChunkKind { Standard, AmbushHall, LaserSprint, ShadowShrine, BossArena }

    [CreateAssetMenu(menuName = "Shadow Strike/Endless/Chunk Definition")]
    public class EndlessChunkDefinition : ScriptableObject
    {
        public string chunkId;
        public EndlessChunkKind kind = EndlessChunkKind.Standard;
        public int minTier = 1;
        public float weight = 1f;
        public float lengthZ = 24f;
        public EndlessChunkInstance prefab;
    }
}

