using System;
using System.IO;
using System.Linq;
using ShadowStrike.Level;
using ShadowStrike.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Generates the UI sprites and lays out the HUD prefab and main menu. Colours come from UITheme.
    /// </summary>
    public static class ShadowStrikeUIBuilder
    {
        private const string UiArtRoot = "Assets/_Game/Art/UI";

        private static TMP_FontAsset _font;
        private static Sprite _rounded, _ink, _panel, _brush, _disc, _circle, _ring, _star, _heart, _lock, _pause, _coin, _chevron, _note, _burst, _fade;

        internal static Sprite Rounded => _rounded;
        internal static Sprite Circle => _circle;
        internal static Sprite Ink => _ink;
        internal static Sprite Disc => _disc;
        internal static Sprite Brush => _brush;

        // ---------------------------------------------------------------- Screens

        public static void BuildHud(string prefabPath)
        {
            Prepare();
            GameObject canvas = CreateCanvas("GameHUD", 10);
            RectTransform safe = Stretch("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Vector2 topLeft = new Vector2(0f, 1f), top = new Vector2(0.5f, 1f), topRight = new Vector2(1f, 1f);

            // Level chip, hearts and pause
            Image levelChip = Box("LevelChip", safe, _ink, UITheme.HudChip, topLeft, new Vector2(24f, -24f), new Vector2(350f, 116f));
            TMP_Text level = Label(levelChip.transform, "LevelLabel", "LEVEL 01", 40, UITheme.Text, new Vector2(0f, 20f), new Vector2(300f, 48f));
            TMP_Text levelTitle = Label(levelChip.transform, "TitleLabel", "First Shadow", 28, UITheme.Muted, new Vector2(0f, -26f), new Vector2(310f, 36f));

            Image healthChip = Pill("Health", safe, UITheme.HudChip, top, new Vector2(36f, -40f), new Vector2(380f, 72f));
            RectTransform track = Stretch("Track", healthChip.transform);
            track.offsetMin = new Vector2(14f, 14f);
            track.offsetMax = new Vector2(-14f, -14f);
            track.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            RectTransform trail = Fill("Trail", track, new Color(1f, 0.85f, 0.85f, 0.8f));
            RectTransform poison = Fill("Poison", track, new Color(0.35f, 0.85f, 0.3f, 1f));
            RectTransform health = Fill("Health", track, UITheme.Crimson);
            TMP_Text healthLabel = Label(track, "HealthLabel", "100 / 100", 32, UITheme.Text, Vector2.zero, new Vector2(340f, 44f));

            Button pause = CircleButton("PauseButton", safe, UITheme.HudChip, topRight, new Vector2(-24f, -28f), 108f);
            Icon("Icon", pause.transform, _pause, UITheme.Text, Vector2.zero, 48f);

            // Hint toast and hidden badge
            Image hint = Box("HintToast", safe, _ink, UITheme.HudChip, top, new Vector2(0f, -170f), new Vector2(980f, 96f));
            hint.raycastTarget = false;
            TMP_Text hintLabel = Label(hint.transform, "Label", "", 32, UITheme.Text, Vector2.zero, new Vector2(930f, 80f));
            hint.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            HintToast toast = hint.gameObject.AddComponent<HintToast>();
            Set(toast, "label", hintLabel);

            Image hidden = Pill("HiddenBadge", safe, UITheme.Teal, top, new Vector2(0f, -290f), new Vector2(300f, 76f));
            Label(hidden.transform, "Label", "HIDDEN", 34, UITheme.Text, Vector2.zero, new Vector2(280f, 60f));
            hidden.gameObject.AddComponent<PopIn>();
            hidden.gameObject.SetActive(false);

            BuildJoystick(safe);

            // Coins and heal, just above the joystick zone on the thumb side
            Vector2 aboveZone = new Vector2(1f, 0.34f);
            Image coinChip = Pill("Coins", safe, UITheme.HudChip, aboveZone, new Vector2(-24f, 152f), new Vector2(210f, 76f));
            coinChip.rectTransform.pivot = new Vector2(1f, 0f);
            Icon("Icon", coinChip.transform, _coin, UITheme.Gold, new Vector2(-58f, 0f), 48f);
            TMP_Text coins = Label(coinChip.transform, "CoinsLabel", "50", 38, UITheme.Gold, new Vector2(28f, 0f), new Vector2(110f, 56f));

            Button heal = PillButton("HealButton", safe, UITheme.Teal, aboveZone, new Vector2(-24f, 24f), new Vector2(290f, 112f));
            ((RectTransform)heal.transform).pivot = new Vector2(1f, 0f);
            Icon("Heart", heal.transform, _heart, UITheme.Text, new Vector2(-88f, 0f), 54f);
            Label(heal.transform, "Amount", "+35", 34, UITheme.Text, new Vector2(-30f, 0f), new Vector2(70f, 56f));
            Icon("Coin", heal.transform, _coin, UITheme.Gold, new Vector2(34f, 0f), 40f);
            TMP_Text price = Label(heal.transform, "PriceLabel", "50", 38, UITheme.Text, new Vector2(92f, 0f), new Vector2(76f, 56f));

            // Abilities, above the coins on the thumb side
            Button chime = CircleButton("ChimeButton", safe, UITheme.PanelRaised, aboveZone, new Vector2(-24f, 252f), 170f);
            ((RectTransform)chime.transform).pivot = new Vector2(1f, 0f);
            TMP_Text chimeLabel = Label(chime.transform, "Label", "CHIME\n2", 28, UITheme.Text, new Vector2(0f, -22f), new Vector2(110f, 66f));
            Icon("Icon", chime.transform, _note, UITheme.Text, new Vector2(0f, 34f), 42f);
            Image chimeKnob = Icon("Knob", chime.transform, _circle, new Color(0.4f, 0.85f, 1f, 0.75f), Vector2.zero, 90f);
            chimeKnob.gameObject.SetActive(false);
            Set(chime.gameObject.AddComponent<ChimeStick>(), "knob", chimeKnob.rectTransform);
            Button super = CircleButton("SuperButton", safe, UITheme.Crimson, aboveZone, new Vector2(-24f, 446f), 190f);
            ((RectTransform)super.transform).pivot = new Vector2(1f, 0f);
            TMP_Text superLabel = Label(super.transform, "Label", "SUPER\n0/3", 28, UITheme.Text, new Vector2(0f, -14f), new Vector2(120f, 66f));
            Icon("Icon", super.transform, _burst, UITheme.Gold, new Vector2(0f, 40f), 50f);
            RectTransform superTrack = Stretch("Charge", super.transform);
            superTrack.anchorMin = new Vector2(0.3f, 0.2f);
            superTrack.anchorMax = new Vector2(0.7f, 0.25f);
            superTrack.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
            RectTransform superFill = Fill("Fill", superTrack, UITheme.Gold);

            Image alarm = Pill("AlarmBar", safe, UITheme.HudChip, top, new Vector2(0f, -385f), new Vector2(520f, 72f));
            alarm.raycastTarget = false;
            RectTransform alarmTrack = Stretch("Track", alarm.transform);
            alarmTrack.offsetMin = new Vector2(16f, 16f);
            alarmTrack.offsetMax = new Vector2(-16f, -16f);
            RectTransform alarmFill = Fill("Fill", alarmTrack, UITheme.Crimson);
            Label(alarm.transform, "Label", "ALARM", 34, UITheme.Text, Vector2.zero, new Vector2(300f, 50f));
            alarm.gameObject.SetActive(false);

            // Pause
            GameObject pausePanel = Overlay("PausePanel", canvas.transform, new Vector2(760f, 700f), out Transform pauseCard);
            Label(pauseCard, "Title", "PAUSED", 76, UITheme.Text, new Vector2(0f, 240f), new Vector2(600f, 100f));
            Button resume = CardButton(pauseCard, "ResumeButton", "RESUME", UITheme.Crimson, new Vector2(0f, 65f), new Vector2(600f, 132f));
            Button pauseRestart = CardButton(pauseCard, "RestartButton", "RESTART", UITheme.PanelRaised, new Vector2(0f, -95f), new Vector2(600f, 112f));
            Button pauseMenu = CardButton(pauseCard, "MenuButton", "MAIN MENU", UITheme.PanelRaised, new Vector2(0f, -230f), new Vector2(600f, 112f));

            // Win
            GameObject winPanel = Overlay("WinPanel", canvas.transform, new Vector2(920f, 1240f), out Transform winCard);
            Label(winCard, "Title", "MISSION COMPLETE", 66, UITheme.Gold, new Vector2(0f, 535f), new Vector2(860f, 90f));
            TMP_Text winSubtitle = Label(winCard, "Subtitle", "Level 2 unlocked", 36, UITheme.Muted, new Vector2(0f, 460f), new Vector2(800f, 56f));

            var stars = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                bool middle = i == 1;
                Image star = Icon($"Star_{i + 1}", winCard, _star, UITheme.Gold,
                    new Vector2((i - 1) * 225f, middle ? 325f : 295f), middle ? 230f : 180f);
                PopIn pop = star.gameObject.AddComponent<PopIn>();
                Set(pop, "delay", 0.25f + i * 0.22f);
                Set(pop, "duration", 0.35f);
                Set(pop, "startScale", 0f);
                stars[i] = star;
            }

            string[] objectiveText = { "Target eliminated", "Every guard down", "Unseen and unhurt" };
            var objectives = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                Image row = Pill($"Objective_{i + 1}", winCard, UITheme.PanelRaised, Center, new Vector2(0f, 125f - i * 78f), new Vector2(700f, 66f));
                objectives[i] = Label(row.transform, "Label", objectiveText[i], 34, UITheme.Text, Vector2.zero, new Vector2(660f, 56f));
            }

            TMP_Text winTime = Label(winCard, "TimeLabel", "", 34, UITheme.Muted, new Vector2(0f, -120f), new Vector2(800f, 50f));
            TMP_Text winCoins = Label(winCard, "CoinsEarnedLabel", "", 44, UITheme.Gold, new Vector2(0f, -185f), new Vector2(800f, 60f));
            Button next = CardButton(winCard, "NextLevelButton", "NEXT LEVEL", UITheme.Crimson, new Vector2(0f, -310f), new Vector2(720f, 140f));
            Button winReplay = CardButton(winCard, "ReplayButton", "REPLAY", UITheme.PanelRaised, new Vector2(-185f, -475f), new Vector2(350f, 112f));
            Button winMenu = CardButton(winCard, "MenuButton", "MENU", UITheme.PanelRaised, new Vector2(185f, -475f), new Vector2(350f, 112f));

            // Fail. The dimmed backdrop is itself a retry button.
            GameObject failPanel = Overlay("FailPanel", canvas.transform, new Vector2(860f, 760f), out Transform failCard);
            failCard.GetComponent<Image>().raycastTarget = false;
            Button tapAnywhere = failPanel.AddComponent<Button>();
            tapAnywhere.transition = Selectable.Transition.None;
            TMP_Text failTitle = Label(failCard, "Title", "DETECTED", 84, UITheme.Crimson, new Vector2(0f, 250f), new Vector2(800f, 110f));
            TMP_Text failReason = Label(failCard, "ReasonLabel", "", 38, UITheme.Text, new Vector2(0f, 150f), new Vector2(780f, 60f));
            Label(failCard, "TapPrompt", "Tap anywhere to retry", 30, UITheme.Muted, new Vector2(0f, 80f), new Vector2(780f, 50f));
            Button retry = CardButton(failCard, "RetryButton", "RETRY", UITheme.Crimson, new Vector2(0f, -70f), new Vector2(640f, 140f));
            Button failMenu = CardButton(failCard, "MenuButton", "MAIN MENU", UITheme.PanelRaised, new Vector2(0f, -240f), new Vector2(640f, 108f));

            HUDController hud = canvas.AddComponent<HUDController>();
            Set(hud, "levelLabel", level);
            Set(hud, "levelTitleLabel", levelTitle);
            Set(hud, "hintToast", toast);
            Set(hud, "hpFill", health);
            Set(hud, "hpTrail", trail);
            Set(hud, "hpPoison", poison);
            Set(hud, "hpLabel", healthLabel);
            Set(hud, "chimeButton", chime);
            Set(hud, "chimeLabel", chimeLabel);
            Set(hud, "superButton", super);
            Set(hud, "superLabel", superLabel);
            Set(hud, "superFill", superFill);
            Set(hud, "alarmBar", alarm.gameObject);
            Set(hud, "alarmFill", alarmFill);
            Set(hud, "hiddenBadge", hidden.gameObject);
            Set(hud, "pauseButton", pause);
            Set(hud, "healButton", heal);
            Set(hud, "healPriceLabel", price);
            Set(hud, "coinsLabel", coins);
            Set(hud, "pausePanel", pausePanel);
            Set(hud, "winPanel", winPanel);
            Set(hud, "failPanel", failPanel);
            Set(hud, "winSubtitleLabel", winSubtitle);
            Set(hud, "winStars", stars);
            Set(hud, "winObjectiveLabels", objectives);
            Set(hud, "winTimeLabel", winTime);
            Set(hud, "winCoinsLabel", winCoins);
            Set(hud, "failTitleLabel", failTitle);
            Set(hud, "failReasonLabel", failReason);
            Set(hud, "resumeButton", resume);
            Set(hud, "pauseRestartButton", pauseRestart);
            Set(hud, "pauseMenuButton", pauseMenu);
            Set(hud, "nextLevelButton", next);
            Set(hud, "winReplayButton", winReplay);
            Set(hud, "winMenuButton", winMenu);
            Set(hud, "failOneTapRestartButton", tapAnywhere);
            Set(hud, "failRetryButton", retry);
            Set(hud, "failMenuButton", failMenu);

            PrefabUtility.SaveAsPrefabAsset(canvas, prefabPath);
            Object.DestroyImmediate(canvas);
        }

        /// <summary>Builds the menu canvas in the currently open scene.</summary>
        public static void BuildMainMenu(LevelRegistry registry, MenuStage stage)
        {
            Prepare();
            GameObject canvas = CreateCanvas("MenuCanvas", 0);
            Vector2 topLeft = new Vector2(0f, 1f), top = new Vector2(0.5f, 1f), topRight = new Vector2(1f, 1f), bottom = new Vector2(0.5f, 0f);

            // The stage shows through; only the title and the buttons are darkened behind.
            foreach (bool high in new[] { true, false })
            {
                RectTransform shade = Stretch(high ? "ShadeTop" : "ShadeBottom", canvas.transform);
                shade.anchorMin = new Vector2(0f, high ? 0.62f : 0f);
                shade.anchorMax = new Vector2(1f, high ? 1f : 0.42f);
                Image dark = shade.gameObject.AddComponent<Image>();
                dark.sprite = high ? _fade : FadeUpSprite();
                dark.color = UITheme.Background;
                dark.raycastTarget = false;
            }

            RectTransform safe = Stretch("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // Main panel
            RectTransform main = Screen("MainPanel", safe);
            Image coinChip = Pill("Coins", main, UITheme.HudChip, topLeft, new Vector2(32f, -32f), new Vector2(230f, 84f));
            Icon("Icon", coinChip.transform, _coin, UITheme.Gold, new Vector2(-64f, 0f), 52f);
            TMP_Text coins = Label(coinChip.transform, "CoinsLabel", "50", 40, UITheme.Gold, new Vector2(30f, 0f), new Vector2(120f, 60f));
            Image starChip = Pill("Stars", main, UITheme.HudChip, topRight, new Vector2(-32f, -32f), new Vector2(230f, 84f));
            Icon("Icon", starChip.transform, _star, UITheme.Gold, new Vector2(-64f, 0f), 54f);
            TMP_Text starTotal = Label(starChip.transform, "StarsLabel", "0/45", 38, UITheme.Text, new Vector2(30f, 0f), new Vector2(130f, 60f));

            TMP_Text word1 = Label(main, "TitleTop", "SHADOW", 132, UITheme.Text, Vector2.zero, new Vector2(1000f, 160f));
            Pin(word1.rectTransform, top, new Vector2(0f, -196f));
            TMP_Text word2 = Label(main, "TitleBottom", "STRIKE", 132, UITheme.Crimson, Vector2.zero, new Vector2(1000f, 160f));
            Pin(word2.rectTransform, top, new Vector2(0f, -304f));
            word1.characterSpacing = word2.characterSpacing = 6f;

            // Endless mode leads; the campaign waits behind a smaller button while its future is open.
            Button endless = RoundButton("EndlessButton", main, UITheme.Crimson, bottom, new Vector2(0f, 372f), new Vector2(924f, 212f));
            Label(endless.transform, "Label", "ENTER THE STORM", 72, UITheme.Text, new Vector2(0f, 26f), new Vector2(840f, 92f));
            TMP_Text endlessDetail = Label(endless.transform, "Detail", "Outrun the Shadow Storm", 34, UITheme.Text, new Vector2(0f, -54f), new Vector2(840f, 46f));

            Button MenuCard(string name, string label, float x, out TMP_Text detail)
            {
                Button card = RoundButton(name, main, UITheme.PanelRaised, bottom, new Vector2(x, 188f), new Vector2(296f, 156f));
                Label(card.transform, "Label", label, 40, UITheme.Text, new Vector2(0f, 22f), new Vector2(262f, 54f));
                detail = Label(card.transform, "Detail", string.Empty, 24, UITheme.Muted, new Vector2(0f, -32f), new Vector2(262f, 36f));
                return card;
            }
            Button skins = MenuCard("SkinsButton", "SKINS", -314f, out TMP_Text skinsDetail);
            Button supers = MenuCard("SupersButton", "SUPERS", 0f, out TMP_Text supersDetail);
            Button levels = MenuCard("LevelSelectButton", "CAMPAIGN", 314f, out TMP_Text playDetail);

            Button fps = PillButton("FpsToggleButton", main, UITheme.Panel, bottom, new Vector2(-316f, 56f), new Vector2(290f, 96f));
            TMP_Text fpsLabel = Label(fps.transform, "Label", "30 FPS", 32, UITheme.Muted, Vector2.zero, new Vector2(270f, 60f));
            Button glowButton = PillButton("GlowToggleButton", main, UITheme.Panel, bottom, new Vector2(0f, 56f), new Vector2(290f, 96f));
            TMP_Text glowLabel = Label(glowButton.transform, "Label", "GLOW ON", 32, UITheme.Muted, Vector2.zero, new Vector2(270f, 60f));
            Button reset = PillButton("ResetProgressButton", main, UITheme.Panel, bottom, new Vector2(316f, 56f), new Vector2(290f, 96f));
            TMP_Text resetLabel = Label(reset.transform, "Label", "RESET PROGRESS", 26, UITheme.Muted, Vector2.zero, new Vector2(270f, 60f));

            // Level select
            RectTransform select = Screen("LevelSelectPanel", safe);
            Backdrop(select);
            Button back = CircleButton("BackButton", select, UITheme.PanelRaised, topLeft, new Vector2(32f, -32f), 108f);
            Icon("Icon", back.transform, _chevron, UITheme.Text, Vector2.zero, 56f);
            TMP_Text selectTitle = Label(select, "SelectTitle", "CONTRACTS", 64, UITheme.Text, Vector2.zero, new Vector2(700f, 90f));
            Pin(selectTitle.rectTransform, top, new Vector2(0f, -86f));

            RectTransform scroll = Stretch("LevelScrollView", select);
            scroll.offsetMin = new Vector2(40f, 24f);
            scroll.offsetMax = new Vector2(-40f, -176f);
            ScrollRect scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;

            RectTransform viewport = Stretch("Viewport", scroll);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear; // lets drags start in the gaps
            scrollRect.viewport = viewport;

            RectTransform grid = Stretch("LevelGrid", viewport);
            grid.anchorMin = new Vector2(0f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(460f, 260f);
            layout.spacing = new Vector2(28f, 28f);
            layout.padding = new RectOffset(0, 0, 12, 24);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            layout.childAlignment = TextAnchor.UpperCenter;
            grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = grid;

            LevelCard template = BuildLevelCard(select);

            MainMenuController controller = canvas.AddComponent<MainMenuController>();
            Set(controller, "levelRegistry", registry);
            Set(controller, "mainPanel", main.gameObject);
            Set(controller, "levelSelectPanel", select.gameObject);
            Set(controller, "playDetailLabel", playDetail);
            Set(controller, "openLevelSelectButton", levels);
            Set(controller, "endlessButton", endless);
            Set(controller, "endlessDetailLabel", endlessDetail);
            Set(controller, "fpsToggleButton", fps);
            Set(controller, "fpsToggleLabel", fpsLabel);
            Set(controller, "glowToggleButton", glowButton);
            Set(controller, "glowToggleLabel", glowLabel);
            Set(controller, "resetProgressButton", reset);
            Set(controller, "resetProgressLabel", resetLabel);
            Set(controller, "backToMainButton", back);
            Set(controller, "coinsLabel", coins);
            Set(controller, "starsLabel", starTotal);
            Set(controller, "levelButtonContainer", grid);
            Set(controller, "levelCardTemplate", template);

            BuildSuperShop(canvas, safe, main, supers, supersDetail);
            BuildSkinShop(canvas, safe, main, skins, skinsDetail, stage);
            select.gameObject.SetActive(false);
        }

        private static void BuildSuperShop(GameObject canvas, RectTransform safe, RectTransform main, Button open, TMP_Text openDetail)
        {
            Vector2 topLeft = new Vector2(0f, 1f), top = new Vector2(0.5f, 1f), topRight = new Vector2(1f, 1f);
            RectTransform shop = Screen("SuperShopPanel", safe);
            Backdrop(shop);
            Button back = CircleButton("BackButton", shop, UITheme.PanelRaised, topLeft, new Vector2(32f, -32f), 108f);
            Icon("Icon", back.transform, _chevron, UITheme.Text, Vector2.zero, 56f);
            TMP_Text title = Label(shop, "Title", "SUPERS", 64, UITheme.Text, Vector2.zero, new Vector2(500f, 90f));
            Pin(title.rectTransform, top, new Vector2(0f, -86f));
            Image coinChip = Pill("Coins", shop, UITheme.HudChip, topRight, new Vector2(-32f, -44f), new Vector2(230f, 84f));
            Icon("Icon", coinChip.transform, _coin, UITheme.Gold, new Vector2(-64f, 0f), 52f);
            TMP_Text coins = Label(coinChip.transform, "CoinsLabel", "50", 40, UITheme.Gold, new Vector2(30f, 0f), new Vector2(120f, 60f));

            var buttons = new Object[SuperShop.Names.Length];
            var states = new Object[SuperShop.Names.Length];
            var backgrounds = new Object[SuperShop.Names.Length];
            for (int i = 0; i < SuperShop.Names.Length; i++)
            {
                Button card = RoundButton($"SuperCard_{i + 1}", shop, UITheme.PanelRaised, Center, new Vector2(0f, 420f - i * 370f), new Vector2(940f, 330f));
                Label(card.transform, "Name", SuperShop.Names[i], 58, UITheme.Text, new Vector2(0f, 95f), new Vector2(880f, 76f));
                Label(card.transform, "Description", SuperShop.Descriptions[i], 34, UITheme.Text, new Vector2(0f, 0f), new Vector2(860f, 100f));
                states[i] = Label(card.transform, "State", "", 40, UITheme.Text, new Vector2(0f, -102f), new Vector2(860f, 60f));
                buttons[i] = card;
                backgrounds[i] = card.GetComponent<Image>();
                Voice(card, UiSound.None);
            }

            SuperShopController controller = canvas.AddComponent<SuperShopController>();
            Set(controller, "mainPanel", main.gameObject);
            Set(controller, "shopPanel", shop.gameObject);
            Set(controller, "openButton", open);
            Set(controller, "openDetailLabel", openDetail);
            Set(controller, "backButton", back);
            Set(controller, "coinsLabel", coins);
            Set(controller, "cardButtons", buttons);
            Set(controller, "cardStates", states);
            Set(controller, "cardBackgrounds", backgrounds);
            shop.gameObject.SetActive(false);
        }

        // Hides the stage behind a page of its own, out past the safe area's edges.
        private static void Backdrop(Transform page)
        {
            RectTransform back = Stretch("Backdrop", page);
            back.offsetMin = new Vector2(-300f, -300f);
            back.offsetMax = new Vector2(300f, 300f);
            Color dark = UITheme.Background;
            dark.a = 0.93f;
            back.gameObject.AddComponent<Image>().color = dark;
        }

        private static void BuildSkinShop(GameObject canvas, RectTransform safe, RectTransform main, Button open, TMP_Text openDetail, MenuStage stage)
        {
            Vector2 topLeft = new Vector2(0f, 1f), top = new Vector2(0.5f, 1f), topRight = new Vector2(1f, 1f), bottom = new Vector2(0.5f, 0f);
            RectTransform shop = Screen("SkinShopPanel", safe);
            Button back = CircleButton("BackButton", shop, UITheme.PanelRaised, topLeft, new Vector2(32f, -32f), 120f);
            Icon("Icon", back.transform, _chevron, UITheme.Text, Vector2.zero, 60f);
            TMP_Text title = Label(shop, "Title", "SKINS", 72, UITheme.Text, Vector2.zero, new Vector2(500f, 90f));
            Pin(title.rectTransform, top, new Vector2(0f, -90f));
            Image coinChip = Pill("Coins", shop, UITheme.HudChip, topRight, new Vector2(-32f, -44f), new Vector2(230f, 84f));
            Icon("Icon", coinChip.transform, _coin, UITheme.Gold, new Vector2(-64f, 0f), 52f);
            TMP_Text coins = Label(coinChip.transform, "CoinsLabel", "50", 40, UITheme.Gold, new Vector2(30f, 0f), new Vector2(120f, 60f));

            int count = SkinShop.Names.Length;
            var buttons = new Object[count];
            var states = new Object[count];
            var backgrounds = new Object[count];
            for (int i = 0; i < count; i++)
            {
                Button card = RoundButton($"SkinCard_{i + 1}", shop, UITheme.PanelRaised, bottom, new Vector2((i - (count - 1) * 0.5f) * 330f, 236f), new Vector2(312f, 200f));
                Label(card.transform, "Name", SkinShop.Names[i], 34, UITheme.Text, new Vector2(0f, 30f), new Vector2(276f, 90f)).textWrappingMode = TextWrappingModes.Normal;
                states[i] = Label(card.transform, "State", string.Empty, 28, UITheme.Muted, new Vector2(0f, -56f), new Vector2(276f, 42f));
                buttons[i] = card;
                backgrounds[i] = card.GetComponent<Image>();
            }
            Button wear = RoundButton("WearButton", shop, UITheme.Crimson, bottom, new Vector2(0f, 64f), new Vector2(972f, 148f));
            TMP_Text wearLabel = Label(wear.transform, "Label", "WEAR", 50, UITheme.Text, Vector2.zero, new Vector2(900f, 80f));
            Voice(wear, UiSound.None); // the shop itself answers, by whether it could be paid

            SkinShopController controller = canvas.AddComponent<SkinShopController>();
            Set(controller, "stage", stage);
            Set(controller, "mainPanel", main.gameObject);
            Set(controller, "shopPanel", shop.gameObject);
            Set(controller, "openButton", open);
            Set(controller, "openDetailLabel", openDetail);
            Set(controller, "backButton", back);
            Set(controller, "coinsLabel", coins);
            Set(controller, "cardButtons", buttons);
            Set(controller, "cardStates", states);
            Set(controller, "cardBackgrounds", backgrounds);
            Set(controller, "wearButton", wear);
            Set(controller, "wearLabel", wearLabel);
            Voice(open, UiSound.Page);
            Voice(back, UiSound.Page);
            shop.gameObject.SetActive(false);
        }

        internal static void Voice(Button button, UiSound sound) =>
            Apply(button.GetComponent<PressFeedback>(), "sound", p => p.enumValueIndex = (int)sound);

        private static LevelCard BuildLevelCard(Transform parent)
        {
            Button button = RoundButton("LevelCardTemplate", parent, Color.white, Center, Vector2.zero, new Vector2(460f, 260f));
            Image background = button.GetComponent<Image>();
            background.color = UITheme.PanelRaised;
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white; // locked cards are styled by LevelCard itself
            button.colors = colors;

            TMP_Text number = Label(button.transform, "Number", "01", 80, UITheme.Text, new Vector2(0f, 62f), new Vector2(420f, 96f));
            TMP_Text title = Label(button.transform, "Title", "Title", 34, UITheme.Text, new Vector2(0f, -12f), new Vector2(430f, 48f));

            RectTransform row = Stretch("Stars", button.transform);
            var stars = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                stars[i] = Icon($"Star_{i + 1}", row, _star, UITheme.Gold, new Vector2((i - 1) * 78f, -78f), 66f);
            }
            Image lockIcon = Icon("Lock", button.transform, _lock, UITheme.Muted, new Vector2(0f, -78f), 68f);

            LevelCard card = button.gameObject.AddComponent<LevelCard>();
            Set(card, "background", background);
            Set(card, "button", button);
            Set(card, "numberLabel", number);
            Set(card, "titleLabel", title);
            Set(card, "starRow", row.gameObject);
            Set(card, "stars", stars);
            Set(card, "lockIcon", lockIcon.gameObject);
            button.gameObject.SetActive(false);
            return card;
        }

        // A bar segment whose right anchor is the filled fraction.
        private static RectTransform Fill(string name, Transform parent, Color color)
        {
            RectTransform rect = Stretch(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = _brush;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static void BuildJoystick(Transform safe)
        {
            RectTransform zone = Stretch("JoystickZone", safe);
            zone.anchorMax = new Vector2(1f, 0.34f);
            zone.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);

            Image stickBase = Icon("JoystickBackground", zone, _disc, new Color(1f, 0.96f, 0.9f, 0.32f), Vector2.zero, 240f);
            Image handle = Icon("JoystickHandle", stickBase.transform, _disc, new Color(1f, 0.96f, 0.9f, 0.85f), Vector2.zero, 112f);

            VirtualJoystick joystick = zone.gameObject.AddComponent<VirtualJoystick>();
            Set(joystick, "background", stickBase.rectTransform);
            Set(joystick, "handle", handle.rectTransform);
        }

        // ---------------------------------------------------------------- Widgets

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private static GameObject CreateCanvas(string name, int sortingOrder)
        {
            var obj = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = obj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            // Expand never makes the canvas smaller than the reference, so nothing is cut off.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return obj;
        }

        internal static RectTransform Stretch(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        // A full menu page that fades and scales in when shown.
        private static RectTransform Screen(string name, Transform parent)
        {
            RectTransform rect = Stretch(name, parent);
            CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
            PopIn pop = rect.gameObject.AddComponent<PopIn>();
            Set(pop, "startScale", 0.96f);
            Set(pop, "fade", group);
            return rect;
        }

        private static void Pin(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = position;
        }

        internal static Image Box(string name, Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.pivot = anchor;
            rect.sizeDelta = size;
            Pin(rect, anchor, position);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        internal static Image Pill(string name, Transform parent, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = Box(name, parent, _ink, color, anchor, position, size);
            image.pixelsPerUnitMultiplier = Mathf.Max(1f, 100f / size.y); // finer edges on small chips
            return image;
        }

        internal static Image Icon(string name, Transform parent, Sprite sprite, Color color, Vector2 position, float size)
        {
            Image image = Box(name, parent, sprite, color, Center, position, new Vector2(size, size));
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        internal static TMP_Text Label(Transform parent, string name, string content, float size, Color color, Vector2 position, Vector2 area)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<TextMeshProUGUI>();
            text.font = _font;
            text.text = content;
            text.fontStyle = FontStyles.Normal; // the font itself is heavy
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = size;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = area;
            text.rectTransform.anchoredPosition = position;
            return text;
        }

        internal static Button AsButton(Image image)
        {
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.55f, 0.65f);
            button.colors = colors;

            Shadow shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -8f);
            image.gameObject.AddComponent<PressFeedback>();
            return button;
        }

        internal static Button RoundButton(string name, Transform parent, Color color, Vector2 anchor, Vector2 position, Vector2 size) =>
            AsButton(Box(name, parent, _rounded, color, anchor, position, size));

        internal static Button PillButton(string name, Transform parent, Color color, Vector2 anchor, Vector2 position, Vector2 size) =>
            AsButton(Box(name, parent, _rounded, color, anchor, position, size));

        internal static Button CircleButton(string name, Transform parent, Color color, Vector2 anchor, Vector2 position, float size) =>
            AsButton(Round(name, parent, color, anchor, position, size));

        /// <summary>A round plate with a ragged ring.</summary>
        internal static Image Round(string name, Transform parent, Color color, Vector2 anchor, Vector2 position, float size)
        {
            Image image = Box(name, parent, _disc, color, anchor, position, new Vector2(size, size));
            image.type = Image.Type.Simple;
            return image;
        }

        private static Button CardButton(Transform parent, string name, string label, Color color, Vector2 position, Vector2 size)
        {
            Button button = RoundButton(name, parent, color, Center, position, size);
            Label(button.transform, "Label", label, 46, UITheme.Text, Vector2.zero, size - new Vector2(40f, 40f));
            return button;
        }

        private static GameObject Overlay(string name, Transform canvas, Vector2 cardSize, out Transform card)
        {
            RectTransform root = Stretch(name, canvas);
            root.gameObject.AddComponent<Image>().color = UITheme.Scrim;
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();

            Image panel = Box("Card", root, _panel, Color.white, Center, Vector2.zero, cardSize);
            PopIn pop = panel.gameObject.AddComponent<PopIn>();
            Set(pop, "fade", group);
            card = panel.transform;
            return root.gameObject;
        }

        // ---------------------------------------------------------------- Serialized field wiring

        private static void Set(Object target, string field, Object value) => Apply(target, field, p => p.objectReferenceValue = value);

        private static void Set(Object target, string field, float value) => Apply(target, field, p => p.floatValue = value);

        private static void Set(Object target, string field, Object[] values) => Apply(target, field, p =>
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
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

        // ---------------------------------------------------------------- Sprites
        // Shapes are tested on a -1..1 square (y up) and supersampled for smooth edges.

        internal static void Prepare()
        {
            _font = ShadowStrikeAssetBuilder.GetOrCreateTmpFont();
            Directory.CreateDirectory(UiArtRoot);
            AssetDatabase.Refresh();

            // The Bloodlines pack paints in black and red. These copies are painted in white instead, so that the
            // game can go on tinting them, and keep the pack's ragged ink edges.
            const string Pack = "Assets/Alebardium/Bloodlines UI/Textures/";
            _rounded = Repaint("ui_button.png", Pack + "Button/Button1/Status_Pressed.png", 2, 18, new RectInt(0, 0, 610, 184),
                c => { float light = Mathf.Clamp01(c.r / 0.74f); return new Color(0.1f + 0.9f * light, 0.1f + 0.9f * light, 0.1f + 0.9f * light, c.a); });
            _ink = Repaint("ui_ink.png", Pack + "Button/Button1/Status_Grey_Default.png", 2, 18, new RectInt(0, 0, 606, 178),
                c => { float light = 0.74f + 0.26f * Mathf.Clamp01(c.grayscale / 0.2f); return new Color(light, light, light, c.a); });
            _panel = Repaint("ui_panel.png", Pack + "Frame/Frame_main_menu_red.png", 2, 44, new RectInt(0, 0, 1011, 1249), c => c);
            _brush = Repaint("ui_brush.png", Pack + "Button/Button1/Status_Pressed.png", 2, 0, new RectInt(24, 24, 556, 130),
                c => { float light = 0.45f + 0.55f * Mathf.Clamp01(c.r / 0.76f); return new Color(light, light, light, 1f); });
            _disc = Repaint("ui_disc.png", Pack + "Progress_Bar/Round/Progress_Bar_Round_empty_v1_v4.png", 1, 0, new RectInt(0, 0, 330, 330),
                c => { float light = 0.24f + 0.76f * Mathf.Clamp01((c.grayscale - 0.08f) / 0.3f); return new Color(light, light, light, c.a); });

            _circle = Shape("ui_circle.png", 128, 63, (x, y) => x * x + y * y <= 0.99f);
            _ring = Shape("ui_ring.png", 128, 0, (x, y) => x * x + y * y <= 0.99f && x * x + y * y >= 0.86f);
            _star = PackIcon("ui_star.png", 935, 113, 46);
            _heart = PackIcon("ui_heart.png", 164, 268, 40);
            _lock = PackIcon("ui_lock.png", 649, 264, 42);
            _pause = PackIcon("ui_pause.png", 558, 268, 42);
            _coin = PackIcon("ui_coin.png", 498, 427, 36);
            _chevron = PackIcon("ui_chevron.png", 300, 910, 44);
            _note = PackIcon("ui_note.png", 732, 420, 48);
            _burst = PackIcon("ui_burst.png", 84, 587, 56);
            _fade = Texture("ui_fade.png", 4, 64, 0, (px, py) => new Color(1f, 1f, 1f, py / 63f));
        }

        // One of the Modern GDR pack's white icons, by where its middle lies on their sheet, counted from the top left.
        private static Sprite PackIcon(string fileName, int x, int y, int half) =>
            Repaint(fileName, "Assets/Modern GDR - Free icons pack/00_Atlas/BrightIcons.png", 1, 0, new RectInt(x - half, 1024 - y - half, half * 2, half * 2), c => new Color(1f, 1f, 1f, c.a));

        // Part of a pack's picture, made smaller and coloured anew, as a sprite of ours. The pack is only read.
        private static Sprite Repaint(string fileName, string source, int shrink, int border, RectInt part, Func<Color, Color> paint)
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            picture.LoadImage(File.ReadAllBytes(source));
            Color[] pixels = picture.GetPixels();
            int wide = picture.width;
            Object.DestroyImmediate(picture);
            return Texture(fileName, part.width / shrink, part.height / shrink, border, (px, py) =>
            {
                Color sum = Color.clear;
                for (int y = 0; y < shrink; y++)
                {
                    for (int x = 0; x < shrink; x++)
                    {
                        Color c = pixels[(part.y + py * shrink + y) * wide + part.x + px * shrink + x];
                        sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                    }
                }
                float solid = sum.a / (shrink * shrink);
                return paint(sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, solid) : Color.clear);
            });
        }

        private static Sprite Shape(string fileName, int size, int border, Func<float, float, bool> inside)
        {
            const int samples = 4;
            return Texture(fileName, size, size, border, (px, py) =>
            {
                int hits = 0;
                for (int sy = 0; sy < samples; sy++)
                {
                    for (int sx = 0; sx < samples; sx++)
                    {
                        float x = (px + (sx + 0.5f) / samples) / size * 2f - 1f;
                        float y = (py + (sy + 0.5f) / samples) / size * 2f - 1f;
                        if (inside(x, y)) hits++;
                    }
                }
                return new Color(1f, 1f, 1f, hits / (float)(samples * samples));
            });
        }

        /// <summary>Pictures for the card schools and then the weapons, in the order endless mode's HUD expects.</summary>
        internal static Sprite[] DraftIcons()
        {
            return new[]
            {
                Shape("ui_school_shadow.png", 128, 0, (x, y) => x * x + y * y <= 0.72f && (x - 0.38f) * (x - 0.38f) + (y - 0.2f) * (y - 0.2f) > 0.5f),
                PackIcon("ui_school_blade.png", 534, 906, 48),
                PackIcon("ui_school_storm.png", 178, 577, 42),
                _heart,
                _star,
                PackIcon("ui_school_relic.png", 945, 752, 42),
                // A drop of venom.
                Shape("ui_school_venom.png", 128, 0, (x, y) => x * x + (y + 0.28f) * (y + 0.28f) <= 0.34f || y >= -0.05f && y <= 0.92f && Mathf.Abs(x) <= (0.92f - y) * 0.55f),
                // A spirit: a rounded head over a ragged hem, with two eyes.
                Shape("ui_school_spirit.png", 128, 0, (x, y) => (x * x + (y - 0.2f) * (y - 0.2f) <= 0.4f || Mathf.Abs(x) <= 0.63f && y <= 0.2f && y >= -0.72f + 0.14f * Mathf.Sin(x * 14f))
                    && (x - 0.23f) * (x - 0.23f) + (y - 0.26f) * (y - 0.26f) > 0.014f && (x + 0.23f) * (x + 0.23f) + (y - 0.26f) * (y - 0.26f) > 0.014f),
                PackIcon("ui_school_dash.png", 424, 910, 44),
                Shape("ui_weapon_katana.png", 128, 0, (x, y) => Sword(x, y, 0.88f, 0.075f)),
                // Two short blades crossed.
                Shape("ui_weapon_fangs.png", 128, 0, (x, y) => Sword(x * 1.25f, y * 1.25f, 0.62f, 0.12f) || Sword(-x * 1.25f, y * 1.25f, 0.62f, 0.12f)),
                Shape("ui_weapon_nodachi.png", 128, 0, (x, y) => Sword(x, y, 0.97f, 0.15f))
            };
        }

        // A sword from the bottom left to the top right: a blade that narrows to its point, a guard and a grip.
        private static bool Sword(float x, float y, float reach, float width)
        {
            float along = (x + y) * 0.7071f, across = Mathf.Abs((y - x) * 0.7071f);
            float tip = reach * 1.3f;
            if (along > -0.42f && along < tip) return across <= width * Mathf.Clamp01((tip - along) / 0.3f);
            if (along > -0.56f && along <= -0.42f) return across <= 0.3f;
            return along > -1.05f && along <= -0.56f && across <= 0.085f;
        }

        /// <summary>Solid at the bottom, fading out upward: a glow along the screen's lower edge.</summary>
        public static Sprite FadeUpSprite() => Texture("ui_fade_up.png", 4, 128, 0, (x, y) => new Color(1f, 1f, 1f, Mathf.Pow(1f - y / 127f, 1.8f)));

        private static Sprite Texture(string fileName, int width, int height, int border, Func<int, int, Color> pixel)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, pixel(x, y));
                }
            }
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            string path = $"{UiArtRoot}/{fileName}";
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Vector4 borders = Vector4.one * border;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                || importer.spriteBorder != borders)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = borders;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
