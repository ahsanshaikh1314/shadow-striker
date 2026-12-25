using ShadowStrike.Core;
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
        public float RightBlade = 1f; // lengths shown in the hands; none for zero
        public float LeftBlade = 0.62f;

        private static string Number(string value) => $"<color=#FFD86B>{value}</color>";

        public static readonly Weapon[] All =
        {
            new Weapon
            {
                Name = "KATANA", Feel = "SWIFT", DashShare = 0.25f,
                Text = $"Strikes for {Number("100")}, twice that from an ambush. Dash through a guard and the next dash is ready {Number("four times")} sooner."
            },
            new Weapon
            {
                Name = "TWIN FANGS", Feel = "ASSASSIN", Damage = 0.7f, Ambush = 4f, WindUp = 0.55f, Recovery = 0.6f,
                RightBlade = 0.55f, LeftBlade = 0.55f,
                Text = $"Strikes for {Number("70")} but fast, and {Number("four times")} that from an ambush. Best while nobody knows you are there."
            },
            new Weapon
            {
                Name = "NODACHI", Feel = "BRAWLER", Damage = 1.35f, Ambush = 1.5f, WindUp = 1.6f, Recovery = 1.15f, Reach = 0.3f, Arc = 2.2f,
                RightBlade = 1.6f, LeftBlade = 0f,
                Text = $"Strikes for {Number("135")} and hits {Number("everyone")} in front of you. Slow, and ambushes only add half."
            }
        };

        /// <summary>Changes the swords in the player's hands to match.</summary>
        public void ShowIn(Transform body)
        {
            CharacterVfxHelper.PlayerBlade = System.Array.IndexOf(All, this);
            if (body == null) return;
            foreach (Transform part in body.GetComponentsInChildren<Transform>(true))
            {
                if (part.name != "Katana") continue;
                float length = part.parent.name.EndsWith("R") ? RightBlade : LeftBlade;
                part.gameObject.SetActive(length > 0f);
                Transform blade = part.Find("Blade");
                if (blade == null || length <= 0f) continue;
                Vector3 size = blade.localScale, at = blade.localPosition;
                blade.localScale = new Vector3(size.x, size.y, 0.72f * length);
                blade.localPosition = new Vector3(at.x, at.y, 0.10f + 0.36f * length);
            }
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
