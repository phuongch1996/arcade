using System;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const string VibrationKey = "arcade.vibration";
        private RectTransform settings;
        private bool VibrationOn => PlayerPrefs.GetInt(VibrationKey, 1) != 0;

        private void OpenSettings()
        {
            if (settings != null || shop != null) return;
            var pageInput = page.GetComponent<CanvasGroup>();
            if (pageInput == null) pageInput = page.gameObject.AddComponent<CanvasGroup>();
            pageInput.interactable = pageInput.blocksRaycasts = false;

            settings = Element("Settings overlay", page);
            settings.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            settings.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            settings.gameObject.AddComponent<Image>().color = new Color32(12, 18, 31, 218);
            Stretch(settings);

            var panel = Stack(settings, new RectOffset(22, 22, 20, 22), 12);
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .55f);
            panel.sizeDelta = new Vector2(540, 0);
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            StyleFrame(panel.gameObject.AddComponent<Image>(), PageColor);
            var heading = Row(panel, 62);
            heading.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var title = Label(heading, "Settings", 40, -1, Ink, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            Size(title.rectTransform, 0, -1);
            title.GetComponent<LayoutElement>().flexibleWidth = 1;
            var close = Button(heading, "", CloseSettings, AmberTheme, icon: "UI/cross_48");
            close.name = "Close settings";
            Size((RectTransform)close.transform, 62, -1);

            AddSettingToggle(panel, "Sound", () => SoundOn, SetSound);
            AddSettingToggle(panel, "Music", () => MusicOn, SetMusic);
            AddSettingToggle(panel, "Vibration", () => VibrationOn, enabled =>
            {
                SaveSetting(VibrationKey, enabled);
                if (enabled) PlayVibration();
            });
#if UNITY_IOS
            restoreButton = Button(Row(panel, 66), "Restore Purchases", RestorePurchases, GrapeTheme, 25, icon: "UI/redo_48");
            restoreFeedback = Label(panel, "", 20, 46, Muted);
            RefreshRestoreControls();
#endif
            EventSystem.current?.SetSelectedGameObject(close.gameObject);
        }

        private void CloseSettings()
        {
            settings.gameObject.SetActive(false);
            Destroy(settings.gameObject);
            settings = null;
            var pageInput = page.GetComponent<CanvasGroup>();
            pageInput.interactable = pageInput.blocksRaycasts = true;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void AddSettingToggle(RectTransform panel, string name, Func<bool> enabled, Action<bool> set)
        {
            var row = Row(panel, 66);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var label = Label(row, name, 29, -1, Ink, TextAnchor.MiddleLeft);
            label.fontStyle = FontStyle.Bold;
            Size(label.rectTransform, 0, -1);
            label.GetComponent<LayoutElement>().flexibleWidth = 1;

            var button = Button(row, "On", null, LimeTheme, 24, icon: "UI/checkbox_on_48");
            button.name = name + " toggle";
            Size((RectTransform)button.transform, 156, -1);
            var text = button.GetComponentInChildren<Text>();
            void Refresh()
            {
                bool value = enabled();
                text.text = value ? "On" : "Off";
                ApplyGloss((Image)button.targetGraphic, value ? LimeTheme : SkyTheme);
                SetButtonIcon(button, value ? "UI/checkbox_on_48" : "UI/checkbox_off_l_48");
            }

            button.onClick.AddListener(() =>
            {
                set(!enabled());
                PlayGameSound("click", .35f);
                Refresh();
            });
            Refresh();
        }

        private static void SaveSetting(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void PlayVibration()
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            if (VibrationOn) Handheld.Vibrate();
#endif
        }

#if UNITY_IOS
        private Button restoreButton;
        private Text restoreFeedback;
        private bool restoreInProgress;
        private string restoreMessage = "";

        private void RefreshRestoreControls()
        {
            if (settings == null) return;
            restoreButton.interactable = !restoreInProgress;
            restoreFeedback.text = restoreMessage;
        }

        private void RestorePurchases()
        {
            if (restoreInProgress) return;
#if UNITY_EDITOR
            restoreMessage = "Available in the iOS app.";
#else
            restoreInProgress = true;
            restoreMessage = "Checking the App Store…";
            restoreResult = RestoreResult.Pending;
            PocketArcadeRestorePurchases(OnRestorePurchases);
#endif
            RefreshRestoreControls();
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        private enum RestoreResult { Pending = -2, Failed = -1, NoPurchases = 0, Synced = 1, Cancelled = 2 }
        private static volatile RestoreResult restoreResult;
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void RestoreCallback(int result);

        [DllImport("__Internal", CallingConvention = CallingConvention.Cdecl)]
        private static extern void PocketArcadeRestorePurchases(RestoreCallback callback);

        [AOT.MonoPInvokeCallback(typeof(RestoreCallback))]
        private static void OnRestorePurchases(int result) => restoreResult = (RestoreResult)result;

        private void PollRestorePurchases()
        {
            if (!restoreInProgress || restoreResult == RestoreResult.Pending) return;
            restoreInProgress = false;
            restoreMessage = restoreResult switch
            {
                RestoreResult.NoPurchases => "No purchases to restore.",
                RestoreResult.Synced => "App Store purchases synced.",
                RestoreResult.Cancelled => "Restore cancelled.",
                _ => "Could not check purchases. Try again."
            };
            RefreshRestoreControls();
        }
#endif
    }
}
