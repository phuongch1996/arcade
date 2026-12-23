using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private PouchStore store;
        private Button noAdsIcon, bundleButton, goldButton;
#if UNITY_IOS || UNITY_EDITOR
        private Button offerRestore;
#endif
        private RectTransform offers;
        private Text offerStatus;
        private float nextStoreCheck;
        private static bool Online => Application.internetReachability != NetworkReachability.NotReachable;
        private bool HasAutomaticAds => adConfigReady && !wallet.NoAds && (adRules.Banner != null ||
            adRules.Open != null || adRules.Interstitial != null || adRules.Break != null);
        private string StoreStatus => !Online ? "Connect to the internet to shop." :
            store?.Status ?? "Purchases are available on mobile.";

        private void StartStore()
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            store = new PouchStore(wallet, StoreChanged);
            if (Online) store.Connect();
#endif
        }

        private void UpdateStore()
        {
            if (Time.unscaledTime < nextStoreCheck) return;
            nextStoreCheck = Time.unscaledTime + .5f;
            if (Online) store?.Connect();
            RefreshOffers();
        }

        private void StoreChanged()
        {
            if (wallet.NoAds) RemoveAutomaticAds();
            RefreshWalletLabels();
            RefreshOffers();
        }

        private void AddNoAdsIcon(Transform row)
        {
            noAdsIcon = Button(row, "ADS", OpenOffers, AmberTheme, 23);
            noAdsIcon.name = "No Ads";
            Size((RectTransform)noAdsIcon.transform, HeaderButtonSize, HeaderButtonSize);
            var text = noAdsIcon.GetComponentInChildren<Text>();
            text.fontStyle = FontStyle.Bold;
            text.color = new Color32(50, 27, 78, 255);
            text.rectTransform.offsetMin = new Vector2(1, 6);
            text.rectTransform.offsetMax = new Vector2(-1, 0);
            // Contrasting outline keeps the diagonal readable over the lettering.
            foreach (int width in new[] { 9, 5 })
            {
                var slash = Element("Strike", noAdsIcon.transform);
                slash.sizeDelta = new Vector2(57, width);
                slash.anchoredPosition = new Vector2(0, 3);
                slash.localRotation = Quaternion.Euler(0, 0, 42);
                var line = slash.gameObject.AddComponent<Image>();
                line.raycastTarget = false;
                line.color = width == 9 ? Color.white : new Color32(230, 32, 65, 255);
            }
            RefreshOffers();
        }

        private void OpenOffers()
        {
            if (offers != null || rewardAd != null || settings != null) return;
            offers = Element("PlayPouch offers", canvas.transform);
            Stretch(offers);
            offers.gameObject.AddComponent<Image>().color = new Color32(6, 9, 26, 228);
            var panel = Stack(offers, new RectOffset(22, 22, 20, 20), 14);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .53f);
            panel.sizeDelta = new Vector2(650, 0);
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            StyleFrame(panel.gameObject.AddComponent<Image>(), PageColor);
            var heading = ShopRow(panel, 76);
            ShopPicture(heading, "Store", 72);
            var title = Label(heading, "Special Offers", 39, 68, Ink, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            ShopFill(title.rectTransform, 68);
            var close = HeaderIcon(heading, "Close offers", "Pocket/UI/cross_48", AmberTheme, CloseOffers);
            bundleButton = AddOffer(panel, PouchStore.NoAds, "Chest", "No Ads + 300 Gold", "One-time purchase", AmberTheme);
            FitShopText(Label(panel, "Removes all ads except optional rewarded videos.", 23, 38, ShopText));
            goldButton = AddOffer(panel, PouchStore.Gold, "BonusGold", "1,000 Gold", "Buy as often as you like", LimeTheme);
            offerStatus = Label(panel, "", 23, 50, Ink);
            FitShopText(offerStatus);
#if UNITY_IOS || UNITY_EDITOR
            offerRestore = Button(Row(panel, 66), "Restore Purchases", RestorePurchases, SkyTheme, 25, icon: "UI/redo_48");
#endif
            RefreshOffers();
            AnimateDialog(offers, panel);
            EventSystem.current?.SetSelectedGameObject(close.gameObject);
        }

        private Button AddOffer(Transform parent, string id, string art, string title, string detail, Color face)
        {
            var row = ShopRow(parent, 134, 14);
            StyleFrame(row.gameObject.AddComponent<Image>(), ShopNavy);
            ShopPicture(row, art, 88);
            var caption = Stack(row, null, 2);
            ShopFill(caption, 86);
            var name = Label(caption, title, 29, 45, Ink, TextAnchor.MiddleLeft);
            name.fontStyle = FontStyle.Bold;
            FitShopText(name);
            FitShopText(Label(caption, detail, 22, 36, ShopText, TextAnchor.MiddleLeft));
            var button = Button(row, "...", () => { if (Online) store?.Buy(id); }, face, 28);
            Size((RectTransform)button.transform, 176, 80);
            FitShopText(button.GetComponentInChildren<Text>());
            return button;
        }

        private void RefreshOffers()
        {
            if (noAdsIcon != null) noAdsIcon.gameObject.SetActive(Online && HasAutomaticAds);
#if UNITY_IOS || UNITY_EDITOR
            RefreshRestoreControls();
            if (offerRestore != null) offerRestore.interactable = Online && store?.Ready == true;
#endif
            if (offers == null) return;
            RefreshPrice(bundleButton, PouchStore.NoAds, "$4.90", wallet.NoAds);
            RefreshPrice(goldButton, PouchStore.Gold, "$2.90", false);
            offerStatus.text = StoreStatus;
        }

        private void RefreshPrice(Button button, string id, string preview, bool owned)
        {
            button.interactable = Online && !owned && (id != PouchStore.NoAds || HasAutomaticAds) && store?.CanBuy(id) == true;
            var price = store?.Price(id);
            button.GetComponentInChildren<Text>().text = owned ? "Owned" :
                !string.IsNullOrEmpty(price) ? price : store?.Ready == true ? "Unavailable" : preview;
        }

        private void RestorePurchases()
        {
            if (Online) store?.Restore();
        }

        private void CloseOffers()
        {
            AnimateDialog(offers, (RectTransform)offers.GetChild(0), true);
            offers = null;
            EventSystem.current?.SetSelectedGameObject(null);
            RefreshWalletLabels();
        }
    }
}
