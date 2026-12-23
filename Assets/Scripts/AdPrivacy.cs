using System;
using System.Threading;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace PocketArcade
{
    // Neither an unreachable consent service nor an unavailable ad may block offline play.
    internal sealed class AdPrivacy : IDisposable
    {
        private readonly SynchronizationContext unity = SynchronizationContext.Current;
        private bool disposed, updating, initializing, initialized, allowed;
#if !UNITY_EDITOR
        private bool formPending;
#endif
        private bool trackingPending;
        private double retryAt;
        internal bool InForm { get; private set; }
        internal bool Ready => !disposed && allowed && initialized && !InForm;
        internal bool HasOptions { get; private set; }

        private void OnMain(Action callback) => unity.Post(_ => { if (!disposed) callback(); }, null);

        internal void UpdateIfNeeded(double now)
        {
            if (disposed || updating || InForm || initializing || Ready || now < retryAt) return;
#if UNITY_EDITOR
            // The Unity Editor uses Google SDK placeholders. Device consent runs on mobile.
            Complete(null);
#else
            // The update can finish after the user has started playing. Only this
            // foreground Home tick is permitted to open a consent form.
            if (formPending)
            {
                formPending = false;
                InForm = true;
                try { ConsentForm.LoadAndShowConsentFormIfRequired(e => OnMain(() => Complete(e))); }
                catch (Exception e) { Failed(e); }
                return;
            }
            updating = true;
            try
            {
                ConsentInformation.Update(new ConsentRequestParameters(), error => OnMain(() =>
                {
                    updating = false;
                    if (error != null) Complete(error);
                    else formPending = true;
                }));
            }
            catch (Exception e) { Failed(e); }
#endif
        }

        internal void ShowOptions()
        {
            if (!HasOptions || InForm || disposed || updating) return;
            InForm = true;
            allowed = false;
            try { ConsentForm.ShowPrivacyOptionsForm(e => OnMain(() => Complete(e))); }
            catch (Exception e) { Failed(e); }
        }

        private void Complete(FormError error)
        {
            InForm = false;
            retryAt = Time.realtimeSinceStartupAsDouble + 30;
            try
            {
#if UNITY_EDITOR
                allowed = true;
#else
                HasOptions = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
                // UMP can retain a usable decision from a previous session, even after an error.
                allowed = ConsentInformation.CanRequestAds();
                if (error != null) Debug.LogWarning("Ad privacy update: " + error.Message);
#endif
                if (!allowed || initialized || initializing || trackingPending) return;
                RequestTrackingThenInitialize();
            }
            catch (Exception e) { Failed(e); }
        }

        private void RequestTrackingThenInitialize()
        {
#if UNITY_IOS && !UNITY_EDITOR
            trackingPending = true;
            IosTrackingAuthorization.Request(status => OnMain(() =>
            {
                trackingPending = false;
                InitializeAds();
            }));
#else
            InitializeAds();
#endif
        }

        private void InitializeAds()
        {
            if (disposed || initialized || initializing) return;
            initializing = true;
            MobileAds.SetiOSAppPauseOnBackground(true);
            MobileAds.Initialize(status => OnMain(() =>
            {
                initializing = false;
                initialized = status != null;
            }));
        }

        private void Failed(Exception error)
        {
            InForm = allowed = updating = initializing = false;
            retryAt = Time.realtimeSinceStartupAsDouble + 30;
            Debug.LogWarning("Ads unavailable: " + error.GetType().Name);
        }

        public void Dispose() => disposed = true;
    }
}
