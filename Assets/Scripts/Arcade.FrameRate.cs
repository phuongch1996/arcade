using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const int TargetFps = 60;

        private void ApplyFrameRate()
        {
            Application.targetFrameRate = TargetFps;
#if UNITY_ANDROID && !UNITY_EDITOR
            lastDisplayRate = Screen.currentResolution.refreshRateRatio.value;
            AndroidApplication.InvokeOnUIThread(PreferCompatibleDisplay);
#endif
        }

        // Unity rounds down when the target isn't a divisor of the display rate.
        // Include fractional timings such as 59.94 and 119.88 Hz.
        private static bool FitsTarget(double hz) =>
            hz >= TargetFps - .5 && Math.Abs(hz - Math.Round(hz / TargetFps) * TargetFps) < .5;

        // Zero leaves the window's mode untouched. The rates must be for the current resolution.
        private static float PreferredRate(float current, float[] rates, int api)
        {
            if (FitsTarget(current)) return 0;
            float best = 0;
            foreach (float hz in rates)
                if (FitsTarget(hz) && (best == 0 || hz < best)) best = hz;

            // From Android 14 the window may request a rate outside the advertised list.
            return best == 0 && api >= 34 ? TargetFps : best;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private double lastDisplayRate;

        private void CheckDisplayRate()
        {
            double hz = Screen.currentResolution.refreshRateRatio.value;
            if (Math.Abs(hz - lastDisplayRate) > .5 || Application.targetFrameRate != TargetFps)
                ApplyFrameRate();
        }

        private static void PreferCompatibleDisplay()
        {
            try
            {
                var activity = AndroidApplication.currentActivity;
                if (activity == null) return;
                using var window = activity.Call<AndroidJavaObject>("getWindow");
                using var view = window.Call<AndroidJavaObject>("getDecorView");
                using var display = view.Call<AndroidJavaObject>("getDisplay");
                if (display == null) return;
                using var current = display.Call<AndroidJavaObject>("getMode");
                float hz = current.Call<float>("getRefreshRate");
                if (FitsTarget(hz)) return;

                int width = current.Call<int>("getPhysicalWidth");
                int height = current.Call<int>("getPhysicalHeight");
                var modes = display.Call<AndroidJavaObject[]>("getSupportedModes");
                var rates = new float[modes.Length];
                try
                {
                    for (int i = 0; i < modes.Length; i++)
                    {
                        var mode = modes[i];
                        if (mode.Call<int>("getPhysicalWidth") == width && mode.Call<int>("getPhysicalHeight") == height)
                            rates[i] = mode.Call<float>("getRefreshRate");
                    }
                }
                finally
                {
                    foreach (var mode in modes) mode?.Dispose();
                }

                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                float rate = PreferredRate(hz, rates, version.GetStatic<int>("SDK_INT"));
                if (rate == 0) return;
                using var attributes = window.Call<AndroidJavaObject>("getAttributes");
                if (attributes.Get<int>("preferredDisplayModeId") == 0 && attributes.Get<float>("preferredRefreshRate") == rate)
                    return;
                attributes.Set("preferredDisplayModeId", 0);
                attributes.Set("preferredRefreshRate", rate);
                window.Call("setAttributes", attributes);
            }
            catch (AndroidJavaException error)
            {
                Debug.LogWarning("Android display preference unavailable. Keeping 60 FPS target. " + error.Message);
            }
        }
#endif
    }
}
