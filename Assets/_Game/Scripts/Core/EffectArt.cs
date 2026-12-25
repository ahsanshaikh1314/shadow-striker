using UnityEngine;

namespace ShadowStrike.Core
{
    /// <summary>
    /// The materials that effects made at run time wear. It lies in a Resources folder so that they, and the
    /// shaders they need, are always in a build.
    /// </summary>
    public class EffectArt : ScriptableObject
    {
        [Tooltip("Katana, Twin Fangs, Nodachi: in the order of Weapon.All.")]
        public Material[] slashes = new Material[0];
        public Material smoke;
        public Material spark;

        private static EffectArt _asset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _asset = null;

        public static EffectArt Get()
        {
            if (_asset == null) _asset = Resources.Load<EffectArt>("EffectArt");
            return _asset;
        }
    }
}
