using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const string AdRoundsKey = "arcade.ads.completed";
        private const string AdLaunchesKey = "arcade.ads.launches";
        private AdSettings adRules;
        private AdSchedule adSchedule;
        private AdPrivacy privacy;
        private IAdFormats formats;
        private AdMobRewardAd warmReward;
        private RectTransform breakOverlay;
        private Text breakCounter;
        private int breakSeconds;
        private double breakDeadline, sessionStart, warmRewardDeadline, nextWarmReward;
        private bool presentAd, adBackground, canReopen, adInputLocked, previousAudioPause;
        private bool bannerVisible, collapseRequested, collapseShown;
        private bool adConfigReady = true;
        private double NowInSession => Time.realtimeSinceStartupAsDouble - sessionStart;
        private bool AdBlocking => presentAd || privacy?.InForm == true || launchCover != null;
        private bool AllowsReward => adRules.Reward != null;

        private void StartAdvertising()
        {
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
            sessionStart = Time.realtimeSinceStartupAsDouble;
            int launch = PlayerPrefs.GetInt(AdLaunchesKey, 0) + 1;
            PlayerPrefs.SetInt(AdLaunchesKey, launch);
            PlayerPrefs.Save();
            adSchedule = new AdSchedule(launch, PlayerPrefs.GetInt(AdRoundsKey, 0));
            privacy = new AdPrivacy();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            adConfigReady = false;
            _ = AdSettings.RefreshAsync(ApplyAdRules);
#endif
            privacy.UpdateIfNeeded(Time.realtimeSinceStartupAsDouble);
#endif
        }

        private void ApplyAdRules(AdSettings rules)
        {
            if (this == null || adSchedule == null) return;
            if (adRules.Reward != rules.Reward)
            {
                DropWarmReward();
                cancelAdLoad?.Invoke();
            }
            adRules = rules;
            adConfigReady = true;
            ConfigureFormats();
        }

        private void ConfigureFormats()
        {
            formats?.Configure(adRules.Banner, adRules.Collapse, adRules.Open, adRules.Interstitial, adRules.Break);
        }

        private void StopAdvertising()
        {
            adSchedule = null;
            privacy?.Dispose();
            privacy = null;
            ResetFormats();
            SetAdInputLock(false);
        }

        private void ResetFormats()
        {
            formats?.Dispose();
            formats = null;
            DropWarmReward();
            bannerVisible = collapseShown = false;
        }

        private void RemoveAutomaticAds()
        {
            canReopen = collapseRequested = bannerVisible = collapseShown = false;
            if (breakCounter != null) ClearBreakCountdown();
            formats?.Dispose();
            formats = null;
        }

        private void DropWarmReward()
        {
            warmReward?.Dispose();
            warmReward = null;
        }

        private void PrepareReward(double now)
        {
            if (adRules.Reward == null || rewardAd != null || now < nextWarmReward) return;
            if (warmReward != null && now < warmRewardDeadline) return;
            DropWarmReward();
            var candidate = warmReward = new AdMobRewardAd(adRules.Reward);
            warmRewardDeadline = now + 25;
            candidate.Load(success =>
            {
                if (warmReward != candidate) return;
                if (success) warmRewardDeadline = Time.realtimeSinceStartupAsDouble + 3300;
                else
                {
                    DropWarmReward();
                    nextWarmReward = Time.realtimeSinceStartupAsDouble + 30;
                }
            });
        }

        private IRewardAd TakeReward()
        {
#if UNITY_EDITOR
            if (testRewardAd != null) return testRewardAd();
#endif
            if (!adConfigReady || privacy?.Ready != true || !AllowsReward || presentAd || adBackground) return null;
            if (Time.realtimeSinceStartupAsDouble >= warmRewardDeadline) DropWarmReward();
            var request = warmReward ?? new AdMobRewardAd(adRules.Reward);
            warmReward = null;
            return request;
        }

        private void SetAdInputLock(bool locked)
        {
            if (locked == adInputLocked) return;
            adInputLocked = locked;
            if (canvas != null) canvas.GetComponent<GraphicRaycaster>().enabled = !locked;
            if (locked)
            {
                previousAudioPause = AudioListener.pause;
                PauseRhythm();
                AudioListener.pause = true;
                playInput?.Cancel();
            }
            else
            {
                AudioListener.pause = previousAudioPause;
                if (adSchedule != null) ResumeRhythm();
            }
        }

        private void AdPauseChanged(bool paused)
        {
            if (adSchedule == null) return;
            if (paused)
            {
                adBackground = true;
                canReopen = !wallet.NoAds && offers == null && !AdBlocking && rewardAd == null && settings == null && shop == null && gameOverlay == null;
                cancelAdLoad?.Invoke();
                if (breakCounter != null) ClearBreakCountdown();
                return;
            }
            if (!adBackground) return;
            adBackground = false;
            if (canReopen && adSchedule.CanOpen(adRules, NowInSession, true)) Present(AdSlot.Open);
            canReopen = false;
        }

        private bool Present(AdSlot slot)
        {
            if (wallet.NoAds || offers != null || formats == null || rewardAd != null || presentAd || adBackground || privacy?.InForm == true ||
                !formats.Ready(slot)) return false;
            presentAd = true;
            SetAdInputLock(true);
            bool started = formats.TryShow(slot, closed =>
            {
                if (!presentAd) return;
                presentAd = false;
                if (closed) adSchedule?.Closed(slot, NowInSession, gameplayTime);
                SetAdInputLock(false);
            });
            if (!started)
            {
                presentAd = false;
                SetAdInputLock(false);
            }
            return started;
        }

        private void UpdateAdvertising()
        {
            if (privacy == null || adBackground) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (!inGame && !presentAd && offers == null && settings == null && shop == null) privacy.UpdateIfNeeded(now);
            SetAdInputLock(presentAd || privacy.InForm);
            if (presentAd || privacy.InForm) return;
            if (adConfigReady && privacy.Ready && Application.internetReachability != NetworkReachability.NotReachable)
            {
                PrepareReward(now);
                if (wallet.NoAds) return;
                if (formats == null)
                {
                    formats = new AdMobFormats();
                    ConfigureFormats();
                }
                formats.Tick();
            }
            if (launchCover != null) return;
            UpdateBanner();
            CheckBreakCountdown(now);
        }

        private void UpdateBanner()
        {
            if (formats == null) return;
            bool visible = !wallet.NoAds && offers == null && adRules.Banner != null && settings == null && shop == null && !presentAd;
            bool canExpand = visible && (!inGame || level == null) && gameOverlay == null;
            bool expand = collapseRequested && canExpand && adSchedule.CanCollapse(adRules, NowInSession);
            collapseRequested = false;
            if (expand)
            {
                formats.ShowBanner(true);
                adSchedule.Collapsed(NowInSession);
                collapseShown = true;
            }
            else if (!visible && bannerVisible)
            {
                formats.HideBanner();
                collapseShown = false;
            }
            else if (visible && (!bannerVisible || (collapseShown && !canExpand)))
            {
                formats.ShowBanner(false);
                collapseShown = false;
            }
            bannerVisible = visible;
        }

        private void OnRoundAdBoundary()
        {
            if (adSchedule == null || !adSchedule.CompleteRound()) return;
            PlayerPrefs.SetInt(AdRoundsKey, adSchedule.Round);
            PlayerPrefs.Save();
            if (adSchedule.CanInter(adRules, NowInSession, false)) Present(AdSlot.Interstitial);
        }

        // Elapsed play makes a break eligible. Only the user's pause opens the countdown.
        private void OfferAdBreak(RectTransform panel)
        {
            if (wallet.NoAds || ended || formats == null || !formats.Ready(AdSlot.Break) ||
                !adSchedule.CanInter(adRules, NowInSession, true, gameplayTime)) return;
            breakDeadline = Time.realtimeSinceStartupAsDouble + 3;
            breakOverlay = gameOverlay;
            breakSeconds = 3;
            breakCounter = Label(panel, "Ad break in 3 s", 24, 40, Gold);
            breakCounter.fontStyle = FontStyle.Bold;
        }

        private void CheckBreakCountdown(double now)
        {
            if (breakCounter == null || breakOverlay != gameOverlay) return;
            int seconds = Mathf.CeilToInt((float)(breakDeadline - now));
            if (seconds > 0)
            {
                if (seconds != breakSeconds) breakCounter.text = "Ad break in " + seconds + " s";
                breakSeconds = seconds;
                return;
            }
            ClearBreakCountdown();
            if (!ended && gameOverlay != null && adSchedule.CanInter(adRules, NowInSession, true, gameplayTime))
                Present(AdSlot.Break);
        }

        private void ClearBreakCountdown()
        {
            breakCounter.gameObject.SetActive(false);
            Destroy(breakCounter.gameObject);
            breakCounter = null;
            breakOverlay = null;
        }

        private void OpenAdPrivacy()
        {
            if (privacy == null || privacy.InForm || presentAd || rewardAd != null) return;
            ResetFormats();
            privacy.ShowOptions();
        }
    }
}
