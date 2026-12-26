using ShadowStrike.Core;
using ShadowStrike.Endless;
using ShadowStrike.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ShadowStrike.Editor.UiKit;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Endless mode's own HUD, over the shared one. In a run it is thin lines and bare numbers along the top edge,
    /// and words appear only when they matter; the cards, the summary and the records are full pages.
    /// </summary>
    internal static class EndlessHudBuilder
    {
        public static EndlessHUDController Build()
        {
            UiKit.Prepare();
            GameObject canvas = UiKit.Canvas("EndlessHUD", 20);
            EndlessHUDController hud = canvas.AddComponent<EndlessHUDController>();

            Image Glow(string name, float up)
            {
                Image glow = Stretch(name, canvas.transform).gameObject.AddComponent<Image>();
                glow.rectTransform.anchorMax = new Vector2(1f, up);
                glow.sprite = FadeUp;
                glow.color = new Color(0.85f, 0.06f, 0.08f, 0f);
                glow.raycastTarget = false;
                return glow;
            }
            Set(hud, "stormVignetteImage", Glow("StormVignette", 0.4f));

            RectTransform safe = Stretch("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            RectTransform run = Stretch("Run", safe); // steps aside while cards are out
            Set(hud, "runGroup", run.gameObject.AddComponent<CanvasGroup>());

            TopEdge(run, hud);
            Announcements(run, hud);
            DashAndStatus(run, hud);
            Cards(safe, hud);
            Summary(safe, hud);
            RectTransform records = ShadowStrikeUIBuilder.Records(safe, out Button back);
            Set(hud, "recordsRoot", records.gameObject);
            Set(hud, "recordsBack", back);
            records.gameObject.SetActive(false);
            Nightmare(safe, hud);
            Set(hud, "hurtFlash", Glow("HurtFlash", 1f));
            return hud;
        }

        // Left, under the health of the shared HUD: level and experience. Right, beside the pause button: how far.
        // Between them and the game, one hair-thin line: the ground still safe behind the player.
        private static void TopEdge(Transform run, EndlessHUDController hud)
        {
            Image gem = Picture("Level", run, DiamondFull, UITheme.Gold, TopLeft, new Vector2(30f, -86f), Vector2.one * 26f);
            Set(hud, "levelText", Words("LevelText", run, "1", 30f, UITheme.Gold, TopLeft, new Vector2(64f, -80f), new Vector2(60f, 38f), TextAlignmentOptions.Left));
            gem.raycastTarget = false;
            Set(hud, "xpFillImage", Line("Experience", run, TopLeft, new Vector2(116f, -96f), new Vector2(326f, 6f), new Color(0.72f, 0.6f, 1f, 1f)));

            Set(hud, "distanceText", Words("DistanceText", run, "0", 58f, UITheme.Text, TopRight, new Vector2(-136f, -22f), new Vector2(330f, 62f), TextAlignmentOptions.Right));
            Set(hud, "tierText", Words("TierText", run, "ZONE 1", 26f, UITheme.Muted, TopRight, new Vector2(-136f, -82f), new Vector2(330f, 34f), TextAlignmentOptions.Right, 8f));
            // Lit beside the label only in Nightmare; the HUD slides it up against the words.
            Image mark = Picture("NightmareMark", run, DiamondFull, new Color(1f, 0.22f, 0.22f, 1f), TopRight, new Vector2(-380f, -88f), Vector2.one * 24f);
            Set(hud, "nightmareMark", mark.rectTransform);

            Image storm = Line("Storm", run, Top, new Vector2(0f, -134f), new Vector2(1020f, 4f), UITheme.Muted);
            Set(hud, "stormFill", storm);
            storm.fillAmount = 1f;
            TMP_Text danger = Words("StormDistance", run, string.Empty, 30f, new Color(1f, 0.5f, 0.42f, 1f), TopLeft, new Vector2(30f, -148f), new Vector2(380f, 40f), TextAlignmentOptions.Left, 4f);
            Set(hud, "stormDistanceText", danger);

            RectTransform streak = Area("Streak", run, TopRight, new Vector2(-32f, -146f), new Vector2(170f, 70f));
            Set(hud, "streakBadge", streak.gameObject);
            Set(hud, "streakText", Words("StreakText", streak, "x2", 56f, UITheme.Gold, TopRight, Vector2.zero, new Vector2(170f, 66f), TextAlignmentOptions.Right));

            RectTransform objective = Area("Objective", run, Top, new Vector2(0f, -150f), new Vector2(460f, 46f));
            Set(hud, "objectiveRoot", objective.gameObject);
            Set(hud, "objectiveText", Words("ObjectiveText", objective, string.Empty, 32f, UITheme.Text, Center, Vector2.zero, new Vector2(460f, 46f), spacing: 8f));

            RectTransform boss = Area("BossBar", run, Top, new Vector2(0f, -206f), new Vector2(760f, 100f));
            Set(hud, "bossBarRoot", boss.gameObject);
            Set(hud, "bossText", Words("BossText", boss, string.Empty, 34f, UITheme.Text, Top, Vector2.zero, new Vector2(700f, 44f), spacing: 12f));
            Set(hud, "bossFill", Bar("BossHealth", boss, Top, new Vector2(0f, -46f), new Vector2(760f, 40f), UITheme.Crimson)[0]);
        }

        private static void Announcements(Transform run, EndlessHUDController hud)
        {
            Image arrow = Icon("ExitArrow", run, UiKit.Back, new Color(0.4f, 0.95f, 0.88f, 0.95f), Vector2.zero, 92f);
            Set(hud, "exitArrow", arrow.rectTransform);

            Image banner = Picture("StatusBanner", run, Band, new Color(0f, 0f, 0f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1060f, 96f));
            banner.gameObject.AddComponent<PopIn>();
            Set(hud, "bannerRoot", banner.gameObject);
            Set(hud, "bannerText", Words("BannerText", banner.transform, string.Empty, 44f, UITheme.Gold, Center, Vector2.zero, new Vector2(960f, 64f), spacing: 6f));

            Image intro = Notice("BossIntro", run, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(960f, 230f));
            intro.gameObject.AddComponent<PopIn>();
            Set(hud, "introRoot", intro.gameObject);
            Set(hud, "introName", Words("BossName", intro.transform, string.Empty, 76f, UITheme.Text, Center, new Vector2(0f, 30f), new Vector2(820f, 90f), spacing: 10f));
            Set(hud, "introHint", Words("BossHint", intro.transform, string.Empty, 34f, UITheme.Gold, Center, new Vector2(0f, -46f), new Vector2(820f, 48f)));
        }

        // The dash sits in the right thumb's corner, the largest and lowest of the buttons. What the cards have
        // ready is listed above the stick.
        private static void DashAndStatus(Transform run, EndlessHUDController hud)
        {
            Dash(run);
            Set(hud, "statusText", Words("Statuses", run, string.Empty, 28f, UITheme.Text, new Vector2(0f, 0.345f), new Vector2(30f, 0f), new Vector2(560f, 240f), TextAlignmentOptions.BottomLeft, 3f));
        }

        /// <summary>The dash button, which the tutorial has too.</summary>
        internal static RectTransform Dash(Transform parent)
        {
            Button dash = Round("DashButton", parent, UiKit.Dash, new Color(0.2f, 0.88f, 0.8f, 1f), new Vector2(1f, 0f), new Vector2(-170f, 240f), 244f, false, out Image ring);
            ((RectTransform)dash.transform).pivot = Center;
            GameObject plate = dash.gameObject;
            // It acts as the finger lands, so it is no ordinary button and has its own way of answering.
            Object.DestroyImmediate(plate.GetComponent<PressFeedback>());
            Object.DestroyImmediate(dash);
            Set(plate.AddComponent<DashButton>(), "ring", ring);
            return (RectTransform)plate.transform;
        }

        private static void Cards(Transform safe, EndlessHUDController hud)
        {
            const int Slots = 4, Pips = 5; // the fourth is for the Golden Mask
            RectTransform page = Stretch("Draft", safe);
            Backdrop(page, 0.97f);
            TMP_Text title = UiKit.Title(page, string.Empty, -190f);
            TMP_Text note = Words("Note", page, string.Empty, 32f, UITheme.Muted, Top, new Vector2(0f, -290f), new Vector2(960f, 44f), spacing: 3f);

            var buttons = new Button[Slots];
            var edges = new Image[Slots];
            var discs = new Image[Slots];
            var icons = new Image[Slots];
            var tags = new TMP_Text[Slots];
            var names = new TMP_Text[Slots];
            var texts = new TMP_Text[Slots];
            var pips = new Image[Slots * Pips];
            for (int i = 0; i < Slots; i++)
            {
                buttons[i] = Plain($"Card_{i}", page, null, Center, Vector2.zero, Vector2.zero);
                var card = (RectTransform)buttons[i].transform;
                card.anchorMin = new Vector2(0.05f, 0.5f);
                card.anchorMax = new Vector2(0.95f, 0.6f); // moved by the HUD to suit how many there are
                Set(card.gameObject.AddComponent<PopIn>(), "delay", 0.08f * i);
                Voice(buttons[i], UiSound.None); // the HUD answers, once the choice is taken

                edges[i] = Stretch("Edge", card).gameObject.AddComponent<Image>();
                edges[i].sprite = Rim;
                edges[i].type = Image.Type.Sliced;
                edges[i].raycastTarget = false;
                discs[i] = Medallion("Medallion", card, Vector2.zero, 210f, out icons[i]);
                var plate = (RectTransform)discs[i].transform.parent;
                plate.anchorMin = plate.anchorMax = new Vector2(0f, 0.5f);
                plate.anchoredPosition = new Vector2(150f, 0f);

                TMP_Text Row(string name, float size, Color colour, float up, float tall)
                {
                    TMP_Text words = Words(name, card, string.Empty, size, colour, Center, Vector2.zero, Vector2.zero, TextAlignmentOptions.Left);
                    words.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                    words.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                    words.rectTransform.offsetMin = new Vector2(284f, up - tall * 0.5f);
                    words.rectTransform.offsetMax = new Vector2(-36f, up + tall * 0.5f);
                    return words;
                }
                names[i] = Row("Name", 58f, UITheme.Text, 44f, 70f);
                texts[i] = Row("Text", 38f, UITheme.Muted, -36f, 90f); // two lines when it needs them
                texts[i].textWrappingMode = TextWrappingModes.Normal;
                tags[i] = Row("Tag", 26f, UITheme.Text, 102f, 34f);
                tags[i].alignment = TextAlignmentOptions.Right;
                tags[i].characterSpacing = 10f;
                for (int pip = 0; pip < Pips; pip++)
                {
                    Image dot = Icon("Pip", card, DiamondFull, Color.white, Vector2.zero, 26f);
                    dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    dot.rectTransform.anchoredPosition = new Vector2(298f + pip * 34f, -92f);
                    pips[i * Pips + pip] = dot;
                }
            }

            Button reroll = Plain("Reroll", page, null, Bottom, new Vector2(-240f, 70f), new Vector2(450f, 124f));
            Button skip = Plain("Skip", page, null, Bottom, new Vector2(240f, 70f), new Vector2(450f, 124f));
            Button records = Plain("Records", page, "RECORDS", Bottom, new Vector2(0f, 70f), new Vector2(450f, 124f), 38f);
            Voice(records, UiSound.Page);
            TMP_Text rerollText = Words("Label", reroll.transform, string.Empty, 38f, UITheme.Text, Center, Vector2.zero, new Vector2(400f, 60f), spacing: 4f);
            TMP_Text skipText = Words("Label", skip.transform, string.Empty, 38f, UITheme.Text, Center, Vector2.zero, new Vector2(400f, 60f), spacing: 4f);

            Set(hud, "draftRoot", page.gameObject);
            Set(hud, "draftTitle", title);
            Set(hud, "draftNote", note);
            Set(hud, "cardButtons", buttons);
            Set(hud, "cardEdges", edges);
            Set(hud, "cardDiscs", discs);
            Set(hud, "cardIcons", icons);
            Set(hud, "cardTags", tags);
            Set(hud, "cardNames", names);
            Set(hud, "cardTexts", texts);
            Set(hud, "cardPips", pips);
            Set(hud, "icons", ShadowStrikeUIBuilder.DraftIcons());
            Set(hud, "rerollButton", reroll);
            Set(hud, "rerollText", rerollText);
            Set(hud, "skipButton", skip);
            Set(hud, "skipText", skipText);
            Set(hud, "recordsButton", records);
        }

        // The whole screen goes dark and red as a rank of Nightmare begins: its number, its name, who joins.
        private static void Nightmare(Transform safe, EndlessHUDController hud)
        {
            var red = new Color(1f, 0.24f, 0.22f, 1f);
            RectTransform page = Page("Nightmare", safe);
            Backdrop(page, 0.97f);
            Image low = Stretch("Embers", page, -400f).gameObject.AddComponent<Image>();
            low.sprite = FadeUp;
            low.color = new Color(0.55f, 0.02f, 0.05f, 0.75f);
            Image high = Stretch("Dusk", page, -400f).gameObject.AddComponent<Image>();
            high.sprite = FadeDown;
            high.color = new Color(0.3f, 0f, 0.04f, 0.65f);
            low.raycastTarget = high.raycastTarget = false;

            Words("Heading", page, "NIGHTMARE", 92f, UITheme.Text, Center, new Vector2(0f, 640f), new Vector2(1000f, 110f), spacing: 30f);
            Flourish(page, Center, new Vector2(0f, 560f), 620f, red);
            TMP_Text rank = Words("Rank", page, "I", 300f, red, Center, new Vector2(0f, 360f), new Vector2(900f, 320f), spacing: 12f);
            Image face = Icon("Face", page, null, Color.white, new Vector2(0f, -10f), 440f);
            face.preserveAspect = true;
            TMP_Text name = Words("Name", page, string.Empty, 66f, UITheme.Gold, Center, new Vector2(0f, -300f), new Vector2(980f, 80f), spacing: 8f);
            TMP_Text about = Words("About", page, string.Empty, 40f, UITheme.Text, Center, new Vector2(0f, -450f), new Vector2(940f, 190f));
            about.lineSpacing = 16f;
            Button go = Chief("FaceItButton", page, "FACE IT", Center, new Vector2(0f, -690f), new Vector2(620f, 160f));
            GoesBack(go, 30);

            // Each part lands after the one before.
            float wait = 0.12f;
            foreach (Component part in new Component[] { rank, face, name, about, go })
            {
                PopIn pop = part.gameObject.AddComponent<PopIn>();
                Set(pop, "delay", wait);
                Set(pop, "duration", 0.3f);
                Set(pop, "startScale", part == (Component)rank ? 2.2f : 0.85f);
                wait += 0.14f;
            }

            Set(hud, "nightmareRoot", page.gameObject);
            Set(hud, "nightmareRank", rank);
            Set(hud, "nightmareName", name);
            Set(hud, "nightmareAbout", about);
            Set(hud, "nightmareFace", face);
            Set(hud, "nightmareFaces", ShadowStrikeUIBuilder.NightmareFaces());
            Set(hud, "nightmareButton", go);
            page.gameObject.SetActive(false);
        }

        private static void Summary(Transform safe, EndlessHUDController hud)
        {
            RectTransform page = Page("RunSummary", safe);
            Backdrop(page, 0.985f);
            Image sheet = Frame("Sheet", page, Center, new Vector2(0f, 90f), new Vector2(960f, 1270f));
            RunSummaryPage summary = page.gameObject.AddComponent<RunSummaryPage>();
            Transform card = sheet.transform;
            Set(summary, "title", UiKit.Title(card, "FALLEN", -130f));
            Set(summary, "felled", Words("Felled", card, string.Empty, 32f, UITheme.Muted, Top, new Vector2(0f, -216f), new Vector2(760f, 44f), spacing: 3f));
            Set(summary, "distance", Words("Distance", card, "0", 210f, UITheme.Text, Top, new Vector2(0f, -272f), new Vector2(860f, 210f)));
            Set(summary, "bestBar", Bar("Best", card, Top, new Vector2(0f, -506f), new Vector2(700f, 40f), UITheme.Gold)[0]);
            Set(summary, "best", Words("BestLabel", card, string.Empty, 32f, UITheme.Muted, Top, new Vector2(0f, -556f), new Vector2(760f, 44f)));

            TMP_Text[] numbers = ShadowStrikeUIBuilder.Figures(card, Top, new Vector2(0f, -650f), out RectTransform[] cells);
            var medals = new GameObject[numbers.Length];
            var beats = new CanvasGroup[numbers.Length + 1];
            for (int i = 0; i < numbers.Length; i++)
            {
                medals[i] = Icon("Best", cells[i], UiKit.Star, UITheme.Gold, new Vector2(92f, 52f), 44f).gameObject;
                beats[i] = cells[i].gameObject.AddComponent<CanvasGroup>();
            }
            RectTransform purse = Area("Coins", card, Top, new Vector2(0f, -880f), new Vector2(500f, 120f));
            Icon("Icon", purse, UiKit.Coin, UITheme.Gold, new Vector2(-104f, 0f), 88f);
            Set(summary, "coins", Words("CoinsLabel", purse, "+0", 88f, UITheme.Gold, Center, new Vector2(70f, 0f), new Vector2(240f, 100f), TextAlignmentOptions.Left));
            beats[numbers.Length] = purse.gameObject.AddComponent<CanvasGroup>();
            Set(summary, "figures", numbers);
            Set(summary, "medals", medals);
            Set(summary, "beats", beats);

            Button onward = Chief("Way", card, "CONTINUE", Bottom, new Vector2(0f, 84f), new Vector2(640f, 160f));
            GoesBack(onward, 30);
            Set(hud, "summaryRoot", page.gameObject);
            Set(hud, "summaryPage", summary);
            Set(hud, "summaryButton", onward);
            page.gameObject.SetActive(false);
        }
    }
}
