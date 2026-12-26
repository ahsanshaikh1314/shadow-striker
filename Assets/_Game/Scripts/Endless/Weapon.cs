using ShadowStrike.Core;
using ShadowStrike.Player;
using ShadowStrike.Progress;
using UnityEngine;

namespace ShadowStrike.Endless
{
    /// <summary>What the player picks before a run. All of them are there from the first one.</summary>
    public sealed class Weapon
    {
        public string Name;
        public string Feel;
        public string Text;
        public float Damage = 1f;     // share of a plain strike
        public float Ambush = RunModifiers.BaseAmbush;
        public float WindUp = 1f;
        public float Recovery = 1f;   // how long a guard that survives cannot be hurt again
        public float Reach;           // metres added to the strike
        public float Arc;             // a swing also hits everyone in front within this
        public float DashShare = 1f;  // of the wait for the next dash that is left after going through a guard

        private static string Number(string value) => $"<color=#FFD86B>{value}</color>";

        public static readonly Weapon[] All =
        {
            new Weapon
            {
                Name = "KATANA", Feel = "SWIFT", DashShare = 0.25f,
                Text = $"Dash through guards to {Number("recharge")} faster"
            },
            new Weapon
            {
                Name = "TWIN FANGS", Feel = "ASSASSIN", Damage = 0.7f, Ambush = 4f, WindUp = 0.55f, Recovery = 0.6f,
                Text = $"Fast strikes, {Number("x4")} ambush damage"
            },
            new Weapon
            {
                Name = "NODACHI", Feel = "BRAWLER", Damage = 1.35f, Ambush = 1.5f, WindUp = 1.6f, Recovery = 1.15f, Reach = 0.3f, Arc = 2.2f,
                Text = $"Slow, but cuts {Number("everyone")} in front"
            }
        };

        /// <summary>Changes the swords in the player's hands to match.</summary>
        public void ShowIn(Transform body)
        {
            int index = System.Array.IndexOf(All, this);
            CharacterVfxHelper.PlayerBlade = index;
            PlayerSwords.Show(body, index, SkinShop.LightBlades);
        }

        public void Apply(RunModifiers mods)
        {
            mods.WeaponDamage = Damage;
            mods.AmbushMultiplier = Ambush;
            mods.KillWindUpMultiplier = WindUp;
            mods.RecoveryMultiplier = Recovery;
            mods.KillRangeBonus = Reach;
        }
    }
}
