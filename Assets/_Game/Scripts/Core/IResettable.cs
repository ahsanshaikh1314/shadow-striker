namespace ShadowStrike.Core
{
    /// <summary>
    /// Implemented by scene entities (Player, Guards, Lasers, HidingSpots, Projectiles)
    /// to support fast in-place level restarts without reloading the entire scene.
    /// </summary>
    public interface IResettable
    {
        void ResetState();
    }
}
