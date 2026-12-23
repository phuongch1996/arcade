using UnityEngine;
using UnityEngine.UI;
using DeviceScreen = UnityEngine.Device.Screen;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private RectTransform launchCover, launchHorizon, launchFill, launchFooter;
        private CanvasGroup launchGroup;
        private Text launchCaption;
        private readonly (RectTransform card, GameObject face, GameObject back)[] launchCards = new (RectTransform, GameObject, GameObject)[3];
        private int dealtCards, launchCovers;
        private double launchStart, launchComplete;

        private void BeginLaunch(int theme)
        {
#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS
            if (DeviceScreen.orientation != ScreenOrientation.Portrait)
                DeviceScreen.orientation = ScreenOrientation.Portrait;
#endif
            launchComplete = 0;
            launchCovers = 0;
            var palette = WalletThemes[theme];
            launchCover = Element("Launch screen", canvas.transform);
            Stretch(launchCover);
            launchCover.gameObject.AddComponent<Image>().color = palette.Base;
            launchGroup = launchCover.gameObject.AddComponent<CanvasGroup>();

            var sky = Art(launchCover, "Pocket/Themes/Sky");
            sky.color = palette.Sky;
            sky.preserveAspect = false;
            Stretch(sky.rectTransform);
            launchHorizon = Art(launchCover, palette.Scene).rectTransform;
            launchHorizon.anchorMin = launchHorizon.anchorMax = launchHorizon.pivot = new Vector2(.5f, 0);

            var brand = Element("PlayPouch", launchCover);
            brand.anchorMin = brand.anchorMax = new Vector2(.5f, .61f);
            brand.sizeDelta = new Vector2(660, 390);
            // Shuffle a copy so the Home catalogue and favorite order stay intact.
            var deck = (Entry[])Catalog.Clone();
            Shuffle(deck);
            dealtCards = 0;
            for (int i = launchCards.Length - 1; i >= 0; i--)
            {
                var card = GameCover(brand, deck[i].Id, palette.Card);
                var shadow = card.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0, 0, 0, .38f);
                shadow.effectDistance = new Vector2(0, -9);
                var rect = card.rectTransform;
                rect.sizeDelta = Vector2.one * (i == 2 ? 203 : 170);
                var face = rect.GetChild(0).gameObject;
                var back = Art(rect, "Pocket/UI/star_48");
                back.color = palette.Edge;
                back.rectTransform.sizeDelta = rect.sizeDelta * .47f;
                launchCards[i] = (rect, face, back.gameObject);
            }
            var title = Label(brand, "PlayPouch", 102, -1, Color.white);
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.sizeDelta = new Vector2(654, 142);
            title.rectTransform.anchoredPosition = new Vector2(0, -107);
            var edge = title.gameObject.AddComponent<Outline>();
            edge.effectDistance = new Vector2(3, -5);
            edge.effectColor = palette.Panel;

            launchFooter = Element("Loading progress", launchCover);
            launchFooter.sizeDelta = new Vector2(540, 112);
            launchFooter.pivot = new Vector2(.5f, 0);
            var track = Element("Track", launchFooter);
            track.anchoredPosition = new Vector2(0, 24);
            track.sizeDelta = new Vector2(528, 35);
            var rail = track.gameObject.AddComponent<Image>();
            DotTile(rail, palette.Panel, .70f);
            var rim = rail.gameObject.AddComponent<Outline>();
            rim.effectColor = Color.white;
            rim.effectDistance = new Vector2(2, -2);
            var inside = Element("Track inset", track);
            Stretch(inside);
            inside.offsetMin = Vector2.one * 5;
            inside.offsetMax = -inside.offsetMin;
            launchFill = Element("Fill", inside);
            Stretch(launchFill);
            launchFill.anchorMax = new Vector2(.04f, 1);
            DotTile(launchFill.gameObject.AddComponent<Image>(), palette.Edge, .9f);
            launchCaption = Label(launchFooter, "Loading...", 36, -1, Color.white);
            launchCaption.fontStyle = FontStyle.Bold;
            launchCaption.rectTransform.sizeDelta = new Vector2(500, 52);
            launchCaption.rectTransform.anchoredPosition = new Vector2(0, -29);
            AddControlShadow(launchCaption.gameObject, true);
            launchStart = Time.realtimeSinceStartupAsDouble;
            DrawLaunch(0, 0);
        }

        private void DealLaunchCards(float elapsed)
        {
            for (int i = 0; i < launchCards.Length; i++)
            {
                var (card, face, back) = launchCards[i];
                float t = Mathf.Clamp01((elapsed - .06f - i * .18f) / .52f);
                if (t > 0 && dealtCards == i)
                {
                    card.SetAsLastSibling();
                    dealtCards++;
                }

                // Deal from the same stack. Turn the card edge-on before swapping sides.
                int side = i == 0 ? -1 : i == 1 ? 1 : 0;
                float travel = 1 - (1 - t) * (1 - t) * (1 - t);
                float lift = Mathf.Sin(t * Mathf.PI);
                float turn = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .08f) / .62f));
                bool revealed = turn >= .5f;
                if (face.activeSelf != revealed) face.SetActive(revealed);
                if (back.activeSelf == revealed) back.SetActive(!revealed);
                float yaw = 180 * (revealed ? turn - 1 : turn);
                float tilt = Mathf.Lerp((i - 1) * 7, -15 * side, travel) - 10 * side * lift;
                card.localRotation = Quaternion.Euler(0, side == -1 ? -yaw : yaw, tilt);
                float startY = 145 + i * 4;
                float y = Mathf.Lerp(startY, side == 0 ? 85 : 51, travel) + 54 * lift;
                card.anchoredPosition = new Vector2(side * 166 * travel, y);
                float scale = Mathf.Lerp(142 / card.sizeDelta.x, 1, travel) + .05f * lift;
                card.localScale = new Vector3(scale, scale, 1);
            }
        }

        private void DrawLaunch(float progress, float elapsed)
        {
            DealLaunchCards(elapsed);
            var size = launchCover.rect.size;
            float width = Mathf.Max(size.x, size.y * .76f);
            launchHorizon.sizeDelta = new Vector2(width, width * (272f / 720));
            float inset = DeviceScreen.safeArea.yMin / Mathf.Max(1, DeviceScreen.height);
            // Keep the bar above the illustrated skyline on both phones and tablets.
            float footer = Mathf.Max(.25f, Mathf.Max(ScreenBottomMargin, inset));
            launchFooter.anchorMin = launchFooter.anchorMax = new Vector2(.5f, footer);
            float fill = Mathf.Max(launchFill.anchorMax.x, Mathf.Clamp01(progress));
            launchFill.anchorMax = new Vector2(fill, 1);
            launchCaption.color = new Color(1, 1, 1, .90f + .10f * Mathf.Cos(elapsed * 5));
        }

        private void UpdateLaunch(double now)
        {
            if (adBackground) return;
            float elapsed = (float)(now - launchStart);
            // Spread the library's texture loads over frames, then build Home behind the cover.
            if (launchCovers < Catalog.Length)
            {
                int end = Mathf.Min(launchCovers + 5, Catalog.Length);
                double budget = Time.realtimeSinceStartupAsDouble + .005;
                do LoadArt("Pocket/Home/" + Catalog[launchCovers++].Id);
                while (launchCovers < end && Time.realtimeSinceStartupAsDouble < budget);
            }
            else if (page == null)
            {
                CreateScreenBackdrop();
                Home();
                launchCover.SetAsLastSibling();
            }

            bool waitForOpen = !wallet.NoAds && launchComplete == 0 && elapsed < 2 && adSchedule != null &&
                Application.internetReachability != NetworkReachability.NotReachable &&
                adSchedule.CanOpen(adRules, NowInSession, false);
            float progress = .65f * launchCovers / Catalog.Length;
            if (page != null) progress = waitForOpen ? .84f + .08f * elapsed : 1;
            DrawLaunch(Mathf.Min(progress, elapsed / 1.2f), elapsed);
            if (page == null || elapsed < 1.2f || privacy?.InForm == true || presentAd) return;
            if (waitForOpen && !Present(AdSlot.Open)) return;

            if (launchComplete == 0) launchComplete = now;
            launchFill.anchorMax = Vector2.one;
            launchGroup.alpha = 1 - Mathf.Clamp01((float)(now - launchComplete) / .18f);
            if (launchGroup.alpha > 0) return;
            launchCover.gameObject.SetActive(false);
            Destroy(launchCover.gameObject);
            launchCover = launchHorizon = launchFill = launchFooter = null;
            System.Array.Clear(launchCards, 0, launchCards.Length);
            launchCaption = null;
            launchGroup = null;
        }
    }
}
