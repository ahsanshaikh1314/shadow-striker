namespace ShadowStrike.Core
{
    /// <summary>
    /// Centralized tag and physics layer names matching Section 13 of the design specification.
    /// </summary>
    public static class GameTagsAndLayers
    {
        public const string TagPlayer = "Player";
        public const string TagGuard = "Guard";
        public const string TagHazard = "Hazard";
        public const string TagHidingSpot = "HidingSpot";
        public const string TagProjectile = "Projectile";

        public const string LayerObstacle = "Obstacle";
        public const string LayerPlayer = "Player";
        public const string LayerGuard = "Guard";
        public const string LayerProjectile = "Projectile";
        /// <summary>Windows: stop movement, bullets and kills, but not sight.</summary>
        public const string LayerGlass = "Glass";
    }
}
