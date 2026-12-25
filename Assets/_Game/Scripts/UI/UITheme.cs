using UnityEngine;

namespace ShadowStrike.UI
{
    /// <summary>
    /// Every UI colour in one place: ink black, crimson, bone and gold. Screens are generated from these, so
    /// rebuild after editing. Teal is kept for what is safe or hidden, as in the world.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color Background = Rgb(10, 9, 12);
        public static readonly Color BackgroundTop = Rgb(46, 14, 20);
        public static readonly Color Panel = Rgb(26, 23, 27);
        public static readonly Color PanelRaised = Rgb(58, 51, 57);
        public static readonly Color Scrim = Rgb(4, 3, 5, 214);
        public static readonly Color HudChip = Rgb(22, 19, 23, 222);

        public static readonly Color Crimson = Rgb(196, 22, 34);
        public static readonly Color Teal = Rgb(28, 150, 138);
        public static readonly Color Gold = Rgb(226, 174, 74);

        public static readonly Color Text = Rgb(242, 234, 219);
        public static readonly Color Muted = Rgb(164, 153, 141);
        public static readonly Color Empty = Rgb(78, 70, 74);

        private static Color Rgb(byte r, byte g, byte b, byte a = 255) => new Color32(r, g, b, a);
    }
}
