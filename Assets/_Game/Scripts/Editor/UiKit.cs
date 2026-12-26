using System;
using System.IO;
using System.Linq;
using ShadowStrike.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// The pieces every screen is made of, cut from the Bloodlines pack: framed buttons that change when pressed,
    /// pointed bars, rune rings, icon frames, check boxes and frames; with icons from the Modern GDR pack.
    /// The packs are only read. What is copied here lands in Art/UI.
    /// </summary>
    internal static class UiKit
    {
        private const string ArtRoot = "Assets/_Game/Art/UI";
        private const string Pack = "Assets/Alebardium/Bloodlines UI/Textures/";
        private const string Icons = "Assets/Modern GDR - Free icons pack/00_Atlas/BrightIcons.png";

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f),
            TopLeft = new Vector2(0f, 1f), TopRight = new Vector2(1f, 1f);

        private static TMP_FontAsset _font;

        // Buttons: the chief one has the pack's red knots, the plain one its grey brush frame.
        private static Sprite _chief, _plain, _chosen, _pressed, _dead;
        private static Sprite _square, _squareLit, _tick, _tickBox, _frame, _outline, _notice, _rim;
        private static Sprite _ring, _ringFill, _runes;

        public static Sprite Star, Heart, Lock, Pause, Coin, Back, Bell, Burst, Play, Medal, Compass, Gear, Mask, Diamond, DiamondFull, Skull, Bolt, Gem, Dagger, Dash, FadeDown, FadeUp, Band, Circle, Vignette;

        public static Sprite Rim => _rim;
        public static Sprite Chosen => _chosen;

        public static void Prepare()
        {
            _font = ShadowStrikeAssetBuilder.GetOrCreateTmpFont();
            Directory.CreateDirectory(ArtRoot);
            AssetDatabase.Refresh();

            // Where a picture may stretch: a knot or a ragged corner must not.
            Vector4 knots = new Vector4(74f, 66f, 74f, 66f), ragged = new Vector4(40f, 40f, 40f, 40f);
            _chief = Copy("ui_button_chief", "Button/Button3/Button3_Status_Red_Default.png", knots, c => Boost(c, 1.25f));
            _plain = Copy("ui_button_plain", "Button/Button1/Status_Grey_Default.png", ragged, c => Boost(c, 1.5f));
            _chosen = Copy("ui_button_chosen", "Button/Button1/Status_Red_Default.png", ragged, c => Boost(c, 1.25f));
            _pressed = Copy("ui_button_pressed", "Button/Button1/Status_Pressed.png", ragged, c => c);
            _dead = Copy("ui_button_dead", "Button/Button1/Status_Disable.png", ragged, c => c);
            _rim = Copy("ui_rim", "Button/Button1/Status_Red_Default.png", ragged, c => White(Mathf.Clamp01((c.r - 0.16f) / 0.5f) * c.a)); // the line alone, to be tinted
            _square = Copy("ui_square", "Icon/Icons-16.png", Vector4.one * 40f, c => Grey(c, 0.62f));
            _squareLit = Copy("ui_square_lit", "Icon/Icons-16.png", Vector4.one * 40f, c => c);
            _tickBox = Copy("ui_tick_off", "Icon/Icons-16.png", Vector4.zero, c => Grey(c, 0.5f));
            _tick = Copy("ui_tick_on", "Toggle/Icons-8.png", Vector4.zero, c => c);
            _frame = Copy("ui_frame", "Frame/Frame_main_menu.png", new Vector4(90f, 90f, 90f, 90f), c => Boost(c, 1.35f));
            _outline = Copy("ui_outline", "Frame/Frame_outline_v2.png", new Vector4(60f, 60f, 60f, 60f), c => Boost(c, 1.2f));
            _notice = Copy("ui_notice", "Notice/Frame_notice_v2.png", new Vector4(80f, 60f, 80f, 60f), c => Boost(c, 1.15f));
            _ring = Copy("ui_ring_empty", "Progress_Bar/Round/Progress_Bar_Round_empty_v1_v4.png", Vector4.zero, c => Dim(c, 0.34f));
            _ringFill = Copy("ui_ring_fill", "Progress_Bar/Round/Progress_Bar_Round_full_v1.png", Vector4.zero, Reds);
            _runes = Copy("ui_ring_runes", "Progress_Bar/Round/Progress_Bar_Round_full_v4.png", Vector4.zero, Reds);

            Star = Glyph("ui_star", 935, 113, 46);
            Heart = Glyph("ui_heart", 164, 268, 40);
            Lock = Glyph("ui_lock", 649, 264, 42);
            Pause = Glyph("ui_pause", 558, 268, 42);
            Coin = Glyph("ui_coin", 498, 427, 36);
            Back = Glyph("ui_chevron", 300, 910, 44);
            Bell = Glyph("ui_note", 732, 420, 48);
            Burst = Glyph("ui_burst", 84, 587, 56);
            Play = Glyph("ui_play", 473, 267, 40);
            Medal = Glyph("ui_medal", 657, 577, 46);
            Compass = Glyph("ui_compass", 375, 264, 42);
            Gear = Copy("ui_gear", "Icon/Icons-18.png", Vector4.zero, c => White(Mathf.Clamp01((c.grayscale - 0.2f) / 0.12f)));
            Mask = Glyph("ui_mask", 78, 754, 46);
            Diamond = Glyph("ui_diamond", 605, 113, 42);
            DiamondFull = Glyph("ui_diamond_full", 711, 113, 42);
            Bolt = Glyph("ui_school_storm", 178, 577, 42);
            Gem = Glyph("ui_school_relic", 945, 752, 42);
            Dagger = Glyph("ui_school_blade", 534, 906, 48);
            Dash = Glyph("ui_school_dash", 424, 910, 44);
            Circle = Shape("ui_circle", 128, (x, y) => x * x + y * y <= 0.99f);

            FadeDown = Draw("ui_fade", 4, 64, Vector4.zero, (x, y) => White(Smooth(y / 63f)));
            FadeUp = Draw("ui_fade_up", 4, 128, Vector4.zero, (x, y) => White(Mathf.Pow(1f - y / 127f, 1.8f)));
            // Clear in the middle and thickening to the edges: a warning that does not hide the play.
            Vignette = Draw("ui_vignette", 128, 256, Vector4.zero, (x, y) =>
            {
                float u = Mathf.Abs(x / 63.5f - 1f), v = Mathf.Abs(y / 127.5f - 1f);
                return White(Smooth((Mathf.Pow(u * u * u * u + v * v * v * v, 0.25f) - 0.55f) / 0.5f));
            });
            // A soft dark band behind words that stand alone.
            Band = Draw("ui_band", 128, 32, Vector4.zero, (x, y) => White(Smooth(1f - Mathf.Abs(x / 63.5f - 1f)) * Smooth(1f - Mathf.Abs(y / 15.5f - 1f))));
        }

        // ------------------------------------------------------------------------------------ containers

        public static GameObject Canvas(string name, int order)
        {
            var obj = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = obj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            // Expand never makes the canvas smaller than the reference, so nothing is cut off.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return obj;
        }

        public static RectTransform Stretch(string name, Transform parent, float inset = 0f)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
            return rect;
        }

        public static RectTransform Area(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            return rect;
        }

        /// <summary>A full page that fades and scales in when shown.</summary>
        public static RectTransform Page(string name, Transform parent)
        {
            RectTransform rect = Stretch(name, parent);
            CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
            PopIn pop = rect.gameObject.AddComponent<PopIn>();
            Set(pop, "startScale", 0.97f);
            Set(pop, "fade", group);
            return rect;
        }

        /// <summary>Dark behind a page, out past the safe area. It stops taps reaching what is behind.</summary>
        public static Image Backdrop(Transform page, float dark)
        {
            Image image = Stretch("Backdrop", page, -400f).gameObject.AddComponent<Image>();
            Color colour = UITheme.Background;
            colour.a = dark;
            image.color = colour;
            return image;
        }

        // ------------------------------------------------------------------------------------ pictures and words

        public static Image Picture(string name, Transform parent, Sprite sprite, Color colour, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = Area(name, parent, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = colour;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        public static Image Icon(string name, Transform parent, Sprite sprite, Color colour, Vector2 position, float size) =>
            Picture(name, parent, sprite, colour, Center, position, Vector2.one * size);

        /// <summary>The pack's big dark sheet with a knot in each corner.</summary>
        public static Image Frame(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image frame = Picture(name, parent, _frame, Color.white, anchor, position, size);
            frame.raycastTarget = true;
            return frame;
        }

        /// <summary>A thin line round a group.</summary>
        public static Image Outline(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size) =>
            Picture(name, parent, _outline, new Color(1f, 1f, 1f, 0.55f), anchor, position, size);

        public static Image Notice(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size) =>
            Picture(name, parent, _notice, Color.white, anchor, position, size);

        /// <summary>A quiet plate for something that is not a button.</summary>
        public static Image Plate(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size) =>
            Picture(name, parent, _plain, Color.white, anchor, position, size);

        /// <summary>Two short lines with a diamond between, under a heading.</summary>
        public static void Flourish(Transform parent, Vector2 anchor, Vector2 position, float wide, Color colour)
        {
            RectTransform root = Area("Flourish", parent, anchor, position, new Vector2(wide, 30f));
            Icon("Diamond", root, DiamondFull, colour, Vector2.zero, 26f);
            foreach (float side in new[] { -1f, 1f })
            {
                Image line = Picture("Line", root, Band, colour, Center, new Vector2(side * wide * 0.27f, 0f), new Vector2(wide * 0.42f, 4f));
                line.raycastTarget = false;
            }
        }

        public static TMP_Text Words(string name, Transform parent, string content, float size, Color colour, Vector2 anchor, Vector2 position, Vector2 area,
            TextAlignmentOptions align = TextAlignmentOptions.Center, float spacing = 0f)
        {
            TextMeshProUGUI text = Area(name, parent, anchor, position, area).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.text = content;
            text.alignment = align;
            text.color = colour;
            text.characterSpacing = spacing;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Min(20f, size);
            text.fontSizeMax = size;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        public static TMP_Text Title(Transform parent, string content, float down = -96f)
        {
            TMP_Text title = Words("Title", parent, content, 76f, UITheme.Text, Top, new Vector2(0f, down + 50f), new Vector2(760f, 100f), spacing: 8f);
            Flourish(parent, Top, new Vector2(0f, down - 52f), 420f, UITheme.Crimson);
            return title;
        }

        // ------------------------------------------------------------------------------------ buttons

        /// <summary>The one thing to press on a screen.</summary>
        public static Button Chief(string name, Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, float words = 58f) =>
            Press(name, parent, label, _chief, words, UITheme.Text, anchor, position, size);

        public static Button Plain(string name, Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, float words = 42f) =>
            Press(name, parent, label, _plain, words, UITheme.Text, anchor, position, size);

        private static Button Press(string name, Transform parent, string label, Sprite face, float words, Color colour, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = Picture(name, parent, face, Color.white, anchor, position, size);
            image.raycastTarget = true;
            Button button = Pressable(image, _pressed, _dead);
            if (!string.IsNullOrEmpty(label)) Words("Label", image.transform, label, words, colour, Center, Vector2.zero, size - new Vector2(60f, 30f), spacing: 4f);
            return button;
        }

        /// <summary>A square frame with a picture in it.</summary>
        public static Button Square(string name, Transform parent, Sprite icon, Vector2 anchor, Vector2 position, float size)
        {
            Image image = Picture(name, parent, _square, Color.white, anchor, position, Vector2.one * size);
            image.raycastTarget = true;
            image.pixelsPerUnitMultiplier = 280f / size;
            Button button = Pressable(image, _squareLit, _square);
            Icon("Icon", image.transform, icon, UITheme.Text, Vector2.zero, size * 0.5f);
            return button;
        }

        /// <summary>A round plate whose ring fills up. Without a colour of its own it is only a plate.</summary>
        public static Button Round(string name, Transform parent, Sprite icon, Color colour, Vector2 anchor, Vector2 position, float size, bool runes, out Image fill)
        {
            Image plate = Picture(name, parent, _ring, Color.white, anchor, position, Vector2.one * size);
            plate.raycastTarget = true;
            Button button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            ColorBlock colours = button.colors;
            colours.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colours.disabledColor = new Color(0.62f, 0.62f, 0.62f, 0.75f);
            button.colors = colours;
            plate.gameObject.AddComponent<PressFeedback>();
            fill = Stretch("Ring", plate.transform).gameObject.AddComponent<Image>();
            fill.sprite = runes ? _runes : _ringFill;
            fill.color = colour;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.raycastTarget = false;
            Icon("Icon", plate.transform, icon, UITheme.Text, Vector2.zero, size * 0.3f);
            return button;
        }

        /// <summary>A ring with a picture in it, that is not pressed.</summary>
        public static Image Medallion(string name, Transform parent, Vector2 position, float size, out Image icon)
        {
            Image plate = Icon(name, parent, _ring, Color.white, position, size);
            Image ring = Stretch("Ring", plate.transform).gameObject.AddComponent<Image>();
            ring.sprite = _ringFill;
            ring.raycastTarget = false;
            icon = Icon("Icon", plate.transform, null, UITheme.Text, Vector2.zero, size * 0.36f);
            return ring;
        }

        private static Button Pressable(Image image, Sprite pressed, Sprite dead)
        {
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = pressed, disabledSprite = dead };
            image.gameObject.AddComponent<PressFeedback>();
            return button;
        }

        /// <summary>A row of a settings page: words on the left, a check box on the right.</summary>
        public static SettingRow Setting(Transform parent, string label, SettingKind kind, Vector2 position, float wide)
        {
            RectTransform row = Area("Setting_" + kind, parent, Center, position, new Vector2(wide, 100f));
            Image touch = row.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            Button button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            row.gameObject.AddComponent<PressFeedback>();
            Words("Label", row, label, 46f, UITheme.Text, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(wide - 130f, 70f), TextAlignmentOptions.Left);
            Image box = Picture("Box", row, _tickBox, Color.white, new Vector2(1f, 0.5f), new Vector2(-10f, 0f), Vector2.one * 76f);
            SettingRow setting = row.gameObject.AddComponent<SettingRow>();
            Set(setting, "box", box);
            Set(setting, "on", _tick);
            Set(setting, "off", _tickBox);
            Apply(setting, "kind", p => p.enumValueIndex = (int)kind);
            return setting;
        }

        /// <summary>A count of coins, with nothing round it.</summary>
        public static TMP_Text Coins(Transform parent, Vector2 anchor, Vector2 position)
        {
            bool left = anchor.x < 0.5f;
            RectTransform root = Area("Coins", parent, anchor, position, new Vector2(220f, 70f));
            Picture("Icon", root, Coin, UITheme.Gold, new Vector2(left ? 0f : 1f, 0.5f), Vector2.zero, Vector2.one * 54f);
            return Words("CoinsLabel", root, "50", 48f, UITheme.Gold, new Vector2(left ? 0f : 1f, 0.5f), new Vector2(left ? 68f : -68f, 0f), new Vector2(150f, 60f),
                left ? TextAlignmentOptions.Left : TextAlignmentOptions.Right);
        }

        // ------------------------------------------------------------------------------------ bars

        /// <summary>
        /// The pack's pointed bar, drawn anew for these proportions so that its points stay sharp. Answers its
        /// fills, first to last from the bottom up.
        /// </summary>
        public static Image[] Bar(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, params Color[] fills)
        {
            string shape = $"{Mathf.RoundToInt(size.x)}x{Mathf.RoundToInt(size.y)}";
            Sprite empty = BarPicture($"ui_bar_{shape}", "empty", size, c => new Color(c.r * 0.42f, c.g * 0.4f, c.b * 0.42f, c.a));
            Sprite full = BarPicture($"ui_bar_{shape}_fill", "full", size, Reds);
            Image back = Picture(name, parent, empty, Color.white, anchor, position, size);
            var images = new Image[fills.Length];
            for (int i = 0; i < fills.Length; i++)
            {
                Image image = Stretch($"Fill_{i + 1}", back.transform).gameObject.AddComponent<Image>();
                image.sprite = full;
                image.color = fills[i];
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                image.raycastTarget = false;
                images[i] = image;
            }
            return images;
        }

        /// <summary>A bar that is only a line.</summary>
        public static Image Line(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color colour)
        {
            Image back = Picture(name, parent, null, new Color(0f, 0f, 0f, 0.5f), anchor, position, size);
            Image fill = Stretch("Fill", back.transform).gameObject.AddComponent<Image>();
            fill.sprite = Solid(); // a filled image needs a picture
            fill.color = colour;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.raycastTarget = false;
            return fill;
        }

        private static Sprite Solid() => Draw("ui_solid", 4, 4, Vector4.zero, (x, y) => Color.white);

        private static Sprite BarPicture(string file, string kind, Vector2 size, Func<Color, Color> paint)
        {
            const float Ends = 60f; // of the picture's 722 across, at either side
            Color[] from = Read($"{Pack}Progress_Bar/Rectangle/Progress_Bar_Rectangle_{kind}_v4.png", out int wide, out int tall);
            int w = Mathf.RoundToInt(size.x), h = Mathf.RoundToInt(size.y);
            float scale = (float)tall / h;
            return Draw(file, w, h, Vector4.zero, (x, y) =>
            {
                float at = (x + 0.5f) * scale, all = w * scale, u;
                if (at < Ends) u = at;
                else if (at > all - Ends) u = wide - (all - at);
                else u = Mathf.Lerp(Ends, wide - Ends, (at - Ends) / (all - 2f * Ends));
                return paint(Average(from, wide, tall, u, (y + 0.5f) * scale, scale));
            });
        }

        // ------------------------------------------------------------------------------------ drawing

        private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        private static Color White(float alpha) => new Color(1f, 1f, 1f, alpha);
        private static Color Boost(Color c, float by) => new Color(Mathf.Min(1f, c.r * by), Mathf.Min(1f, c.g * by), Mathf.Min(1f, c.b * by), c.a);
        private static Color Grey(Color c, float bright) { float light = Mathf.Lerp(0.05f, bright, Mathf.Clamp01((c.r - 0.08f) / 0.55f)); return new Color(light, light * 0.96f, light * 0.9f, c.a); }
        private static Color Dim(Color c, float most) { float light = Mathf.Min(c.grayscale, 0.05f) + Mathf.Clamp01((c.grayscale - 0.09f) / 0.32f) * most * 0.8f; return new Color(light, light * 0.97f, light * 0.95f, c.a); }
        // Only what is red, as white, to be tinted.
        private static Color Reds(Color c) { float red = Mathf.Clamp01((c.r - Mathf.Max(c.g, c.b) - 0.12f) / 0.42f), light = Mathf.Clamp01(c.r / 0.78f); return new Color(light, light, light, red * c.a); }

        private static Sprite Copy(string file, string source, Vector4 border, Func<Color, Color> paint)
        {
            Color[] from = Read(Pack + source, out int wide, out int tall);
            return Draw(file, wide, tall, border, (x, y) => paint(from[y * wide + x]));
        }

        // One of the white icons, by where its middle lies on their sheet, counted from the top left.
        private static Sprite Glyph(string file, int x, int y, int half)
        {
            Color[] from = Read(Icons, out int wide, out int tall);
            return Draw(file, half * 2, half * 2, Vector4.zero, (px, py) => White(from[(tall - y - half + py) * wide + x - half + px].a));
        }

        private static string _readPath;
        private static Color[] _read;
        private static int _readWide, _readTall;

        private static Color[] Read(string path, out int wide, out int tall)
        {
            if (_readPath != path)
            {
                var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                picture.LoadImage(File.ReadAllBytes(path));
                _read = picture.GetPixels();
                (_readPath, _readWide, _readTall) = (path, picture.width, picture.height);
                Object.DestroyImmediate(picture);
            }
            (wide, tall) = (_readWide, _readTall);
            return _read;
        }

        private static Color Average(Color[] from, int wide, int tall, float x, float y, float size)
        {
            const int Steps = 3;
            Color sum = Color.clear;
            for (int i = 0; i < Steps * Steps; i++)
            {
                int px = Mathf.Clamp(Mathf.FloorToInt(x + ((i % Steps + 0.5f) / Steps - 0.5f) * size), 0, wide - 1);
                int py = Mathf.Clamp(Mathf.FloorToInt(y + ((i / Steps + 0.5f) / Steps - 0.5f) * size), 0, tall - 1);
                Color c = from[py * wide + px];
                sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
            }
            return sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / (Steps * Steps)) : Color.clear;
        }

        /// <summary>A white shape given by whether a spot on a square from -1 to 1 lies in it.</summary>
        public static Sprite Shape(string file, int size, Func<float, float, bool> inside)
        {
            const int Steps = 4;
            return Draw(file, size, size, Vector4.zero, (px, py) =>
            {
                int hits = 0;
                for (int i = 0; i < Steps * Steps; i++)
                {
                    if (inside((px + (i % Steps + 0.5f) / Steps) / size * 2f - 1f, (py + (i / Steps + 0.5f) / Steps) / size * 2f - 1f)) hits++;
                }
                return White(hits / (float)(Steps * Steps));
            });
        }

        public static Sprite Draw(string file, int wide, int tall, Vector4 border, Func<int, int, Color> pixel)
        {
            var texture = new Texture2D(wide, tall, TextureFormat.RGBA32, false);
            var pixels = new Color[wide * tall];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = pixel(i % wide, i / wide);
            texture.SetPixels(pixels);
            texture.Apply();
            return Save(file, texture, border);
        }

        public static Sprite Save(string file, Texture2D texture, Vector4 border)
        {
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            string path = $"{ArtRoot}/{file}.png";
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.spriteBorder != border || importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Sprite Load(string file) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/{file}.png");

        // ------------------------------------------------------------------------------------ wiring

        /// <summary>Makes a button what the phone's Back presses while it shows; see BackButton.</summary>
        public static void GoesBack(Component button, int depth = 10)
        {
            if (!button.TryGetComponent(out BackButton back)) back = button.gameObject.AddComponent<BackButton>();
            Apply(back, "depth", p => p.intValue = depth);
        }

        public static void Voice(Button button, UiSound sound) => Apply(button.GetComponent<PressFeedback>(), "sound", p => p.enumValueIndex = (int)sound);

        public static void Set(Object target, string field, Object value) => Apply(target, field, p => p.objectReferenceValue = value);

        public static void Set(Object target, string field, float value) => Apply(target, field, p => p.floatValue = value);
        public static void Set(Object target, string field, bool value) => Apply(target, field, p => p.boolValue = value);

        public static void Set<T>(Object target, string field, T[] values) where T : Object => Apply(target, field, p =>
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });

        private static void Apply(Object target, string field, Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[Shadow Strike] {target.GetType().Name} has no serialized field '{field}'.");
                return;
            }
            write(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
