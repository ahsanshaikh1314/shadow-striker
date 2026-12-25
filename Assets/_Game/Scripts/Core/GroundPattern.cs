using UnityEngine;

namespace ShadowStrike.Core
{
    /// <summary>
    /// The floor's pattern belongs to a place in the world. When endless mode moves the world back under the player,
    /// the shader is told how far, so that the ground does not jump.
    /// </summary>
    public static class GroundPattern
    {
        private const float Repeats = 120f; // metres after which every size used in Ground.shader begins again
        private static readonly int Shift = Shader.PropertyToID("_GroundShift");

        public static void SetShift(float movedBack) => Shader.SetGlobalFloat(Shift, Mathf.Repeat(movedBack, Repeats));
    }
}
