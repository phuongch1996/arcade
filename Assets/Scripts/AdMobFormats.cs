using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;
using DeviceScreen = UnityEngine.Device.Screen;

namespace PocketArcade
{
    internal enum AdSlot { Open, Interstitial, Break }

    internal interface IAdFormats : IDisposable
    {
        void Configure(string bannerId, string collapsibleId, string openId, string interId, string breakId);
        void Tick();
        bool Ready(AdSlot slot);
        bool TryShow(AdSlot slot, Action<bool> finished);
        void ShowBanner(bool collapsible);
        void HideBanner();
        int BannerHeightPixels { get; }
    }

    // Called on the Unity thread after consent and MobileAds.Initialize.
    internal sealed class AdMobFormats : IAdFormats
    {
        private static double Now => Time.realtimeSinceStartupAsDouble;
        private const double LoadTimeout = 45;
        private bool disposed;
        private Action<bool> finishPresentation;

        private sealed class Retry
        {
            public double At;
            private int failures;

            public void Reset() { failures = 0; At = 0; }
            public void Delay() { At = Now + (1 << Math.Min(++failures, 6)); }
        }

        // Each placement owns its own single-use ad, even if two placements share an ID.
        private sealed class FullScreen
        {
            public string Id;
            public int Generation;
            public double Expires;
            public readonly Retry Retry = new();
            public AppOpenAd Open;
            public InterstitialAd Inter;
            public bool HasAd => Open != null || Inter != null;
            public bool Ready => Now < Expires && (Open?.CanShowAd() ?? Inter?.CanShowAd() ?? false);

            public void ChangeId(string id)
            {
                if (id == Id) return;
                Id = id;
                Generation++;
                Clear();
                Retry.Reset();
            }

            public void Clear()
            {
                var open = Open;
                var inter = Inter;
                Open = null;
                Inter = null;
                DestroyAd(open, inter);
            }
        }

        private readonly FullScreen[] slots = { new(), new(), new() };

        public void Configure(string bannerId, string collapsibleId, string openId, string interId, string breakId)
        {
            if (disposed) return;
            slots[(int)AdSlot.Open].ChangeId(openId);
            slots[(int)AdSlot.Interstitial].ChangeId(interId);
            slots[(int)AdSlot.Break].ChangeId(breakId);
            bool wasCollapsed = collapse;
            string previous = BannerId;
            regularId = bannerId;
            collapseId = collapsibleId;
            if (string.IsNullOrEmpty(collapseId)) collapse = false;
            if (previous != BannerId || wasCollapsed != collapse) ClearBanner();
        }

        public void Tick()
        {
            if (disposed || finishPresentation != null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                var cache = slots[i];
                if (string.IsNullOrEmpty(cache.Id)) continue;
                if (cache.HasAd)
                {
                    if (cache.Ready) continue;
                    cache.Clear();
                }
                if (Now >= cache.Retry.At) Load(cache, i == (int)AdSlot.Open);
            }
            UpdateBanner();
        }

        private static void DestroyAd(AppOpenAd open, InterstitialAd inter)
        {
            try { open?.Destroy(); inter?.Destroy(); }
            catch (Exception e) { Debug.LogWarning("AdMob fullscreen cleanup: " + e.Message); }
        }

        private static void Load(FullScreen cache, bool isOpen)
        {
            int generation = ++cache.Generation;
            cache.Retry.At = Now + LoadTimeout;
            void Loaded(AppOpenAd open, InterstitialAd inter, LoadAdError error)
            {
                if (cache.Generation != generation)
                {
                    DestroyAd(open, inter);
                    return;
                }
                if (error != null || !(open?.CanShowAd() ?? inter?.CanShowAd() ?? false))
                {
                    DestroyAd(open, inter);
                    cache.Retry.Delay();
                    return;
                }
                cache.Open = open;
                cache.Inter = inter;
                cache.Expires = Now + (isOpen ? 14400 : 3600);
                cache.Retry.Reset();
            }

            try
            {
                if (isOpen)
                    AppOpenAd.Load(cache.Id, new AdRequest(), (ad, error) =>
                        MobileAdsEventExecutor.ExecuteInUpdate(() => Loaded(ad, null, error)));
                else
                    InterstitialAd.Load(cache.Id, new AdRequest(), (ad, error) =>
                        MobileAdsEventExecutor.ExecuteInUpdate(() => Loaded(null, ad, error)));
            }
            catch (Exception e)
            {
                cache.Retry.Delay();
                Debug.LogWarning("AdMob fullscreen load: " + e.Message);
            }
        }

