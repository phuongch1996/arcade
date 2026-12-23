using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Currency = PocketArcade.ArcadeWallet.Currency;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private ArcadeWallet wallet;
        private RectTransform shop, shopPanel, shopOptions, shopTabs;
        private Text homeGold, homeTicket;
        private readonly List<Action> refreshShopOptions = new();
        private float refreshShopAt;
        private GameObject homeShopDot;
        private string GoldBalance => $"{wallet.Count(Currency.Gold)}/{wallet.Capacity(Currency.Gold)}";
        private string TicketBalance => $"{(wallet.UnlimitedTickets ? "∞ · " : "")}{wallet.Count(Currency.Ticket)}/{wallet.Capacity(Currency.Ticket)}";

        private void AddHomeWallet(Transform parent)
        {
            var row = Row(parent, 42);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var gold = Button(row, GoldBalance, () => OpenShop(0), AmberTheme, 22, ButtonKind.Tab, "UI/coin_48");
            var ticket = Button(row, TicketBalance, () => OpenShop(1), SkyTheme, 22, ButtonKind.Tab, "UI/ticket_48");
            Size((RectTransform)gold.transform, 156, -1);
            Size((RectTransform)ticket.transform, 134, -1);
            homeGold = gold.GetComponentInChildren<Text>();
            homeTicket = ticket.GetComponentInChildren<Text>();
        }

        private GameObject AddRewardDot(Button button, float size)
        {
            var rim = Art(button.transform, "UI/circle_96");
            rim.name = "Reward available";
            var rect = rim.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.anchoredPosition = new Vector2(-8, -8);
            rect.sizeDelta = Vector2.one * size;
            var dot = Art(rect, "UI/circle_96");
            dot.color = new Color32(255, 34, 57, 255);
            dot.rectTransform.sizeDelta = Vector2.one * (size - 5);
            return rim.gameObject;
        }

        private void RefreshShopDot()
        {
            if (homeShopDot != null)
                homeShopDot.SetActive(wallet.HasReward(Currency.Gold, AllowsReward) || wallet.HasReward(Currency.Ticket, AllowsReward));
        }

        private const string ShopArt = "Pocket/Shop/";
        private Color ShopNavy => ActivePalette.Panel;
        private static readonly Color ShopText = new Color32(198, 218, 245, 255);
        private Text shopGold, shopTickets;
        private ScrollRect shopScroll;
        private int shopTab;
        private bool chestLoading, chestRetry;
        private bool WideShop => inGame && UsesLandscape(current);

        private Image ShopPicture(Transform parent, string key, float side)
        {
            var picture = Art(parent, ShopArt + key);
            Size(picture.rectTransform, side, side);
            return picture;
        }

        private RectTransform ShopRow(Transform parent, float height, int inset = 0)
        {
            var row = Row(parent, height);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.padding = new RectOffset(inset, inset, 0, 0);
            layout.spacing = 12;
            return row;
        }

        private static void ShopFill(RectTransform item, float height = -1)
        {
            Size(item, 0, height);
            item.GetComponent<LayoutElement>().flexibleWidth = 1;
        }

        private static void FitShopText(Text text)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = 17;
        }

        private Text ShopBalance(Transform parent, string icon, Color color)
        {
            var row = ShopRow(parent, 68, 18);
            ShopFill(row, 68);
            var surface = row.gameObject.AddComponent<Image>();
            StyleFrame(surface, ShopNavy);
            BindTheme(surface, ThemePart.Panel);
            ShopPicture(row, icon, 54);
            var text = Label(row, "", 30, 52, color);
            text.fontStyle = FontStyle.Bold;
            ShopFill(text.rectTransform, 52);
            FitShopText(text);
            return text;
        }

        private void OpenShop(int tab)
        {
            if (shop != null) return;
            cancelAdLoad?.Invoke();
            if (playInput != null) playInput.Cancel();
            PauseRhythm();
            // Cover the entire display, even when the game page is narrower than the canvas.
            shop = Element("Wallet shop", canvas.transform);
            Stretch(shop);
            shop.gameObject.AddComponent<Image>().color = new Color32(6, 10, 26, 210);
            var margins = new RectOffset(20, 20, 18, 20);
            if (WideShop)
            {
                shopPanel = ShopRow(shop, 0);
                var layout = shopPanel.GetComponent<HorizontalLayoutGroup>();
                layout.padding = margins;
                layout.childForceExpandHeight = true;
            }
            else shopPanel = Stack(shop, margins, 14);
            shopPanel.anchorMin = shopPanel.anchorMax = new Vector2(.5f, .5f);
            var frame = shopPanel.gameObject.AddComponent<Image>();
            StyleFrame(frame, PageColor, .88f);
            BindTheme(frame, ThemePart.Surface);
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(2, 7, 20, 165);
            shadow.effectDistance = Vector2.down * 8;

            var header = Stack(shopPanel, null, 14);
            if (WideShop)
            {
                Size(header, 304, -1);
                header.GetComponent<LayoutElement>().flexibleWidth = 0;
                header.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            }
            var heading = ShopRow(header, 78);
            ShopPicture(heading, "Store", 78);
            var title = Label(heading, "Shop", 46, 72, Ink, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            ShopFill(title.rectTransform, 72);
            HeaderIcon(heading, "Close shop", "Pocket/UI/cross_48", AmberTheme, CloseShop);

            var balances = WideShop ? Stack(header, null, 12) : ShopRow(header, 68);
            shopGold = ShopBalance(balances, "Gold", Gold);
            shopTickets = ShopBalance(balances, "Ticket", new Color32(255, 155, 207, 255));
            shopTabs = WideShop ? Stack(header, null, 12) : ShopRow(header, 78);
            var viewport = Element("Shop viewport", shopPanel);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            ShopFill(viewport, 0);
            viewport.GetComponent<LayoutElement>().flexibleHeight = 1;
            shopScroll = viewport.gameObject.AddComponent<ScrollRect>();
            shopScroll.horizontal = false;
            shopScroll.movementType = ScrollRect.MovementType.Clamped;
            shopScroll.viewport = viewport;
            shopOptions = Stack(viewport, new RectOffset(0, 0, 2, 6), WideShop ? 8 : 12);
            shopOptions.anchorMin = Vector2.up;
            shopOptions.anchorMax = Vector2.one;
            shopOptions.pivot = new Vector2(.5f, 1);
            shopOptions.sizeDelta = Vector2.zero;
            shopOptions.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            shopScroll.content = shopOptions;

            FitPageSafeArea();
            ShowShopTab(tab);
            AnimateDialog(shop, shopPanel);
        }

        private void CloseShop()
        {
            if (chestLoading) cancelAdLoad?.Invoke();
            chestRetry = false;
            AnimateDialog(shop, shopPanel, true);
            shop = shopPanel = shopOptions = shopTabs = null;
            shopScroll = null;
            shopGold = shopTickets = null;
            ResumeRhythm();
            refreshShopOptions.Clear();
            RefreshWalletLabels();
        }

        private void RefreshWalletLabels()
        {
            RefreshShopDot();
            if (ended && gameResult != null) RefreshResultBalances();
            if (homeGold != null) homeGold.text = GoldBalance;
            if (homeTicket != null) homeTicket.text = TicketBalance;
            if (shopGold != null) shopGold.text = GoldBalance;
            if (shopTickets != null) shopTickets.text = TicketBalance;
        }

        private void UpdateWalletShop()
        {
            if (shop == null) return;
            int bottom = page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            // Keep the lower 11% clear. Only the offers scroll on short screens.
            var center = page.TransformPoint(page.rect.center + Vector2.up * (bottom * .5f));
            var local = shop.InverseTransformPoint(center);
            shopPanel.anchoredPosition = new Vector2(local.x, local.y);
            // Stable tab positions. Header + five offers and a bonus strip fit in 1080 units.
            shopPanel.sizeDelta = new Vector2(Mathf.Min(WideShop ? 992 : 676, page.rect.width - 28),
                Mathf.Min(1080, page.rect.height - bottom - 32));
            if (Time.unscaledTime < refreshShopAt) return;
            RefreshWalletLabels();
            foreach (var refresh in refreshShopOptions) refresh();
            refreshShopAt = Time.unscaledTime + .5f;
        }

        private void ShowShopTab(int tab)
        {
            themeViews.RemoveAll(view => view.image == null);
            shopTab = tab;
            Clear(shopTabs);
            Clear(shopOptions);
            refreshShopOptions.Clear();
            string[] tabs = { "Gold", "Tickets", "Themes" };
            string[] icons = { "Gold", "Ticket", "Palette" };
            Color[] colors = { AmberTheme, SkyTheme, GrapeTheme };
            for (int i = 0; i < tabs.Length; i++)
            {
                int selected = i;
                bool active = i == tab;
                var button = Button(shopTabs, tabs[i], () => ShowShopTab(selected),
                    active ? colors[i] : ShopNavy, 26, active ? ButtonKind.Tab : ButtonKind.Piece, ShopArt + icons[i]);
                ShopFill((RectTransform)button.transform, 78);
                if (!active)
                {
                    StyleFrame(button.image, ShopNavy);
                    BindTheme(button.image, ThemePart.Panel);
                }
                var icon = (RectTransform)button.transform.Find("Button icon");
                icon.sizeDelta = Vector2.one * 51;
                icon.anchoredPosition = new Vector2(WideShop ? 45 : 11, active ? 3 : 0);
                var label = button.GetComponentInChildren<Text>();
                label.fontStyle = FontStyle.Bold;
                label.rectTransform.offsetMin = new Vector2(60, active ? 5 : 0);
                label.rectTransform.offsetMax = new Vector2(-7, 0);
                FitShopText(label);
                if (i < 2)
                {
                    var currency = i == 0 ? Currency.Gold : Currency.Ticket;
                    var dot = AddRewardDot(button, 19);
                    refreshShopOptions.Add(() => dot.SetActive(wallet.HasReward(currency, AllowsReward)));
                }
            }
            if (tab == 2) ShopThemes();
            else ShopCurrency(tab == 0 ? Currency.Gold : Currency.Ticket);

            FadeIn(shopOptions);
            shopScroll.StopMovement();
            shopOptions.anchoredPosition = Vector2.zero;
            refreshShopAt = 0;
            UpdateWalletShop();
        }

        private void ShopCurrency(Currency currency)
        {
            bool gold = currency == Currency.Gold;
            string key = currency.ToString();
            string unit = gold ? "Gold" : "Ticket";
            if (gold)
                ShopOffer("BonusGold", "Special offers", "Gold packs", AmberTheme,
                    () => PurchaseAction("View", "Store", Online && rewardAd == null),
                    () => { OpenOffers(); return true; });
            ShopOffer("Gift" + key, "Daily gift", $"+{ArcadeWallet.FreeReward(currency)} {unit}",
                LimeTheme, () => wallet.FreeAvailable(currency) ? ("Claim", ShopArt + "Claim", true) : DailyUnavailable(wallet.Full(currency)),
                () => wallet.ClaimFree(currency));
            ShopOffer("Bonus" + key, "Offline bonus", $"+{ArcadeWallet.BonusReward(currency)} {(gold ? "Gold" : "Tickets")}",
                LimeTheme, () => BonusAction(currency),
                () => wallet.ClaimBonus(currency));
            if (!gold)
            {
                var hint = ShopItem("Ticket progress", new Color32(65, 46, 106, 255));
                ShopPicture(hint, "Unlimited", WideShop ? 80 : 106);
                var text = Label(hint, "", 23, 62, Ink, TextAnchor.MiddleLeft);
                ShopFill(text.rectTransform, 62);
                FitShopText(text);
                var count = Label(hint, "", 26, 50, Gold);
                count.fontStyle = FontStyle.Bold;
                Size(count.rectTransform, 64, 50);
                refreshShopOptions.Add(() =>
                {
                    text.text = wallet.UnlimitedTickets ? "Unlimited today • Hints and card Undo still cost 1 ticket" :
                        "Claim 3 bonuses to unlock unlimited tickets for the day";
                    count.text = $"{3 - wallet.BonusRemaining(currency)}/3";
                });
            }
            ShopOffer("Chest", "Daily chest", "+100 Gold  +5 Tickets",
                AmberTheme, ChestAction, WatchChestAd);
            ShopOffer("To" + key, "Exchange", gold
                ? $"1 Ticket → {ArcadeWallet.TicketTradeIn} Gold"
                : $"{ArcadeWallet.TicketPrice} Gold → 1 Ticket",
                SkyTheme, () => PurchaseAction("Exchange", "Trade", wallet.CanExchange(currency)), () => wallet.Exchange(currency));
            ShopOffer("Expand" + key, "Expand wallet", gold ? "+100 slots • 100 Gold" : "+1 slot • 100 Gold",
                GrapeTheme, () => PurchaseAction("Expand", "Plus", wallet.CanExpand(currency)), () => wallet.Expand(currency));
        }

        private (string, string, bool) ChestAction()
        {
            if (!wallet.ChestAvailable)
                return DailyUnavailable(wallet.Full(Currency.Gold) && wallet.Full(Currency.Ticket));
            if (!AllowsReward) return ("No ads", ShopArt + "Lock", false);
            if (chestLoading) return ("Loading...", "Pocket/UI/stopwatch_48", false);
            return (chestRetry ? "Retry ad" : "Watch ad", "Pocket/UI/right_48", rewardAd == null);
        }

        private bool WatchChestAd()
        {
            if (shop == null || chestLoading || rewardAd != null || !AllowsReward || !wallet.ChestAvailable)
                return false;

            // Both wallet tabs share one request. Only the SDK's earned event can open the chest.
            chestLoading = true;
            WatchRewardAd(() => wallet.ClaimChest(), outcome =>
            {
                chestLoading = false;
                chestRetry = outcome == AdOutcome.Unavailable;
                refreshShopAt = 0;
                UpdateWalletShop();
                RefreshWalletLabels();
            });
            return true;
        }

        private static (string, string, bool) PurchaseAction(string label, string glyph, bool available) =>
            (label, ShopArt + (available ? glyph : "Lock"), available);

        private static (string, string, bool) DailyUnavailable(bool full) =>
            full ? ("Full", ShopArt + "Lock", false) : ("Tomorrow", "Pocket/UI/stopwatch_48", false);

        private (string, string, bool) BonusAction(Currency currency)
        {
            int left = wallet.BonusRemaining(currency);
            if (left == 0) return currency == Currency.Ticket
                ? ("∞ active", "Pocket/UI/tick_48", false) : DailyUnavailable(false);
            if (wallet.Full(currency)) return DailyUnavailable(true);
            var wait = wallet.BonusWait(currency);
            return wait.TotalSeconds > 0
                ? ($"{(int)wait.TotalMinutes:00}:{wait.Seconds:00}", "Pocket/UI/stopwatch_48", false)
                : ($"Claim ({left})", ShopArt + "Claim", wallet.BonusAvailable(currency));
        }

        private delegate (string label, string icon, bool enabled) ShopActionState();

        private RectTransform ShopItem(string title, Color color)
        {
            float height = WideShop ? 104 : 126;
            var row = ShopRow(shopOptions, height, 14);
            row.name = title;
            var size = row.GetComponent<LayoutElement>();
            size.minHeight = height;
            size.minWidth = size.preferredWidth = 0;
            StyleFrame(row.gameObject.AddComponent<Image>(), color);
            return row;
        }

        private void ShopOffer(string icon, string title, string description, Color color,
            ShopActionState state, Func<bool> apply)
        {
            var row = ShopItem(title, Color.Lerp(PageColor, ShopNavy, .72f));
            ShopPicture(row, icon, WideShop ? 80 : 106);
            var caption = Stack(row, null, 3);
            ShopFill(caption, 86);
            caption.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            var name = Label(caption, title, 29, 40, Ink, TextAnchor.MiddleLeft);
            name.fontStyle = FontStyle.Bold;
            FitShopText(name);
            FitShopText(Label(caption, description, 23, 34, ShopText, TextAnchor.MiddleLeft));
            ShopAction(row, color, state, apply);
        }

        private void ShopThemes()
        {
            bool needsSpace = wallet.Capacity(Currency.Gold) < ArcadeWallet.ThemePrice;
            if (needsSpace)
            {
                var hint = ShopItem("Gold storage", ShopNavy);
                ShopPicture(hint, "ExpandGold", WideShop ? 80 : 106);
                var message = Label(hint, "Expand gold storage to buy themes", 23, 72, ShopText, TextAnchor.MiddleLeft);
                ShopFill(message.rectTransform, 72);
                FitShopText(message);
                var expand = Button(hint, "Gold", () => ShowShopTab(0), AmberTheme, 23, icon: ShopArt + "Gold");
                Size((RectTransform)expand.transform, 182, WideShop ? 68 : 78);
            }
            for (int i = 0; i < WalletThemes.Length; i++)
            {
                int theme = i;
                var preview = WalletThemes[theme];
                string name = preview.Name;
                var card = ShopItem(name, preview.Base);
                var border = card.gameObject.AddComponent<Outline>();
                border.effectDistance = new Vector2(2, -2);
                var landscape = Art(card, preview.Scene);
                landscape.preserveAspect = true;
                Size(landscape.rectTransform, 164, 80);
                var caption = Stack(card, null, 3);
                ShopFill(caption, 86);
                var heading = ShopRow(caption, 42);
                heading.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                ShopPicture(heading, name, 40);
                var title = Label(heading, name, 29, 40, Ink, TextAnchor.MiddleLeft);
                ShopFill(title.rectTransform, 40);
                title.fontStyle = FontStyle.Bold;
                FitShopText(title);
                var info = ShopRow(caption, 34);
                var layout = info.GetComponent<HorizontalLayoutGroup>();
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.spacing = 4;
                var currency = ShopPicture(info, "Gold", 32);
                var price = Label(info, "", 23, 34, Gold, TextAnchor.MiddleLeft);
                ShopFill(price.rectTransform, 34);
                FitShopText(price);
                refreshShopOptions.Add(() =>
                {
                    bool owned = wallet.OwnsTheme(theme);
                    currency.gameObject.SetActive(!owned);
                    price.text = theme == 0 ? "Default" : owned ? "Owned" : ArcadeWallet.ThemePrice + " Gold";
                    price.color = owned ? ShopText : Gold;
                    border.effectColor = wallet.ActiveTheme == theme ? preview.Edge : ShopNavy;
                });
                ShopAction(card, LimeTheme,
                    () =>
                    {
                        if (wallet.ActiveTheme == theme) return ("Equipped", "Pocket/UI/tick_48", false);
                        if (wallet.OwnsTheme(theme)) return ("Equip", "Pocket/UI/tick_48", true);
                        return PurchaseAction("Buy", "Cart", wallet.Count(Currency.Gold) >= ArcadeWallet.ThemePrice);
                    },
                    () =>
                    {
                        if (!wallet.SelectTheme(theme)) return false;
                        ApplySelectedTheme();
                        return true;
                    });
            }
        }

        private void ShopAction(Transform parent, Color color, ShopActionState state, Func<bool> apply)
        {
            var initial = state();
            var button = Button(parent, initial.label, () =>
            {
                if (!apply()) return;
                refreshShopAt = 0;
                UpdateWalletShop();
            }, color, 24, icon: initial.icon);
            Size((RectTransform)button.transform, 182, WideShop ? 68 : 78);
            var text = button.GetComponentInChildren<Text>();
            var symbol = button.transform.Find("Button icon").GetComponent<Image>();
            symbol.rectTransform.sizeDelta = Vector2.one * 29;
            text.rectTransform.offsetMin = new Vector2(44, 8);
            refreshShopOptions.Add(() =>
            {
                var currentState = state();
                button.interactable = currentState.enabled;
                text.text = currentState.label;
                SetArt(symbol, currentState.icon, Color.white);
            });
        }

        private const string HintLabel = "Hint · 1";

        private Button hudHint;

        private void AddHintButton(Action showHint, Color color)
        {
            hudHint = Button(AddHudActionRow(alignLeft: true), HintLabel, showHint, color, 25, icon: "UI/ticket_48");
            FitActionButton(hudHint.GetComponentInChildren<Text>(), HudButtonHeight);
        }

        // Only charge after the game finds a playable hint. Daily unlimited uses don't apply.
        private bool SpendHintTicket() => SpendSupportTicket(allowUnlimited: false);

        private bool SpendSupportTicket(bool allowUnlimited = true)
        {
            if (wallet.SpendTicket(allowUnlimited)) return true;
            OpenShop(1);
            return false;
        }
    }
}
