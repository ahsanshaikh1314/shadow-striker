using UnityEngine;

namespace ShadowStrike.UI
{
    /// <summary>
    /// Every UI colour in one place. Screens are generated from these, so rebuild after editing.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color Background = Rgb(14, 18, 32);
        public static readonly Color BackgroundTop = Rgb(36, 30, 58);
        public static readonly Color Panel = Rgb(23, 28, 46);
        public static readonly Color PanelRaised = Rgb(41, 50, 77);
        public static readonly Color Scrim = Rgb(6, 8, 16, 205);
        public static readonly Color HudChip = Rgb(14, 18, 32, 210);

        public static readonly Color Crimson = Rgb(229, 56, 79);
        public static readonly Color Teal = Rgb(35, 170, 150);
        public static readonly Color Gold = Rgb(244, 197, 66);

        public static readonly Color Text = Rgb(244, 246, 251);
        public static readonly Color Muted = Rgb(140, 148, 173);
        public static readonly Color Empty = Rgb(70, 78, 105);

        private static Color Rgb(byte r, byte g, byte b, byte a = 255) => new Color32(r, g, b, a);
    }
}