        public bool Ready(AdSlot slot) =>
            !disposed && finishPresentation == null && slots[(int)slot].Ready;

        public bool TryShow(AdSlot slot, Action<bool> finished)
        {
            if (!Ready(slot)) return false;
            var cache = slots[(int)slot];
            var open = cache.Open;
            var inter = cache.Inter;
            cache.Open = null;
            cache.Inter = null;
            bool done = false;

            // A configuration refresh cannot destroy an on-screen ad or reassign its callbacks.
            void Complete(bool closed)
            {
                if (done) return;
                done = true;
                finishPresentation = null;
                DestroyAd(open, inter);
                if (!closed) cache.Retry.Delay();
                finished?.Invoke(closed);
            }
            void Closed() => MobileAdsEventExecutor.ExecuteInUpdate(() => Complete(true));
            void Failed(AdError error) => MobileAdsEventExecutor.ExecuteInUpdate(() => Complete(false));
            finishPresentation = Complete;
            try
            {
                if (open != null)
                {
                    open.OnAdFullScreenContentClosed += Closed;
                    open.OnAdFullScreenContentFailed += Failed;
                    open.Show();
                }
                else
                {
                    inter.OnAdFullScreenContentClosed += Closed;
                    inter.OnAdFullScreenContentFailed += Failed;
                    inter.Show();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("AdMob fullscreen show: " + e.Message);
                Failed(null);
            }
            return true;
        }

        private string regularId, collapseId;
        private bool bannerWanted, collapse;
        private string BannerId => collapse ? collapseId : regularId;
        private BannerView banner;
        private readonly Retry bannerRetry = new();
        private (int width, int height, int safeWidth) bannerSize;
        private double bannerDeadline;
        public int BannerHeightPixels { get; private set; }

        public void ShowBanner(bool collapsible)
        {
            if (disposed) return;
            bannerWanted = true;
            bool next = collapsible && !string.IsNullOrEmpty(collapseId);
            if (next || collapse != next) ClearBanner();
            collapse = next;
            UpdateBanner();
        }

        public void HideBanner()
        {
            bannerWanted = false;
            ClearBanner();
        }

        private void ClearBanner(bool failed = false)
        {
            var old = banner;
            banner = null;
            BannerHeightPixels = 0;
            if (failed)
            {
                // A retry should not expand over the middle of a game.
                if (!string.IsNullOrEmpty(regularId)) collapse = false;
                bannerRetry.Delay();
            }
            else bannerRetry.Reset();
            try { old?.Destroy(); }
            catch (Exception e) { Debug.LogWarning("AdMob banner cleanup: " + e.Message); }
        }

        private void UpdateBanner()
        {
            if (!bannerWanted || string.IsNullOrEmpty(BannerId)) return;
            var size = (DeviceScreen.width, DeviceScreen.height, Mathf.RoundToInt(DeviceScreen.safeArea.width));
            if (banner != null)
            {
                if (size != bannerSize)
                {
                    ClearBanner();
                    if (!string.IsNullOrEmpty(regularId)) collapse = false;
                }
                else if (Now >= bannerDeadline) ClearBanner(failed: true);
                else return;
            }
            if (Now < bannerRetry.At) return;

            try
            {
                int width = MobileAds.Utils.GetDeviceSafeWidth();
                var adSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(
                    width > 0 ? width : AdSize.FullWidth);
                var view = banner = new BannerView(BannerId, adSize, AdPosition.Bottom);
                bannerSize = size;
                bannerDeadline = Now + LoadTimeout;
                BannerHeightPixels = Mathf.CeilToInt(50 * MobileAds.Utils.GetDeviceScale());
                view.OnBannerAdLoaded += () => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (banner != view) return;
                    bannerRetry.Reset();
                    bannerDeadline = double.PositiveInfinity;
                    try
                    {
                        int height = Mathf.CeilToInt(view.GetHeightInPixels());
                        if (height > 0) BannerHeightPixels = height;
                    }
                    catch (Exception e) { Debug.LogWarning("AdMob banner height: " + e.Message); }
                });
                view.OnBannerAdLoadFailed += _ => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (banner == view) ClearBanner(failed: true);
                });
                var request = new AdRequest();
                if (collapse) request.Extras.Add("collapsible", "bottom");
                view.LoadAd(request);
            }
            catch (Exception e)
            {
                ClearBanner(failed: true);
                Debug.LogWarning("AdMob banner load: " + e.Message);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            HideBanner();
            foreach (var slot in slots) slot.ChangeId(null);
            finishPresentation?.Invoke(false);
        }
    }
}
