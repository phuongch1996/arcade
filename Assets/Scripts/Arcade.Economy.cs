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
        private Text homeGold, homeTicket, shopBalance;
        private readonly List<Action> refreshShopOptions = new();
        private float refreshShopAt;
        private static readonly (string name, Color color)[] WalletThemes =
        {
            ("Classic", new Color32(31, 42, 60, 255)),
            ("Midnight", new Color32(46, 31, 75, 255)),
            ("Lagoon", new Color32(12, 53, 74, 255)),
            ("Forest", new Color32(23, 57, 43, 255))
        };
        private Color PageColor => WalletThemes[Mathf.Clamp(wallet.ActiveTheme, 0, WalletThemes.Length - 1)].color;
        private string GoldBalance => $"{wallet.Count(Currency.Gold)}/{wallet.Capacity(Currency.Gold)}";
        private string TicketBalance => $"{(wallet.UnlimitedTickets ? "∞" : wallet.Count(Currency.Ticket).ToString())}/{wallet.Capacity(Currency.Ticket)}";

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

        private void OpenShop(int tab)
        {
            if (shop != null) return;
            if (playInput != null) playInput.Cancel();
            shop = Element("Wallet shop", page);
            PauseRhythm();
            shop.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(shop);
            shop.gameObject.AddComponent<Image>().color = new Color32(13, 18, 31, 232);
            shopPanel = Stack(shop, new RectOffset(20, 20, 20, 16), 10);
            var frame = shopPanel.gameObject.AddComponent<Image>();
            StyleFrame(frame, PageColor);
            frame.raycastTarget = false;

            var heading = Row(shopPanel, 54);
            Label(heading, "Shop", 38, -1, Ink, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            var close = Button(heading, "Close", CloseShop, AmberTheme, 24, icon: "UI/cross_48");
            Size((RectTransform)close.transform, 155, -1);
            heading.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            heading.GetChild(0).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            shopBalance = Label(shopPanel, "", 25, 48, Ink);
            shopTabs = Row(shopPanel, 52);
            var viewport = Element("Shop viewport", shopPanel);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            Size(viewport, -1, 0);
            viewport.GetComponent<LayoutElement>().flexibleHeight = 1;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;
            shopOptions = Stack(viewport, new RectOffset(0, 0, 2, 5), 10);
            shopOptions.anchorMin = Vector2.up;
            shopOptions.anchorMax = Vector2.one;
            shopOptions.pivot = new Vector2(.5f, 1);
            shopOptions.sizeDelta = Vector2.zero;
            shopOptions.anchoredPosition = Vector2.zero;
            shopOptions.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = shopOptions;

            ShowShopTab(tab);
            UpdateWalletShop();
        }

        private void CloseShop()
        {
            shop.gameObject.SetActive(false);
            Destroy(shop.gameObject);
            shop = null;
            ResumeRhythm();
            refreshShopOptions.Clear();
            RefreshWalletLabels();
        }

        private void RefreshWalletLabels()
        {
            if ((current is Game.Dino or Game.FallDown or Game.FruitMerge) && ended && gameResult != null) RefreshResultBalances();
            if (homeGold != null) homeGold.text = GoldBalance;
            if (homeTicket != null) homeTicket.text = TicketBalance;
            if (shopBalance != null)
                shopBalance.text = $"Gold {GoldBalance}     Ticket {TicketBalance}";
        }

        private void UpdateWalletShop()
        {
            if (shop == null) return;
            int bottom = page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            shopPanel.offsetMin = new Vector2(10, bottom + 8);
            shopPanel.offsetMax = new Vector2(-10, -8);
            if (Time.unscaledTime < refreshShopAt) return;
            RefreshWalletLabels();
            foreach (var refresh in refreshShopOptions) refresh();
            refreshShopAt = Time.unscaledTime + .5f;
        }

        private void ShowShopTab(int tab)
        {
            Clear(shopTabs);
            Clear(shopOptions);
            refreshShopOptions.Clear();
            string[] tabs = { "Gold", "Tickets", "Themes" };
            string[] icons = { "UI/coin_48", "UI/ticket_48", "UI/palette_48" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int selected = i;
                Button(shopTabs, tabs[i], () => ShowShopTab(selected), i == tab ? Accent : Panel, 24, ButtonKind.Tab, icons[i]);
            }
            shopOptions.anchoredPosition = Vector2.zero;
            if (tab == 2)
            {
                for (int i = 0; i < WalletThemes.Length; i++)
                {
                    int theme = i;
                    ShopOffer(WalletThemes[i].name, i == 0 ? "Default cabinet" : "Cabinet color • 200 Gold",
                        () => wallet.ActiveTheme == theme ? "Equipped" : wallet.OwnsTheme(theme) ? "Equip" : "Buy",
                        () => wallet.ActiveTheme != theme && (wallet.OwnsTheme(theme) || wallet.Count(Currency.Gold) >= 200),
                        () =>
                        {
                            if (!wallet.SelectTheme(theme, 200)) return false;
                            UpdateScreenBackdrop(inGame);
                            shopPanel.GetComponent<Image>().color = PageColor;
                            return true;
                        }, "UI/palette_48");
                }
            }
            else
            {
                Currency currency = tab == 0 ? Currency.Gold : Currency.Ticket;
                string icon = icons[tab];
                ShopOffer("Daily free", $"+{ArcadeWallet.FreeReward(currency)} {currency}",
                    () => wallet.Full(currency) ? "Full" : wallet.FreeAvailable(currency) ? "Claim" : "Tomorrow",
                    () => wallet.FreeAvailable(currency), () => wallet.ClaimFree(currency), icon);
                ShopOffer("Offline bonus", $"+{ArcadeWallet.BonusReward(currency)} {currency}",
                    () => BonusLabel(currency), () => wallet.BonusAvailable(currency),
                    () => wallet.ClaimBonus(currency), icon);
                ShopOffer("Daily chest", "+100 Gold and +5 Ticket",
                    () => wallet.ChestAvailable ? "Open" : "Unavailable", () => wallet.ChestAvailable,
                    wallet.ClaimChest, "UI/chest_72");
                if (currency == Currency.Ticket)
                    Label(shopOptions, "Use all 3 daily Ticket bonuses to unlock ∞ for the day.", 20, 43, Muted);
                ShopOffer("Exchange", tab == 0 ? "1 Ticket → 25 Gold" : "50 Gold → 1 Ticket",
                    () => "Exchange", () => wallet.CanExchange(currency), () => wallet.Exchange(currency), icons[1 - tab]);
                ShopOffer("Expand wallet", tab == 0 ? "+100 capacity • 100 Gold" : "+1 capacity • 100 Gold",
                    () => "Expand", () => wallet.CanExpand(currency), () => wallet.Expand(currency), "UI/expand_72");
            }
            refreshShopAt = 0;
        }

        private string BonusLabel(Currency currency)
        {
            int left = wallet.BonusRemaining(currency);
            if (left == 0) return currency == Currency.Ticket ? "∞ active" : "Tomorrow";
            if (wallet.Full(currency)) return "Full";
            var wait = wallet.BonusWait(currency);
            return wait.TotalSeconds > 0 ? $"{(int)wait.TotalMinutes:00}:{wait.Seconds:00}" : $"Claim ({left})";
        }

        private void ShopOffer(string title, string description, Func<string> label, Func<bool> enabled,
            Func<bool> apply, string icon)
        {
            var row = Row(shopOptions, 84);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var caption = Stack(row, new RectOffset(8, 0, 7, 0), 1);
            caption.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Label(caption, title, 25, 35, Ink, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            Label(caption, description, 21, 32, Muted, TextAnchor.MiddleLeft);
            var button = Button(row, label(), () =>
            {
                if (apply())
                {
                    PlayGameSound("fill", .45f);
                    RefreshWalletLabels();
                    foreach (var refresh in refreshShopOptions) refresh();
                }
            }, SkyTheme, 23, icon: icon);
            Size((RectTransform)button.transform, 214, -1);
            var text = button.GetComponentInChildren<Text>();
            refreshShopOptions.Add(() =>
            {
                button.interactable = enabled();
                text.text = label();
            });
        }

        private bool SpendSupportTicket(bool allowUnlimited = true)
        {
            if (wallet.SpendTicket(allowUnlimited)) return true;
            OpenShop(1);
            return false;
        }
    }
}
