using UnityEngine;

namespace ShadowStrike.Player
{
    /// <summary>
    /// Shows the swords for one weapon in the hands of a player's model, in forged steel or as the light blades
    /// the shop sells. The builder (CharacterLooks) gives each hand a "Katana" holding "Steel_0" to "Steel_2", one
    /// for each weapon that hand takes, and a "Light" blade that is stretched to suit.
    /// </summary>
    public static class PlayerSwords
    {
        // In the order of Weapon.All.
        public const int Katana = 0, Fangs = 1, Nodachi = 2;

        // How long each light blade is drawn in each hand; none for zero.
        private static readonly float[] LightRight = { 1f, 0.55f, 1.6f };
        private static readonly float[] LightLeft = { 0.62f, 0.55f, 0f };

        public static void Show(Transform body, int weapon, bool lightBlades)
        {
            if (body == null || weapon < 0 || weapon >= LightRight.Length) return;
            string steel = $"Steel_{weapon}";
            foreach (Transform hand in body.GetComponentsInChildren<Transform>(true))
            {
                if (hand.name != "Katana") continue;
                float length = hand.parent.name.EndsWith("R") ? LightRight[weapon] : LightLeft[weapon];
                foreach (Transform part in hand)
                {
                    if (part.name != "Light")
                    {
                        part.gameObject.SetActive(!lightBlades && part.name == steel);
                        continue;
                    }
                    part.gameObject.SetActive(lightBlades && length > 0f);
                    Transform blade = part.Find("Blade");
                    if (blade == null || length <= 0f) continue;
                    Vector3 size = blade.localScale, at = blade.localPosition;
                    blade.localScale = new Vector3(size.x, size.y, 0.72f * length);
                    blade.localPosition = new Vector3(at.x, at.y, 0.10f + 0.36f * length);
                }
            }
        }
    }
}
