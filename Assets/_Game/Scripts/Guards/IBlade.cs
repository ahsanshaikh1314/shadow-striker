using UnityEngine;

namespace ShadowStrike.Guards
{
    /// <summary>
    /// What the player's weapon and cards make of a strike. Endless mode supplies one through
    /// RunModifiers; the campaign has none and plays by the plain rules.
    /// </summary>
    public interface IBlade
    {
        /// <summary>True while this guard can be struck from the front as well as from behind.</summary>
        bool OpensAnySide(GuardBase guard);

        /// <summary>A strike begins. Answers what it will take off, and may make an ambush of it.</summary>
        int Swing(GuardBase guard, ref bool ambush);

        /// <summary>It has landed. The guard may be dead by now.</summary>
        void Land(GuardBase guard, int damage, bool ambush);

        /// <summary>True if a shot about to hit the player is sent back instead.</summary>
        bool Deflect();

        /// <summary>A hit is about to land on the player; answers how much of it gets through.</summary>
        int Soak(int damage);

        /// <summary>True if a blow that would kill the player is survived after all.</summary>
        bool Rescue();

        /// <summary>A thrown chime has landed and can be heard this far.</summary>
        void Chimed(Vector3 point, float radius);
    }
}
