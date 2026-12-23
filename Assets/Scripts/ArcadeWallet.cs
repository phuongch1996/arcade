using System;
using UnityEngine;

namespace PocketArcade
{
    internal sealed class ArcadeWallet
    {
        public enum Currency { Gold, Ticket }
        private const string SaveKey = "arcade.wallet.v1";
        private const int ExpansionPrice = 100;
        internal const int TicketPrice = 200, TicketTradeIn = 25;

        [Serializable]
        private sealed class Balance
        {
            public int count, capacity, freeDay, bonusDay, bonusClaims;
            public long lastBonus;

            public Balance(int capacity) => this.capacity = capacity;
        }

        [Serializable]
        private sealed class State
        {
            public Balance gold = new(500);
            public Balance ticket = new(5);
            public int chestDay, ownedThemes, activeTheme;
            public bool noAds;
            public System.Collections.Generic.List<string> paidGoldOrders;
        }

        private readonly State state;
        private readonly Func<DateTimeOffset> now;

        internal ArcadeWallet(Func<DateTimeOffset> clock = null)
        {
            now = clock ?? (() => DateTimeOffset.UtcNow);
            try
            {
                state = JsonUtility.FromJson<State>(PlayerPrefs.GetString(SaveKey));
            }
            catch (ArgumentException)
            {
                state = null;
            }
            if (state?.gold == null || state.ticket == null || state.gold.capacity < 500 || state.ticket.capacity < 5)
                state = new State();
        }

        public bool NoAds => state.noAds;

        // Store the entitlement or transaction ID together with the new balance before acknowledgement.
        internal bool DeliverPurchase(string id, string transaction, bool restored)
        {
            if (id == PouchStore.NoAds)
            {
                if (state.noAds) return true;
                if (!restored && string.IsNullOrEmpty(transaction)) return false;
                state.noAds = true;
                if (!restored) AddPaidGold(300);
            }
            else if (id == PouchStore.Gold && !restored && !string.IsNullOrEmpty(transaction))
            {
                state.paidGoldOrders ??= new();
                if (state.paidGoldOrders.Contains(transaction)) return true;
                state.paidGoldOrders.Add(transaction);
                AddPaidGold(1000);
            }
            else return false;
            Save();
            return true;
        }

        private void AddPaidGold(int amount) =>
            state.gold.count = checked(state.gold.count + amount);

        private Balance Get(Currency currency) => currency == Currency.Gold ? state.gold : state.ticket;
        public int Count(Currency currency) => Get(currency).count;
        public int Capacity(Currency currency) => Get(currency).capacity;
        public bool Full(Currency currency) => Count(currency) >= Capacity(currency);
        public static int FreeReward(Currency currency) => currency == Currency.Gold ? 20 : 1;
        public static int BonusReward(Currency currency) => currency == Currency.Gold ? 100 : 5;
        private static int BonusLimit(Currency currency) => currency == Currency.Gold ? 5 : 3;
        private static int CooldownMinutes(Currency currency) => currency == Currency.Gold ? 30 : 10;
        private static int Day(DateTime date) => date.Year * 10000 + date.Month * 100 + date.Day;

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        private static bool Credit(Balance balance, int amount)
        {
            if (balance.count >= balance.capacity || amount <= 0) return false;
            balance.count = (int)Math.Min(int.MaxValue, (long)balance.count + amount);
            return true;
        }

        public bool Earn(Currency currency, int amount)
        {
            if (!Credit(Get(currency), amount)) return false;
            Save();
            return true;
        }

        public int BonusRemaining(Currency currency)
        {
            Balance balance = Get(currency);
            return balance.bonusDay != Day(now().UtcDateTime)
                ? BonusLimit(currency) : Math.Max(0, BonusLimit(currency) - balance.bonusClaims);
        }

        public bool UnlimitedTickets => BonusRemaining(Currency.Ticket) == 0;

        public TimeSpan BonusWait(Currency currency)
        {
            long left = Get(currency).lastBonus + CooldownMinutes(currency) * 60L - now().ToUnixTimeSeconds();
            return TimeSpan.FromSeconds(Math.Max(0, left));
        }

        public bool FreeAvailable(Currency currency) =>
            !Full(currency) && Get(currency).freeDay < Day(now().UtcDateTime);

        public bool ClaimFree(Currency currency)
        {
            if (!FreeAvailable(currency)) return false;
            Balance balance = Get(currency);
            Credit(balance, FreeReward(currency));
            balance.freeDay = Day(now().UtcDateTime);
            Save();
            return true;
        }

        public bool BonusAvailable(Currency currency) =>
            !Full(currency) && BonusRemaining(currency) > 0 && BonusWait(currency) == TimeSpan.Zero;

        public bool ClaimBonus(Currency currency)
        {
            if (!BonusAvailable(currency)) return false;
            Balance balance = Get(currency);
            var time = now();
            int day = Day(time.UtcDateTime);
            if (balance.bonusDay != day) balance.bonusClaims = 0;
            balance.bonusDay = day;
            balance.bonusClaims++;
            balance.lastBonus = time.ToUnixTimeSeconds();
            Credit(balance, BonusReward(currency));
            Save();
            return true;
        }

        public bool ChestAvailable => state.chestDay < Day(now().LocalDateTime) &&
            (!Full(Currency.Gold) || !Full(Currency.Ticket));

        public bool HasReward(Currency currency, bool chestEnabled) =>
            FreeAvailable(currency) || BonusAvailable(currency) || (chestEnabled && ChestAvailable && !Full(currency));

        public bool ClaimChest()
        {
            if (!ChestAvailable) return false;
            Credit(state.gold, 100);
            Credit(state.ticket, 5);
            state.chestDay = Day(now().LocalDateTime);
            Save();
            return true;
        }

        public bool CanExchange(Currency target) => !Full(target) &&
            (target == Currency.Gold ? state.ticket.count > 0 : state.gold.count >= TicketPrice);

        public bool Exchange(Currency target)
        {
            if (!CanExchange(target)) return false;
            if (target == Currency.Gold)
            {
                state.ticket.count--;
                Credit(state.gold, TicketTradeIn);
            }
            else
            {
                state.gold.count -= TicketPrice;
                Credit(state.ticket, 1);
            }
            Save();
            return true;
        }

        public bool CanExpand(Currency currency) => state.gold.count >= ExpansionPrice &&
            Capacity(currency) <= int.MaxValue - (currency == Currency.Gold ? 100 : 1);

        public bool Expand(Currency currency)
        {
            if (!CanExpand(currency)) return false;
            state.gold.count -= ExpansionPrice;
            Get(currency).capacity += currency == Currency.Gold ? 100 : 1;
            Save();
            return true;
        }

        public bool SpendTicket(bool allowUnlimited)
        {
            if (allowUnlimited && UnlimitedTickets) return true;
            if (state.ticket.count <= 0) return false;
            state.ticket.count--;
            Save();
            return true;
        }

        public int ActiveTheme => state.activeTheme;
        public bool OwnsTheme(int theme) => theme == 0 || (state.ownedThemes & (1 << theme)) != 0;

        public const int ThemePrice = 1000;

        public bool SelectTheme(int theme)
        {
            if (!OwnsTheme(theme))
            {
                if (state.gold.count < ThemePrice) return false;
                state.gold.count -= ThemePrice;
                state.ownedThemes |= 1 << theme;
            }
            state.activeTheme = theme;
            Save();
            return true;
        }
    }
}
