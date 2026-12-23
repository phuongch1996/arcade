using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json.Linq;
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
using Firebase;
using Firebase.RemoteConfig;
#endif

namespace PocketArcade
{
    internal sealed class AdSettings
    {
        // Use the same template for local defaults and the Firebase Console import.
        private static Dictionary<string, object> defaults;
        internal static Dictionary<string, object> Defaults => defaults ??= ReadDefaults(
            Resources.Load<TextAsset>("AdMobRemoteConfig").text, Application.platform == RuntimePlatform.IPhonePlayer);

        internal static Dictionary<string, object> ReadDefaults(string json, bool ios)
        {
            // Remain compatible with existing PlayPouch master and capping overrides.
            var values = new Dictionary<string, object>
            {
                ["ads_enabled"] = true,
                ["rewarded_reset_capping_time"] = false
            };
            foreach (var entry in (JObject)JObject.Parse(json)["parameters"])
            {
                var parameter = entry.Value;
                var value = (string)parameter["defaultValue"]?["value"] ?? "";
                if (ios) value = (string)parameter["conditionalValues"]?["iOS"]?["value"] ?? value;
                values[entry.Key] = (string)parameter["valueType"] switch
                {
                    "BOOLEAN" => bool.Parse(value),
                    "NUMBER" => long.Parse(value, CultureInfo.InvariantCulture),
                    _ => value
                };
            }
            return values;
        }

        internal readonly string Banner, Collapse, Open, Interstitial, Break, Reward;
        internal readonly bool OnLaunch, OnResume, ResetAfterReward;
        internal readonly int LaunchCount, OpenDelay, OpenStart, CollapseDelay, CollapseStart;
        internal readonly int FirstInter, InterDelay, InterStart, RoundInterval, BreakAfter;

        internal AdSettings(Func<string, string> remote = null)
        {
            bool Flag(string k) => bool.TryParse(remote?.Invoke(k), out bool b) ? b : (bool)Defaults[k];
            int Number(string k, int min = 0) =>
                int.TryParse(remote?.Invoke(k), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                    ? Math.Max(min, n) : (int)(long)Defaults[k];

            // Editor, development and test builds never consume live ad units.
            string Unit(string key, string android, string ios)
            {
#if POCKET_ARCADE_LIVE_ADS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR && !DEVELOPMENT_BUILD
                string parameter = key == "collapse" ? "ads_collapse_id" : "ads_" + key + "_id_admob";
                string id = (remote?.Invoke(parameter) ?? (string)Defaults[parameter]).Trim();
                return System.Text.RegularExpressions.Regex.IsMatch(id, @"^ca-app-pub-[0-9]{16}/[0-9]{10}$") ? id : null;
#elif UNITY_IOS
                return "ca-app-pub-3940256099942544/" + ios;
#else
                return "ca-app-pub-3940256099942544/" + android;
#endif
            }

            LaunchCount = Number("ads_aoa_open_count", 1);
            OpenDelay = Number("ads_aoa_duration");
            OpenStart = Number("ads_aoa_start_level", 1);
            CollapseStart = Number("ads_collapse_start_level", 1);
            CollapseDelay = Number("ads_collapse_duration");
            FirstInter = Number("ads_inter_first_show");
            InterDelay = Number("ads_inter_duration");
            InterStart = Number("ads_inter_start_level", 1);
            RoundInterval = Number("ads_inter_level_range", 1);
            BreakAfter = Number("ads_inter_ad_break_time");
            ResetAfterReward = Flag("rewarded_reset_capping_time");
            if (!Flag("ads_enabled")) return;
            OnLaunch = Flag("ads_aoa_show");
            OnResume = Flag("ads_aoa_resume_game_show");
            if (Number("ads_aoa_type") == 1 && (OnLaunch || OnResume))
                Open = Unit("aoa", "9257395921", "5575463023");
            if (Number("ads_banner_type") == 1 && Flag("ads_banner_show"))
            {
                Banner = Unit(Number("ads_banner_admob_type") == 2 ? "banner" : "banner_fixed", "9214589741", "2435281174");
                if (Flag("ads_collapse_show")) Collapse = Unit("collapse", "9214589741", "2435281174");
            }
            if (Number("ads_inter_type") == 1)
            {
                if (Flag("ads_inter_shown_on_level_end")) Interstitial = Unit("inter", "1033173712", "4411468910");
                if (BreakAfter > 0) Break = Unit("inter_ad_break", "1033173712", "4411468910");
            }
            if (Number("ads_reward_type") == 1)
                Reward = Unit("reward", "5224354917", "1712485313");
        }

#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
        // Called from Unity's main thread. Retain working defaults even when offline or on first launch.
        internal static async Task RefreshAsync(Action<AdSettings> apply)
        {
            bool configured = false;
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                // The Firebase plist is optional for an offline iOS build.
                if (!System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "..", "GoogleService-Info.plist")))
                    return;
#endif
                var dependencies = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (dependencies != DependencyStatus.Available)
                {
                    Debug.LogWarning("Ad settings unavailable: " + dependencies);
                    return;
                }
                var config = FirebaseRemoteConfig.DefaultInstance;
                await config.SetDefaultsAsync(Defaults);
                await config.ActivateAsync();
                AdSettings Read() => new(key => config.GetValue(key).StringValue);
                apply(Read());
                configured = true;
                await config.FetchAsync(TimeSpan.FromHours(1));
                if (await config.ActivateAsync()) apply(Read());
            }
            catch (Exception e)
            {
                Debug.LogWarning("Using last available ad settings. " + e.GetType().Name);
            }
            finally
            {
                if (!configured) apply(new AdSettings());
            }
        }
#endif
    }
}
