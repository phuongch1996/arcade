#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Notifications;
using UnityEngine;

internal sealed class PlayPouchReminders : MonoBehaviour
{
    private const string StateKey = "playpouch_reminders_v1";
    private const string PermissionAskedKey = "playpouch_reminders_permission_asked";
    private const int FirstNotificationId = 90000;

#if UNITY_ANDROID
    private const int PlanningDays = 60;
#else
    private const int PlanningDays = 31;
#endif

    private PocketArcade.Arcade game;
    private PlayPouchReminderPlan.State state;
    private PlayPouchReminderPlan.Message[] messages;
    private long lastPlanMinute = -1;
    private bool ready;
    private bool paused;

    private IEnumerator Start()
    {
        game = GetComponent<PocketArcade.Arcade>();
        state = JsonUtility.FromJson<PlayPouchReminderPlan.State>(PlayerPrefs.GetString(StateKey))
            ?? new PlayPouchReminderPlan.State();
        var asset = Resources.Load<TextAsset>("PlayPouchReminders");
        messages = asset == null ? null : JsonUtility.FromJson<PlayPouchReminderPlan.Catalog>(asset.text)?.messages;
        if (messages == null || messages.Length != PlayPouchReminderPlan.MessageCount)
        {
            Debug.LogError("PlayPouch needs all 90 reminder messages.");
            yield break;
        }

        var options = NotificationCenterArgs.Default;
        options.AndroidChannelId = "playpouch_reminders";
        options.AndroidChannelName = "PlayPouch";
        options.AndroidChannelDescription = "Daily mini-game reminders";
        NotificationCenter.Initialize(options);
        while (!game.CanAskReminderPermission || !Application.isFocused)
            yield return null;
        if (!CanPostNotifications() && !PlayerPrefs.HasKey(PermissionAskedKey))
        {
            yield return NotificationCenter.RequestPermission();
            PlayerPrefs.SetInt(PermissionAskedKey, 1);
        }

        ready = true;
        RefreshPlan(DateTime.Now);

        var poll = new WaitForSecondsRealtime(1);
        while (true)
        {
            yield return poll;
            if (paused || !Application.isFocused)
                continue;

            var now = DateTime.Now;
            if (game.ReminderPlayActive && PlayPouchReminderPlan.RecordPlay(state, now))
                lastPlanMinute = -1;
            if (lastPlanMinute != now.Ticks / TimeSpan.TicksPerMinute)
                RefreshPlan(now);
        }
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (paused == isPaused)
            return;

        paused = isPaused;
        if (!ready)
            return;

        if (!paused)
            TimeZoneInfo.ClearCachedData();
        RefreshPlan(DateTime.Now);
    }

    private void OnApplicationQuit()
    {
        if (ready)
            RefreshPlan(DateTime.Now);
    }

    private void RefreshPlan(DateTime now)
    {
        lastPlanMinute = now.Ticks / TimeSpan.TicksPerMinute;
        PlayPouchReminderPlan.RemoveElapsed(state, now);
        var timeZone = TimeZoneInfo.Local;
        var plan = CanPostNotifications()
            ? PlayPouchReminderPlan.Build(state, now, timeZone, PlanningDays)
            : new List<long>();
        bool zoneChanged = state.timeZone != timeZone.Id;

        // Positions in the pending queue correspond to positions in the message rotation.
        for (int i = 0; i < state.pending.Count; i++)
        {
            if (zoneChanged || i >= plan.Count || state.pending[i] != plan[i])
                NotificationCenter.CancelScheduledNotification(NotificationId(state.pending[i]));
        }

        for (int i = 0; i < plan.Count; i++)
        {
            if (!zoneChanged && i < state.pending.Count && state.pending[i] == plan[i])
                continue;

            var message = messages[PlayPouchReminderPlan.MessageIndex(state.nextMessage, i)];
            var notification = new Notification
            {
                Identifier = NotificationId(plan[i]),
                Title = message.title,
                Text = message.body,
                ShowInForeground = true
            };
            NotificationCenter.ScheduleNotification(notification,
                new NotificationDateTimeSchedule(new DateTime(plan[i], DateTimeKind.Local)));
        }

        state.pending = plan;
        state.timeZone = timeZone.Id;
        PlayerPrefs.SetString(StateKey, JsonUtility.ToJson(state));
        PlayerPrefs.Save();
    }

    private static bool CanPostNotifications()
    {
#if UNITY_ANDROID
        return Unity.Notifications.Android.AndroidNotificationCenter.UserPermissionToPost
            == Unity.Notifications.Android.PermissionStatus.Allowed;
#else
        var authorization = Unity.Notifications.iOS.iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus;
        return authorization == Unity.Notifications.iOS.AuthorizationStatus.Authorized ||
               authorization == Unity.Notifications.iOS.AuthorizationStatus.Provisional;
#endif
    }

    private static int NotificationId(long ticks) => FirstNotificationId + (int)(ticks / TimeSpan.TicksPerHour);
}
#endif
