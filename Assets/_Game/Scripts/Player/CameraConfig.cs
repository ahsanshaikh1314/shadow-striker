namespace ShadowStrike.Player
{
    /// <summary>
    /// The one place to tune the gameplay camera. Edit a value, let Unity recompile and press Play;
    /// no scene rebuild is needed.
    /// </summary>
    public static class CameraConfig
    {
        /// <summary>Downward tilt in degrees. 90 is straight down; lower looks more along the floor.</summary>
        public const float PitchAngle = 48f;

        /// <summary>Metres from the player. Lower is closer, but shows less of the corridor's width.</summary>
        public const float FollowDistance = 13f;

        /// <summary>Vertical field of view on a 9:16 screen. Narrower phones widen it automatically.</summary>
        public const float FieldOfView = 50f;

        /// <summary>Seconds of follow lag. 0 locks the camera to the player.</summary>
        public const float FollowSmoothTime = 0.07f;
    }
}
