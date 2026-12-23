using System;
using System.Collections;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private enum AdOutcome { Granted, Skipped, Unavailable, Cancelled }
        private IRewardAd rewardAd;
        private Action cancelAdLoad;
#if UNITY_EDITOR
        internal Func<IRewardAd> testRewardAd;
#endif

        // Skins, double Gold and the daily chest share one opt-in flow. Closing an ad never grants a reward.
        private void WatchRewardAd(Action grant, Action<AdOutcome> finished)
        {
            if (rewardAd != null) return;
            var request = rewardAd = TakeReward();
            if (request == null) { finished(AdOutcome.Unavailable); return; }
            bool showing = false, earned = false;
            cancelAdLoad = () => FinishAd(AdOutcome.Cancelled);
            StartCoroutine(WaitForRewardAd(request, () => FinishAd(AdOutcome.Unavailable)));
            request.Load(ready =>
            {
                if (rewardAd != request || showing) return;
                if (!ready) { FinishAd(AdOutcome.Unavailable); return; }
                cancelAdLoad = null;
                showing = true;
                if (adSchedule != null)
                {
                    presentAd = true;
                    SetAdInputLock(true);
                }
                request.Show(Grant, closed => FinishAd(closed ? AdOutcome.Skipped : AdOutcome.Unavailable));
            });

            void Grant()
            {
                if (rewardAd != request || !showing || earned) return;
                earned = true;
                grant();
            }

            void FinishAd(AdOutcome outcome)
            {
                if (rewardAd != request) return;
                if (showing && adSchedule != null)
                {
                    presentAd = false;
                    SetAdInputLock(false);
                    if (outcome != AdOutcome.Unavailable) adSchedule.RewardClosed(adRules, NowInSession);
                }
                ReleaseRewardAd();
                finished(earned ? AdOutcome.Granted : outcome);
            }
        }

        private IEnumerator WaitForRewardAd(IRewardAd request, Action timedOut)
        {
            yield return new WaitForSecondsRealtime(20f);
            if (rewardAd == request && cancelAdLoad != null) timedOut();
        }

        private void ReleaseRewardAd()
        {
            var request = rewardAd;
            rewardAd = null;
            cancelAdLoad = null;
            request?.Dispose();
        }
    }

    // A single-use, optionally preloaded reward. SDK events may arrive off the Unity thread.
    internal interface IRewardAd : IDisposable
    {
        void Load(Action<bool> ready);
        void Show(Action earned, Action<bool> closed);
    }

    internal sealed class AdMobRewardAd : IRewardAd
    {
        private readonly string unit;
        private RewardedAd ad;
        private bool disposed, loading;
        private Action<bool> onReady;
        internal AdMobRewardAd(string unit) => this.unit = unit;

        public void Load(Action<bool> ready)
        {
            if (disposed || string.IsNullOrEmpty(unit) || Application.internetReachability == NetworkReachability.NotReachable)
            {
                ready(false);
                return;
            }
            if (ad != null) { ready(ad.CanShowAd()); return; }
            // When the player taps during preload, transfer completion to that explicit request.
            onReady = ready;
            if (loading) return;
            loading = true;
            Request();
        }

        private void Request()
        {
            if (disposed) return;
            try
            {
                RewardedAd.Load(unit, new AdRequest(), (loaded, error) =>
                    MobileAdsEventExecutor.ExecuteInUpdate(() => Loaded(loaded, error == null)));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not load rewarded ad. " + e.Message);
                Loaded(null, false);
            }
        }

        private void Loaded(RewardedAd loaded, bool success)
        {
            if (disposed) { loaded?.Destroy(); return; }
            ad = loaded;
            loading = false;
            var ready = onReady;
            onReady = null;
            ready?.Invoke(success && ad != null && ad.CanShowAd());
        }

        public void Show(Action earned, Action<bool> closed)
        {
            if (disposed || ad == null || !ad.CanShowAd()) { closed(false); return; }
            ad.OnAdFullScreenContentClosed += () =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => { if (!disposed) closed(true); });
            ad.OnAdFullScreenContentFailed += _ =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => { if (!disposed) closed(false); });
            try
            {
                ad.Show(_ => MobileAdsEventExecutor.ExecuteInUpdate(() => { if (!disposed) earned(); }));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not show rewarded ad. " + e.Message);
                closed(false);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            onReady = null;
            ad?.Destroy();
            ad = null;
        }
    }
}
