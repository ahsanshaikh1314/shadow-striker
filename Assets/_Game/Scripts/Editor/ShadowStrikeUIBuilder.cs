using ShadowStrike.Endless;
using ShadowStrike.Level;
using ShadowStrike.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ShadowStrike.Editor.UiKit;

namespace ShadowStrike.Editor
{
    /// <summary>Lays out the HUD both modes share and the main menu, from the pieces in UiKit. Colours come from UITheme.</summary>
    public static class ShadowStrikeUIBuilder
    {
        // ------------------------------------------------------------------------------------ in the game

        public static void BuildHud(string prefabPath)
        {
            UiKit.Prepare();
            GameObject canvas = UiKit.Canvas("GameHUD", 10);
            // One soft shade along the top in place of a box behind every number.
            Image shade = Stretch("TopShade", canvas.transform).gameObject.AddComponent<Image>();
            shade.rectTransform.anchorMin = new Vector2(0f, 0.84f);
            shade.sprite = FadeDown;
            shade.color = new Color(0f, 0f, 0f, 0.86f);
            shade.raycastTarget = false;
            // Red round the edges while health is low; the HUD brings it up and makes it beat.
            Image wound = Stretch("LowHealth", canvas.transform).gameObject.AddComponent<Image>();
            wound.sprite = Vignette;
            wound.color = new Color(0.75f, 0f, 0.03f, 0f);
            wound.raycastTarget = false;
            wound.enabled = false;
            RectTransform safe = Stretch("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // Health is the biggest thing along the top: a heart, a tall bar, and the number written on it.
            Picture("HealthIcon", safe, UiKit.Heart, UITheme.Crimson, TopLeft, new Vector2(20f, -17f), Vector2.one * 62f);
            Image[] health = Bar("Health", safe, TopLeft, new Vector2(92f, -18f), new Vector2(480f, 60f), new Color(1f, 0.86f, 0.8f, 0.9f), new Color(0.42f, 0.86f, 0.3f, 1f), UITheme.Crimson);
            TMP_Text healthLabel = Words("HealthLabel", safe, "100", 42f, UITheme.Text, TopLeft, new Vector2(92f, -18f), new Vector2(480f, 60f));
            healthLabel.fontStyle = FontStyles.Bold;
            TMP_Text level = Words("LevelLabel", safe, "LEVEL 01", 34f, UITheme.Text, TopLeft, new Vector2(40f, -92f), new Vector2(340f, 42f), TextAlignmentOptions.Left, 4f);
            TMP_Text levelTitle = Words("TitleLabel", safe, "First Shadow", 28f, UITheme.Muted, TopLeft, new Vector2(40f, -132f), new Vector2(400f, 36f), TextAlignmentOptions.Left);
            Button pause = Square("PauseButton", safe, UiKit.Pause, TopRight, new Vector2(-26f, -26f), 88f);

            Image hint = Picture("HintToast", safe, Band, new Color(0f, 0f, 0f, 0.85f), Top, new Vector2(0f, -190f), new Vector2(1060f, 110f));
            TMP_Text hintLabel = Words("Label", hint.transform, string.Empty, 34f, UITheme.Text, Center, Vector2.zero, new Vector2(900f, 80f));
            hint.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            HintToast toast = hint.gameObject.AddComponent<HintToast>();
            Set(toast, "label", hintLabel);

            Image hidden = Picture("HiddenBadge", safe, Band, new Color(0f, 0f, 0f, 0.6f), Top, new Vector2(0f, -300f), new Vector2(420f, 70f));
            hidden.rectTransform.pivot = Center;
            Words("Label", hidden.transform, "HIDDEN", 34f, new Color(0.4f, 0.95f, 0.88f, 1f), Center, Vector2.zero, new Vector2(300f, 50f), spacing: 14f);
            hidden.gameObject.AddComponent<PopIn>();
            hidden.gameObject.SetActive(false);

            Image alarm = Picture("AlarmBar", safe, Band, new Color(0.3f, 0f, 0f, 0.75f), Top, new Vector2(0f, -385f), new Vector2(560f, 96f));
            alarm.rectTransform.pivot = Center;
            Words("Label", alarm.transform, "ALARM", 38f, new Color(1f, 0.42f, 0.36f, 1f), Center, new Vector2(0f, 10f), new Vector2(400f, 50f), spacing: 16f);
            Image alarmFill = Line("Track", alarm.transform, Center, new Vector2(0f, -26f), new Vector2(300f, 5f), UITheme.Crimson);
            alarm.gameObject.SetActive(false);

            BuildJoystick(safe);
            Vector2 aboveZone = new Vector2(0f, 0.34f);

            // The campaign's coins and healing, above the joystick zone on the left: the right side belongs to the abilities
            RectTransform purse = Area("Purse", safe, aboveZone, new Vector2(24f, 158f), new Vector2(230f, 72f));
            purse.pivot = Vector2.zero;
            Picture("Icon", purse, UiKit.Coin, UITheme.Gold, new Vector2(0f, 0.5f), Vector2.zero, Vector2.one * 52f);
            TMP_Text coins = Words("CoinsLabel", purse, "50", 42f, UITheme.Gold, new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(150f, 56f), TextAlignmentOptions.Left);
            Button heal = Plain("HealButton", safe, null, aboveZone, new Vector2(24f, 24f), new Vector2(300f, 116f));
            ((RectTransform)heal.transform).pivot = Vector2.zero;
            Icon("Heart", heal.transform, UiKit.Heart, UITheme.Crimson, new Vector2(-92f, 0f), 54f);
            Words("Amount", heal.transform, "+35", 34f, UITheme.Text, Center, new Vector2(-32f, 0f), new Vector2(70f, 56f));
            Icon("Coin", heal.transform, UiKit.Coin, UITheme.Gold, new Vector2(34f, 0f), 38f);
            TMP_Text price = Words("PriceLabel", heal.transform, "50", 36f, UITheme.Text, Center, new Vector2(92f, 0f), new Vector2(76f, 56f));

            // Abilities, stacked up the right edge over the dash, where the thumb sweeps: pictures and rings, no words.
            // The chime counts, the super's runes light up as it charges. The chime is dragged to aim, so it stands on top,
            // in from the edge by more than the stick's reach (ChimeStick.range) and clear of the other two.
            Button chime = Round("ChimeButton", safe, UiKit.Bell, new Color(0.5f, 0.86f, 1f, 0.55f), BottomCorner, new Vector2(-185f, 790f), 200f, false, out Image chimeRing);
            ((RectTransform)chime.transform).pivot = Center;
            chimeRing.fillAmount = 1f;
            TMP_Text chimeLabel = Words("Label", chime.transform, "2", 36f, UITheme.Text, Center, new Vector2(64f, -64f), new Vector2(50f, 44f));
            Image knob = Icon("Knob", chime.transform, UiKit.Circle, new Color(0.4f, 0.85f, 1f, 0.75f), Vector2.zero, 92f);
            knob.gameObject.SetActive(false);
            Set(chime.gameObject.AddComponent<ChimeStick>(), "knob", knob.rectTransform);
            Button super = Round("SuperButton", safe, UiKit.Burst, UITheme.Crimson, BottomCorner, new Vector2(-160f, 515f), 196f, true, out Image superRing);
            ((RectTransform)super.transform).pivot = Center;
            TMP_Text superLabel = Words("Label", super.transform, "READY", 26f, UITheme.Gold, Center, new Vector2(0f, -114f), new Vector2(180f, 36f), spacing: 8f);

            // Pause
            GameObject pausePanel = Overlay("PausePanel", canvas.transform, new Vector2(820f, 1040f), "PAUSED", out Transform pauseCard, out _);
            Button resume = Chief("ResumeButton", pauseCard, "RESUME", Center, new Vector2(0f, 170f), new Vector2(620f, 164f));
            Button pauseRestart = Plain("RestartButton", pauseCard, "RESTART", Center, new Vector2(0f, 10f), new Vector2(620f, 128f));
            Button pauseBuffs = Plain("BuffsButton", pauseCard, "BUFFS", Center, new Vector2(0f, -134f), new Vector2(620f, 128f));
            Voice(pauseBuffs, UiSound.Page);
            Button pauseSettings = Plain("SettingsButton", pauseCard, "SETTINGS", Center, new Vector2(0f, -274f), new Vector2(620f, 128f));
            Button pauseMenu = Plain("MenuButton", pauseCard, "MAIN MENU", Center, new Vector2(0f, -414f), new Vector2(620f, 128f));
            GameObject settingsSheet = Overlay("PauseSettings", pausePanel.transform, new Vector2(920f, 1420f), "SETTINGS", out Transform settingsCard, out _);
            SettingsRows(settingsCard, 390f);
            Button settingsDone = Chief("BackButton", settingsCard, "BACK", Center, new Vector2(0f, -600f), new Vector2(620f, 148f));
            settingsSheet.SetActive(false);
            // The buff tree, over the pause screen, with the cards held in this run marked.
            RectTransform buffsSheet = Stretch("PauseBuffs", pausePanel.transform);
            buffsSheet.gameObject.AddComponent<SafeAreaFitter>();
            Buffs(buffsSheet, out Button buffsDone);
            buffsSheet.gameObject.SetActive(false);
            GoesBack(resume);
            GoesBack(settingsDone, 20);
            GoesBack(buffsDone, 20);

            // Won, in the campaign
            GameObject winPanel = Overlay("WinPanel", canvas.transform, new Vector2(940f, 1300f), "COMPLETE", out Transform winCard, out _);
            TMP_Text winSubtitle = Words("Subtitle", winCard, "Level 2 unlocked", 36f, UITheme.Muted, Center, new Vector2(0f, 400f), new Vector2(800f, 56f));
            var stars = new Image[3];
            var objectives = new TMP_Text[3];
            string[] objectiveText = { "Target down", "Every guard down", "Unseen, unhurt" };
            for (int i = 0; i < 3; i++)
            {
                stars[i] = Icon($"Star_{i + 1}", winCard, UiKit.Star, UITheme.Gold, new Vector2((i - 1) * 225f, i == 1 ? 275f : 245f), i == 1 ? 200f : 160f);
                PopIn pop = stars[i].gameObject.AddComponent<PopIn>();
                Set(pop, "delay", 0.25f + i * 0.22f);
                Set(pop, "duration", 0.35f);
                Set(pop, "startScale", 0f);
                objectives[i] = Words($"Objective_{i + 1}", winCard, objectiveText[i], 40f, UITheme.Text, Center, new Vector2(0f, 80f - i * 64f), new Vector2(700f, 56f));
            }
            TMP_Text winTime = Words("TimeLabel", winCard, string.Empty, 34f, UITheme.Muted, Center, new Vector2(0f, -135f), new Vector2(800f, 50f));
            TMP_Text winCoins = Words("CoinsEarnedLabel", winCard, string.Empty, 46f, UITheme.Gold, Center, new Vector2(0f, -195f), new Vector2(800f, 60f));
            Button next = Chief("NextLevelButton", winCard, "NEXT", Center, new Vector2(0f, -330f), new Vector2(720f, 160f));
            Button winReplay = Plain("ReplayButton", winCard, "REPLAY", Center, new Vector2(-185f, -500f), new Vector2(350f, 122f));
            Button winMenu = Plain("MenuButton", winCard, "MENU", Center, new Vector2(185f, -500f), new Vector2(350f, 122f));

            // Lost. The dimmed backdrop is itself a retry button.
            GameObject failPanel = Overlay("FailPanel", canvas.transform, new Vector2(840f, 800f), "DETECTED", out Transform failCard, out TMP_Text failTitle);
            Button tapAnywhere = failPanel.AddComponent<Button>();
            tapAnywhere.transition = Selectable.Transition.None;
            TMP_Text failReason = Words("ReasonLabel", failCard, string.Empty, 38f, UITheme.Muted, Center, new Vector2(0f, 118f), new Vector2(700f, 56f));
            Button retry = Chief("RetryButton", failCard, "AGAIN", Center, new Vector2(0f, -30f), new Vector2(620f, 176f));
            Button failMenu = Plain("MenuButton", failCard, "MAIN MENU", Center, new Vector2(0f, -216f), new Vector2(620f, 128f));
            GoesBack(winMenu);
            GoesBack(failMenu);

            HUDController hud = canvas.AddComponent<HUDController>();
            Set(hud, "levelLabel", level);
            Set(hud, "levelTitleLabel", levelTitle);
            Set(hud, "hintToast", toast);
            Set(hud, "hpTrail", health[0]);
            Set(hud, "hpPoison", health[1]);
            Set(hud, "hpFill", health[2]);
            Set(hud, "hpLabel", healthLabel);
            Set(hud, "chimeButton", chime);
            Set(hud, "chimeLabel", chimeLabel);
            Set(hud, "superButton", super);
            Set(hud, "superLabel", superLabel);
            Set(hud, "superFill", superRing);
            Set(hud, "alarmBar", alarm.gameObject);
            Set(hud, "alarmFill", alarmFill);
            Set(hud, "hiddenBadge", hidden.gameObject);
            Set(hud, "pauseButton", pause);
            Set(hud, "lowHealth", wound);
            Set(hud, "buffsButton", pauseBuffs);
            Set(hud, "buffsPanel", buffsSheet.gameObject);
            Set(hud, "buffsBack", buffsDone);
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
            Set(hud, "settingsButton", pauseSettings);
            Set(hud, "settingsPanel", settingsSheet);
            Set(hud, "settingsBack", settingsDone);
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

        private static GameObject Overlay(string name, Transform canvas, Vector2 size, string title, out Transform card, out TMP_Text heading)
        {
            RectTransform root = Stretch(name, canvas);
            root.gameObject.AddComponent<Image>().color = UITheme.Scrim;
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            Image panel = Frame("Card", root, Center, Vector2.zero, size);
            Set(panel.gameObject.AddComponent<PopIn>(), "fade", group);
            card = panel.transform;
            heading = UiKit.Title(card, title, -128f);
            return root.gameObject;
        }

        private static readonly Vector2 BottomCorner = new Vector2(1f, 0f);

        private static void BuildJoystick(Transform safe)
        {
            RectTransform zone = Stretch("JoystickZone", safe);
            zone.anchorMax = new Vector2(1f, 0.34f);
            zone.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
            Image plate = Icon("JoystickBackground", zone, UiKit.Circle, new Color(0.05f, 0.045f, 0.055f, 0.24f), Vector2.zero, 240f);
            Icon("Rim", plate.transform, UiKit.Shape("ui_thin_ring", 256, (x, y) => x * x + y * y <= 0.98f && x * x + y * y >= 0.93f), new Color(0.95f, 0.92f, 0.86f, 0.28f), Vector2.zero, 240f);
            Image handle = Icon("JoystickHandle", plate.transform, UiKit.Circle, new Color(0.95f, 0.92f, 0.86f, 0.55f), Vector2.zero, 92f);
            plate.rectTransform.anchoredPosition = new Vector2(-270f, 0f);
            VirtualJoystick joystick = zone.gameObject.AddComponent<VirtualJoystick>();
            Set(joystick, "background", plate.rectTransform);
            Set(joystick, "handle", handle.rectTransform);
        }

        // ------------------------------------------------------------------------------------ the menu

        // Off for a play test of whether endless mode is wanted on its own (owner, 2026-12-26). The campaign, and the
        // supers shop that only the campaign uses, are still built but have no button. Set to true and rebuild to
        // bring them back.
        private static readonly bool ShowCampaign = false;

        /// <summary>Builds the menu canvas in the currently open scene.</summary>
        public static void BuildMainMenu(LevelRegistry registry, MenuStage stage)
        {
            UiKit.Prepare();
            GameObject canvas = UiKit.Canvas("MenuCanvas", 0);
            // The stage shows through; only the title and the buttons are darkened behind.
            foreach (bool high in new[] { true, false })
            {
                Image dark = Stretch(high ? "ShadeTop" : "ShadeBottom", canvas.transform).gameObject.AddComponent<Image>();
                dark.rectTransform.anchorMin = new Vector2(0f, high ? 0.66f : 0f);
                dark.rectTransform.anchorMax = new Vector2(1f, high ? 1f : 0.4f);
                dark.sprite = high ? FadeDown : FadeUp;
                dark.color = UITheme.Background;
                dark.raycastTarget = false;
            }
            RectTransform safe = Stretch("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform main = Page("MainPanel", safe);
            TMP_Text coins = Coins(main, TopLeft, new Vector2(36f, -36f));
            Button settings = Square("SettingsButton", main, UiKit.Gear, TopRight, new Vector2(-32f, -32f), 92f);
            Words("TitleTop", main, "SHADOW", 168f, UITheme.Text, Top, new Vector2(0f, -124f), new Vector2(1000f, 170f), spacing: 10f);
            Words("TitleBottom", main, "STRIKE", 66f, UITheme.Crimson, Top, new Vector2(0f, -290f), new Vector2(700f, 76f), spacing: 74f);
            Flourish(main, Top, new Vector2(0f, -384f), 460f, UITheme.Crimson);

            // Endless mode leads; the campaign, when shown, waits behind a smaller button.
            Button endless = Chief("EndlessButton", main, null, Bottom, new Vector2(0f, 300f), new Vector2(900f, 214f));
            TMP_Text endlessLabel = Words("Label", endless.transform, "PLAY", 92f, UITheme.Text, Center, new Vector2(0f, 14f), new Vector2(700f, 110f), spacing: 24f);
            TMP_Text endlessDetail = Words("Detail", endless.transform, string.Empty, 30f, UITheme.Gold, Center, new Vector2(0f, -62f), new Vector2(700f, 40f), spacing: 4f);

            // Beside it while a run is put by; the controller shares the width between the two.
            Button newRun = Plain("NewRunButton", main, null, Bottom, new Vector2(325f, 300f), new Vector2(250f, 214f));
            TMP_Text newRunLabel = Words("Label", newRun.transform, "NEW\nRUN", 38f, UITheme.Text, Center, Vector2.zero, new Vector2(230f, 130f), spacing: 4f);
            newRun.gameObject.SetActive(false);

            // Above PLAY, the mode a new run is played in. A gold line marks the chosen one.
            Button Mode(string name, string label, float x, out Image mark)
            {
                Button button = Plain(name, main, label, Bottom, new Vector2(x, 532f), new Vector2(300f, 100f), 36f);
                mark = Line("Mark", button.transform, Center, new Vector2(0f, -32f), new Vector2(170f, 6f), UITheme.Gold);
                Voice(button, UiSound.Tap);
                return button;
            }
            Button normalMode = Mode("NormalButton", "NORMAL", -156f, out Image normalMark);
            Button hardMode = Mode("HardButton", "HARD", 156f, out Image hardMark);
            TMP_Text modeHint = Words("ModeHint", main, string.Empty, 28f, UITheme.Text, Bottom, new Vector2(0f, 642f), new Vector2(900f, 40f), spacing: 4f);

            // The row under PLAY shares its width between the buttons that are shown.
            int across = ShowCampaign ? 6 : 4, placed = 0;
            float wide = ShowCampaign ? 170f : 220f;
            Button Small(string name, string label, Sprite icon, bool shown = true)
            {
                float x = shown ? (placed++ - (across - 1) * 0.5f) * (wide + 8f) : 0f;
                Button button = Plain(name, main, null, Bottom, new Vector2(x, 70f), new Vector2(wide, 190f));
                Icon("Icon", button.transform, icon, UITheme.Text, new Vector2(0f, 24f), 74f);
                Words("Label", button.transform, label, 25f, UITheme.Muted, Center, new Vector2(0f, -56f), new Vector2(184f, 38f), spacing: 2f);
                Voice(button, UiSound.Page);
                button.gameObject.SetActive(shown);
                return button;
            }
            Button skins = Small("SkinsButton", "SKINS", UiKit.Mask);
            Button supers = Small("SupersButton", "SUPERS", UiKit.Burst, ShowCampaign);
            Button records = Small("RecordsButton", "RECORDS", UiKit.Medal);
            Button levels = Small("LevelSelectButton", "CAMPAIGN", UiKit.Compass, ShowCampaign);
            Button buffs = Small("BuffsButton", "BUFFS", UiKit.Gem);
            Button tutorial = Small("TutorialButton", "TUTORIAL", UiKit.Compass);

            RectTransform select = SubPage("LevelSelectPanel", safe, "CAMPAIGN", 0.98f, out Button back);
            RectTransform tally = Area("Stars", select, TopRight, new Vector2(-36f, -46f), new Vector2(220f, 70f));
            Picture("Icon", tally, UiKit.Star, UITheme.Gold, new Vector2(1f, 0.5f), Vector2.zero, Vector2.one * 50f);
            TMP_Text starTotal = Words("StarsLabel", tally, "0/45", 40f, UITheme.Text, new Vector2(1f, 0.5f), new Vector2(-62f, 0f), new Vector2(150f, 56f), TextAlignmentOptions.Right);
            RectTransform grid = LevelGrid(select);
            LevelCard template = BuildLevelCard(select);

            RectTransform settingsPage = SubPage("SettingsPanel", safe, "SETTINGS", 0.95f, out Button settingsBack);
            Image sheet = Frame("Sheet", settingsPage, Center, new Vector2(0f, -30f), new Vector2(900f, 1340f));
            SettingsRows(sheet.transform, 520f);
            Button reset = Plain("ResetProgressButton", sheet.transform, null, Center, new Vector2(0f, -530f), new Vector2(560f, 118f));
            TMP_Text resetLabel = Words("Label", reset.transform, "RESET PROGRESS", 34f, UITheme.Muted, Center, Vector2.zero, new Vector2(500f, 60f), spacing: 4f);

            RectTransform recordsPage = Records(safe, out Button recordsBack);
            RectTransform buffsPage = Buffs(safe, out Button buffsBack);

            MainMenuController controller = canvas.AddComponent<MainMenuController>();
            Set(controller, "levelRegistry", registry);
            Set(controller, "mainPanel", main.gameObject);
            Set(controller, "levelSelectPanel", select.gameObject);
            Set(controller, "openLevelSelectButton", levels);
            Set(controller, "endlessButton", endless);
            Set(controller, "endlessDetailLabel", endlessDetail);
            Set(controller, "endlessLabel", endlessLabel);
            Set(controller, "newRunButton", newRun);
            Set(controller, "newRunLabel", newRunLabel);
            Set(controller, "normalButton", normalMode);
            Set(controller, "hardButton", hardMode);
            Set(controller, "normalMark", normalMark);
            Set(controller, "hardMark", hardMark);
            Set(controller, "modeHint", modeHint);
            Set(controller, "settingsButton", settings);
            Set(controller, "settingsPanel", settingsPage.gameObject);
            Set(controller, "settingsBack", settingsBack);
            Set(controller, "recordsButton", records);
            Set(controller, "recordsPanel", recordsPage.gameObject);
            Set(controller, "recordsBack", recordsBack);
            Set(controller, "buffsButton", buffs);
            Set(controller, "buffsPanel", buffsPage.gameObject);
            Set(controller, "buffsBack", buffsBack);
            Set(controller, "tutorialButton", tutorial);
            Set(controller, "resetProgressButton", reset);
            Set(controller, "resetProgressLabel", resetLabel);
            Set(controller, "backToMainButton", back);
            Set(controller, "coinsLabel", coins);
            Set(controller, "starsLabel", starTotal);
            Set(controller, "levelButtonContainer", grid);
            Set(controller, "levelCardTemplate", template);

            BuildSuperShop(canvas, safe, main, supers);
            BuildSkinShop(canvas, safe, main, skins, stage);
            select.gameObject.SetActive(false);
            settingsPage.gameObject.SetActive(false);
            recordsPage.gameObject.SetActive(false);
            buffsPage.gameObject.SetActive(false);
        }

        // The settings, the same in the menu and in a paused game.
        private static void SettingsRows(Transform sheet, float top)
        {
            Volume(sheet, "Music", true, new Vector2(0f, top), 700f);
            Volume(sheet, "Effects", false, new Vector2(0f, top - 130f), 700f);
            Setting(sheet, "Vibration", SettingKind.Vibration, new Vector2(0f, top - 260f), 700f);
            Setting(sheet, "Screen shake", SettingKind.Shake, new Vector2(0f, top - 380f), 700f);
            Setting(sheet, "Glow", SettingKind.Glow, new Vector2(0f, top - 500f), 700f);
            Setting(sheet, "60 FPS", SettingKind.Smooth, new Vector2(0f, top - 620f), 700f);
            Setting(sheet, "Floor shine", SettingKind.FloorShine, new Vector2(0f, top - 740f), 700f);
        }

        private static void Volume(Transform parent, string label, bool music, Vector2 position, float wide)
        {
            RectTransform row = Area("Volume_" + label, parent, Center, position, new Vector2(wide, 100f));
            Words("Label", row, label, 46f, UITheme.Text, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(250f, 70f), TextAlignmentOptions.Left);
            RectTransform track = Area("Slider", row, new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(390f, 90f));
            track.pivot = new Vector2(1f, 0.5f);
            track.gameObject.AddComponent<Image>().color = Color.clear; // the whole height takes the finger
            Picture("Back", track, null, new Color(0f, 0f, 0f, 0.6f), Center, Vector2.zero, new Vector2(390f, 14f)).raycastTarget = false;
            RectTransform fillArea = Area("FillArea", track, Center, Vector2.zero, new Vector2(390f, 14f));
            RectTransform fill = Stretch("Fill", fillArea);
            fill.gameObject.AddComponent<Image>().color = UITheme.Crimson;
            RectTransform handleArea = Area("HandleArea", track, Center, Vector2.zero, new Vector2(390f, 14f));
            Image handle = Picture("Handle", handleArea, UiKit.Circle, UITheme.Text, Center, Vector2.zero, new Vector2(52f, 38f));
            Slider slider = track.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            handle.raycastTarget = true;
            Set(track.gameObject.AddComponent<VolumeSlider>(), "music", music);
        }

        // The buff tree: tabs, the tree itself scrolling, and what the tapped card does.
        private static RectTransform Buffs(Transform safe, out Button back)
        {
            RectTransform page = SubPage("BuffsPanel", safe, "BUFFS", 0.98f, out back);
            CodexPage codex = page.gameObject.AddComponent<CodexPage>();
            string[] names = { "SHADOW", "BLADE", "STORM", "BODY", "VENOM", "SPIRIT", "RELICS" };
            var tabs = new Button[names.Length];
            var marks = new Image[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                bool first = i < 4;
                var at = new Vector2(((first ? i : i - 4) - (first ? 1.5f : 1f)) * 250f, first ? -200f : -296f);
                tabs[i] = Plain($"Tab_{i + 1}", page, null, Top, at, new Vector2(240f, 88f));
                Words("Label", tabs[i].transform, names[i], 30f, UITheme.Text, Center, Vector2.zero, new Vector2(220f, 44f), spacing: 3f);
                marks[i] = Line("Mark", tabs[i].transform, Center, new Vector2(0f, -30f), new Vector2(150f, 6f), UITheme.Gold);
                Voice(tabs[i], UiSound.Page);
            }
            TMP_Text count = Words("Count", page, string.Empty, 28f, UITheme.Muted, Top, new Vector2(0f, -396f), new Vector2(600f, 40f), spacing: 8f);

            RectTransform scroll = Stretch("Tree", page);
            scroll.offsetMin = new Vector2(20f, 420f);
            scroll.offsetMax = new Vector2(-20f, -440f);
            scroll.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            scroll.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Area("Content", scroll, Top, Vector2.zero, new Vector2(1000f, 100f));
            content.pivot = Top;
            ScrollRect view = scroll.gameObject.AddComponent<ScrollRect>();
            view.content = content;
            view.horizontal = false;
            view.scrollSensitivity = 40f;

            // The pieces the page copies.
            Button node = Plain("Node", page, null, Top, Vector2.zero, new Vector2(312f, 140f));
            Words("Name", node.transform, string.Empty, 29f, UITheme.Text, Center, new Vector2(0f, 18f), new Vector2(284f, 44f));
            Words("State", node.transform, string.Empty, 20f, UITheme.Muted, Center, new Vector2(0f, -28f), new Vector2(284f, 56f));
            Picture("Edge", node.transform, null, Color.white, Center, new Vector2(0f, -62f), new Vector2(250f, 6f)).raycastTarget = false;
            TMP_Text header = Words("Header", page, string.Empty, 30f, UITheme.Muted, Top, Vector2.zero, new Vector2(900f, 46f), spacing: 10f);
            Image link = Picture("Link", page, null, Color.white, Top, Vector2.zero, new Vector2(6f, 6f));
            link.raycastTarget = false;
            foreach (Component template in new Component[] { node, header, link }) template.gameObject.SetActive(false);

            Image detail = Frame("Detail", page, Bottom, new Vector2(0f, 30f), new Vector2(1020f, 370f));
            detail.rectTransform.pivot = new Vector2(0.5f, 0f);
            TMP_Text detailName = Words("Name", detail.transform, string.Empty, 50f, UITheme.Text, Center, new Vector2(0f, 122f), new Vector2(920f, 64f), spacing: 4f);
            TMP_Text detailKind = Words("Kind", detail.transform, string.Empty, 26f, UITheme.Muted, Center, new Vector2(0f, 74f), new Vector2(920f, 36f), spacing: 8f);
            TMP_Text detailText = Words("Text", detail.transform, string.Empty, 34f, UITheme.Text, Center, new Vector2(0f, -52f), new Vector2(920f, 200f));
            detailText.textWrappingMode = TextWrappingModes.Normal;

            Set(codex, "content", content);
            Set(codex, "node", node);
            Set(codex, "header", header);
            Set(codex, "link", link);
            Set(codex, "tabs", tabs);
            Set(codex, "tabMarks", marks);
            Set(codex, "count", count);
            Set(codex, "detailName", detailName);
            Set(codex, "detailKind", detailKind);
            Set(codex, "detailText", detailText);
            return page;
        }

        // A page over the menu: dark behind, a heading, and the way back.
        private static RectTransform SubPage(string name, Transform safe, string title, float dark, out Button back)
        {
            RectTransform page = Page(name, safe);
            if (dark > 0f) Backdrop(page, dark);
            UiKit.Title(page, title);
            back = Square("BackButton", page, UiKit.Back, TopLeft, new Vector2(32f, -32f), 92f);
            Voice(back, UiSound.Page);
            GoesBack(back);
            return page;
        }

        private static RectTransform LevelGrid(Transform select)
        {
            RectTransform scroll = Stretch("LevelScrollView", select);
            scroll.offsetMin = new Vector2(40f, 24f);
            scroll.offsetMax = new Vector2(-40f, -210f);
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
            layout.cellSize = new Vector2(460f, 250f);
            layout.spacing = new Vector2(24f, 24f);
            layout.padding = new RectOffset(0, 0, 12, 24);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 2;
            layout.childAlignment = TextAnchor.UpperCenter;
            grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = grid;
            return grid;
        }

        private static LevelCard BuildLevelCard(Transform parent)
        {
            Button button = Plain("LevelCardTemplate", parent, null, Center, Vector2.zero, new Vector2(460f, 250f));
            TMP_Text number = Words("Number", button.transform, "01", 80f, UITheme.Text, Center, new Vector2(0f, 56f), new Vector2(420f, 90f));
            TMP_Text title = Words("Title", button.transform, "Title", 32f, UITheme.Muted, Center, new Vector2(0f, -12f), new Vector2(400f, 44f));
            RectTransform row = Stretch("Stars", button.transform);
            var stars = new Image[3];
            for (int i = 0; i < 3; i++) stars[i] = Icon($"Star_{i + 1}", row, UiKit.Star, UITheme.Gold, new Vector2((i - 1) * 70f, -72f), 56f);
            Image lockIcon = Icon("Lock", button.transform, UiKit.Lock, UITheme.Muted, new Vector2(0f, -72f), 58f);
            LevelCard card = button.gameObject.AddComponent<LevelCard>();
            Set(card, "background", button.GetComponent<Image>());
            Set(card, "button", button);
            Set(card, "numberLabel", number);
            Set(card, "titleLabel", title);
            Set(card, "starRow", row.gameObject);
            Set(card, "stars", stars);
            Set(card, "lockIcon", lockIcon.gameObject);
            button.gameObject.SetActive(false);
            return card;
        }

        private static void BuildSuperShop(GameObject canvas, Transform safe, RectTransform main, Button open)
        {
            RectTransform shop = SubPage("SuperShopPanel", safe, "SUPERS", 0.95f, out Button back);
            TMP_Text coins = Coins(shop, TopRight, new Vector2(-36f, -46f));
            int count = SuperShop.Names.Length;
            Sprite[] icons = { UiKit.Dagger, UiKit.Compass, UiKit.Burst };
            var buttons = new Button[count];
            var states = new TMP_Text[count];
            var marks = new Image[count];
            for (int i = 0; i < count; i++)
            {
                buttons[i] = Plain($"SuperCard_{i + 1}", shop, null, Center, new Vector2(0f, 400f - i * 320f), new Vector2(960f, 280f));
                Transform card = buttons[i].transform;
                marks[i] = Stretch("Mark", card).gameObject.AddComponent<Image>();
                marks[i].sprite = Chosen;
                marks[i].type = Image.Type.Sliced;
                marks[i].raycastTarget = false;
                Medallion("Medallion", card, new Vector2(-340f, 0f), 200f, out Image icon).color = UITheme.Crimson;
                icon.sprite = icons[i];
                Words("Name", card, SuperShop.Names[i].ToUpperInvariant(), 54f, UITheme.Text, Center, new Vector2(110f, 62f), new Vector2(640f, 70f), TextAlignmentOptions.Left, 3f);
                Words("Description", card, SuperShop.Descriptions[i], 36f, UITheme.Muted, Center, new Vector2(110f, 2f), new Vector2(640f, 50f), TextAlignmentOptions.Left);
                states[i] = Words("State", card, string.Empty, 40f, UITheme.Text, Center, new Vector2(110f, -66f), new Vector2(640f, 54f), TextAlignmentOptions.Left, 3f);
                Voice(buttons[i], UiSound.None); // the shop itself answers, by whether it could be paid
            }
            SuperShopController controller = canvas.AddComponent<SuperShopController>();
            Set(controller, "mainPanel", main.gameObject);
            Set(controller, "shopPanel", shop.gameObject);
            Set(controller, "openButton", open);
            Set(controller, "backButton", back);
            Set(controller, "coinsLabel", coins);
            Set(controller, "cardButtons", buttons);
            Set(controller, "cardStates", states);
            Set(controller, "cardMarks", marks);
            shop.gameObject.SetActive(false);
        }

        private static void BuildSkinShop(GameObject canvas, Transform safe, RectTransform main, Button open, MenuStage stage)
        {
            RectTransform shop = SubPage("SkinShopPanel", safe, "SKINS", 0f, out Button back);
            TMP_Text coins = Coins(shop, TopRight, new Vector2(-36f, -46f));
            int skins = SkinShop.Names.Length, count = skins + 1; // the last card is the light blades
            var buttons = new Button[count];
            var states = new TMP_Text[count];
            var marks = new Image[count];
            for (int i = 0; i < count; i++)
            {
                buttons[i] = Plain(i < skins ? $"SkinCard_{i + 1}" : "BladeCard", shop, null, Bottom, new Vector2((i - (count - 1) * 0.5f) * 262f, 258f), new Vector2(252f, 320f));
                Transform card = buttons[i].transform;
                marks[i] = Stretch("Mark", card).gameObject.AddComponent<Image>();
                marks[i].sprite = Chosen;
                marks[i].type = Image.Type.Sliced;
                marks[i].raycastTarget = false;
                if (i < skins) Icon("Face", card, PortraitBuilder.Of(CharacterRole.Player + i), Color.white, new Vector2(0f, 46f), 190f);
                else Icon("Blade", card, WeaponIcons()[0], new Color(0.25f, 0.95f, 0.86f, 1f), new Vector2(0f, 46f), 150f);
                Words("Name", card, i < skins ? SkinShop.Names[i] : SkinShop.LightBladesName, 24f, UITheme.Text, Center, new Vector2(0f, -76f), new Vector2(236f, 40f), spacing: 1f);
                states[i] = Words("State", card, string.Empty, 30f, UITheme.Muted, Center, new Vector2(0f, -116f), new Vector2(230f, 40f));
            }
            Button wear = Chief("WearButton", shop, null, Bottom, new Vector2(0f, 72f), new Vector2(932f, 164f));
            TMP_Text wearLabel = Words("Label", wear.transform, "WEAR", 56f, UITheme.Text, Center, Vector2.zero, new Vector2(760f, 90f), spacing: 10f);
            Voice(wear, UiSound.None);

            SkinShopController controller = canvas.AddComponent<SkinShopController>();
            Set(controller, "stage", stage);
            Set(controller, "mainPanel", main.gameObject);
            Set(controller, "shopPanel", shop.gameObject);
            Set(controller, "openButton", open);
            Set(controller, "backButton", back);
            Set(controller, "coinsLabel", coins);
            Set(controller, "cardButtons", buttons);
            Set(controller, "cardStates", states);
            Set(controller, "cardMarks", marks);
            Set(controller, "wearButton", wear);
            Set(controller, "wearLabel", wearLabel);
            shop.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------------------------ records

        /// <summary>The trophy wall. The menu has one and so does endless mode's own HUD.</summary>
        internal static RectTransform Records(Transform safe, out Button back)
        {
            RectTransform page = SubPage("RecordsPage", safe, "RECORDS", 0.985f, out back);
            RecordsPage records = page.gameObject.AddComponent<RecordsPage>();

            Words("Caption", page, "FURTHEST RUN", 30f, UITheme.Muted, Top, new Vector2(0f, -224f), new Vector2(600f, 40f), spacing: 12f);
            TMP_Text distance = Words("Distance", page, "0", 170f, UITheme.Gold, Top, new Vector2(0f, -258f), new Vector2(960f, 170f));
            var figures = Figures(page, Top, new Vector2(0f, -450f), out _);

            RectTransform blades = Area("Weapons", page, Top, new Vector2(0f, -650f), new Vector2(960f, 210f));
            var best = new TMP_Text[Weapon.All.Length];
            var icons = new Image[Weapon.All.Length];
            Sprite[] pictures = WeaponIcons();
            for (int i = 0; i < best.Length; i++)
            {
                Image plate = Plate($"Weapon_{i + 1}", blades, Center, new Vector2((i - 1) * 320f, 0f), new Vector2(304f, 200f));
                icons[i] = Icon("Icon", plate.transform, pictures[i], UITheme.Gold, new Vector2(0f, 32f), 96f);
                Words("Name", plate.transform, Weapon.All[i].Name, 24f, UITheme.Muted, Center, new Vector2(0f, -36f), new Vector2(270f, 32f), spacing: 3f);
                best[i] = Words("Best", plate.transform, "-", 36f, UITheme.Text, Center, new Vector2(0f, -68f), new Vector2(270f, 42f));
            }

            Flourish(page, Top, new Vector2(0f, -890f), 420f, UITheme.Crimson);
            int count = EndlessProgress.Bosses.Length;
            var faces = new Image[count];
            var names = new TMP_Text[count];
            var times = new TMP_Text[count];
            for (int i = 0; i < count; i++)
            {
                // Two, one, two: the last of the five, whichever it is, sits in the middle.
                bool middle = i == 0;
                Vector2 at = middle ? new Vector2(0f, -940f) : new Vector2((i % 2 == 1 ? -1f : 1f) * (i < 3 ? 325f : 165f), i < 3 ? -940f : -1340f);
                Image plate = Plate($"Boss_{i + 1}", page, Top, at, new Vector2(308f, 380f));
                faces[i] = Icon("Face", plate.transform, PortraitBuilder.Of(PortraitBuilder.Bosses[i]), Color.white, new Vector2(0f, 48f), 256f);
                names[i] = Words("Name", plate.transform, EndlessProgress.Bosses[i], 28f, UITheme.Text, Center, new Vector2(0f, -106f), new Vector2(276f, 38f), spacing: 2f);
                times[i] = Words("Time", plate.transform, string.Empty, 32f, UITheme.Gold, Center, new Vector2(0f, -146f), new Vector2(276f, 40f));
            }

            Set(records, "distance", distance);
            Set(records, "zone", figures[0]);
            Set(records, "kills", figures[1]);
            Set(records, "bosses", figures[2]);
            Set(records, "weapons", best);
            Set(records, "weaponIcons", icons);
            Set(records, "faces", faces);
            Set(records, "names", names);
            Set(records, "times", times);
            Nightmares(page, records);
            return page;
        }

        /// <summary>The newcomer of each rank of Nightmare, in the order of Nightmares.Names.</summary>
        internal static Sprite[] NightmareFaces() => new[]
        {
            PortraitBuilder.Of(CharacterRole.Reaver), PortraitBuilder.Of(CharacterRole.Gatling),
            PortraitBuilder.Of(CharacterRole.Demolisher), PortraitBuilder.Of(CharacterRole.Shogun)
        };

        // A page behind the records: each rank of Nightmare, what it brings and how far the player has got with it.
        private static void Nightmares(RectTransform page, RecordsPage records)
        {
            Button open = Plain("NightmaresButton", page, "NIGHTMARES", Bottom, new Vector2(0f, 34f), new Vector2(560f, 116f), 38f);
            Voice(open, UiSound.Page);

            RectTransform sheet = Stretch("Nightmares", page);
            Backdrop(sheet, 1f);
            UiKit.Title(sheet, "NIGHTMARES");
            Button back = Square("BackButton", sheet, UiKit.Back, TopLeft, new Vector2(32f, -32f), 92f);
            Voice(back, UiSound.Page);
            GoesBack(back, 20);

            Sprite[] pictures = NightmareFaces();
            int count = Endless.Nightmares.Told;
            var faces = new Image[count];
            var names = new TMP_Text[count];
            var abouts = new TMP_Text[count];
            var states = new TMP_Text[count];
            for (int i = 0; i < count; i++)
            {
                int rank = i + 1;
                Image plate = Plate($"Rank_{rank}", sheet, Top, new Vector2(0f, -240f - i * 390f), new Vector2(1000f, 370f));
                faces[i] = Icon("Face", plate.transform, pictures[i], Color.white, new Vector2(-340f, 20f), 270f);
                string numeral = Endless.Nightmares.Roman(rank) + (rank == count ? "+" : string.Empty);
                Words("Rank", plate.transform, numeral, 56f, new Color(1f, 0.3f, 0.28f, 1f), Center, new Vector2(-340f, -140f), new Vector2(260f, 64f));
                names[i] = Words("Name", plate.transform, Endless.Nightmares.Names[i], 42f, UITheme.Text, Center, new Vector2(140f, 128f), new Vector2(640f, 56f), TextAlignmentOptions.Left, 3f);
                abouts[i] = Words("About", plate.transform, Endless.Nightmares.About(rank), 32f, UITheme.Muted, Center, new Vector2(140f, 4f), new Vector2(640f, 170f), TextAlignmentOptions.Left);
                abouts[i].lineSpacing = 12f;
                states[i] = Words("State", plate.transform, string.Empty, 34f, UITheme.Gold, Center, new Vector2(140f, -130f), new Vector2(640f, 46f), TextAlignmentOptions.Left, 2f);
            }

            Set(records, "nightmaresButton", open);
            Set(records, "nightmaresPage", sheet.gameObject);
            Set(records, "nightmaresBack", back);
            Set(records, "nightmareFaces", faces);
            Set(records, "nightmareStates", states);
            sheet.gameObject.SetActive(false);
        }

        /// <summary>Zone, kills and bosses, side by side: a number over its name.</summary>
        internal static TMP_Text[] Figures(Transform parent, Vector2 anchor, Vector2 position, out RectTransform[] cells)
        {
            string[] names = { "ZONE", "KILLS", "BOSSES" };
            RectTransform row = Area("Figures", parent, anchor, position, new Vector2(960f, 170f));
            var numbers = new TMP_Text[names.Length];
            cells = new RectTransform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                cells[i] = Area(names[i], row, Center, new Vector2((i - 1) * 300f, 0f), new Vector2(280f, 160f));
                numbers[i] = Words("Number", cells[i], "0", 88f, UITheme.Text, Center, new Vector2(0f, 18f), new Vector2(270f, 96f));
                Words("Name", cells[i], names[i], 26f, UITheme.Muted, Center, new Vector2(0f, -52f), new Vector2(270f, 36f), spacing: 10f);
                if (i > 0) Picture("Divider", row, Band, new Color(1f, 1f, 1f, 0.3f), Center, new Vector2((i - 1.5f) * 300f, 0f), new Vector2(3f, 130f));
            }
            return numbers;
        }

        // ------------------------------------------------------------------------------------ pictures of cards and weapons

        internal static Sprite[] WeaponIcons() => new[]
        {
            Shape("ui_weapon_katana", 128, (x, y) => Sword(x, y, 0.9f, 0.075f, bend: 0.07f, guard: 0.22f)),
            // Two short hooked blades crossed, with rings at their ends.
            Shape("ui_weapon_fangs", 128, (x, y) => Sword(x * 1.25f, y * 1.25f, 0.66f, 0.15f, bend: -0.22f, guard: 0.24f, ring: true)
                || Sword(-x * 1.25f, y * 1.25f, 0.66f, 0.15f, bend: -0.22f, guard: 0.24f, ring: true)),
            Shape("ui_weapon_nodachi", 128, (x, y) => Sword(x, y, 0.97f, 0.16f, bend: 0.03f, guard: 0.46f))
        };

        /// <summary>Pictures for the card schools and then the weapons, in the order endless mode's HUD expects.</summary>
        internal static Sprite[] DraftIcons()
        {
            Sprite[] weapons = WeaponIcons();
            return new[]
            {
                Shape("ui_school_shadow", 128, (x, y) => x * x + y * y <= 0.72f && (x - 0.38f) * (x - 0.38f) + (y - 0.2f) * (y - 0.2f) > 0.5f),
                UiKit.Dagger, UiKit.Bolt, UiKit.Heart, UiKit.Burst, UiKit.Gem,
                // A drop of venom.
                Shape("ui_school_venom", 128, (x, y) => x * x + (y + 0.28f) * (y + 0.28f) <= 0.34f || y >= -0.05f && y <= 0.92f && Mathf.Abs(x) <= (0.92f - y) * 0.55f),
                // A spirit: a rounded head over a ragged hem, with two eyes.
                Shape("ui_school_spirit", 128, (x, y) => (x * x + (y - 0.2f) * (y - 0.2f) <= 0.4f || Mathf.Abs(x) <= 0.63f && y <= 0.2f && y >= -0.72f + 0.14f * Mathf.Sin(x * 14f))
                    && (x - 0.23f) * (x - 0.23f) + (y - 0.26f) * (y - 0.26f) > 0.014f && (x + 0.23f) * (x + 0.23f) + (y - 0.26f) * (y - 0.26f) > 0.014f),
                UiKit.Dash, weapons[0], weapons[1], weapons[2]
            };
        }

        // A sword from the bottom left to the top right: a blade that bends by so much and narrows to its point,
        // a guard, and a grip that may end in a ring.
        private static bool Sword(float x, float y, float reach, float width, float bend, float guard, bool ring = false)
        {
            float along = (x + y) * 0.7071f, across = (y - x) * 0.7071f;
            float tip = reach * 1.3f, up = along + 0.42f;
            if (up > 0f && along < tip) return Mathf.Abs(across - bend * up * up) <= width * Mathf.Clamp01((tip - along) / 0.3f);
            if (along > -0.56f && up <= 0f) return Mathf.Abs(across) <= guard;
            if (ring && along <= -0.74f)
            {
                float out_ = new Vector2(along + 0.9f, across).magnitude;
                return out_ <= 0.19f && out_ >= 0.085f;
            }
            return along > -1.05f && along <= -0.56f && Mathf.Abs(across) <= 0.085f;
        }
    }
}
