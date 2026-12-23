using System;

namespace PocketArcade
{
    // A round is one completed game across the collection. Difficulty indices aren't level numbers.
    internal sealed class AdSchedule
    {
        private readonly int launch;
        internal int Round { get; private set; }
        private double openAt = double.NegativeInfinity, interAt = double.NegativeInfinity;
        private double lastFullScreen = double.NegativeInfinity, lastCollapse = double.NegativeInfinity;
        private double lastBreak;
        private bool counted;

        internal AdSchedule(int launch, int completed)
        {
            this.launch = Math.Max(1, launch);
            Round = Math.Max(0, completed) + 1;
        }

        internal void BeginRound()
        {
            if (counted) Round++;
            counted = false;
            lastBreak = 0;
        }

        internal bool CompleteRound()
        {
            if (counted) return false;
            counted = true;
            return true;
        }

        internal bool CanOpen(AdSettings rules, double now, bool resume) =>
            rules.Open != null && (resume ? rules.OnResume : rules.OnLaunch) &&
            launch >= rules.LaunchCount && Round >= rules.OpenStart &&
            now - openAt >= rules.OpenDelay && now - lastFullScreen >= 2;

        internal bool CanCollapse(AdSettings rules, double now) =>
            rules.Collapse != null && Round >= rules.CollapseStart && now - lastCollapse >= rules.CollapseDelay;

        internal void Collapsed(double now) => lastCollapse = now;

        internal bool CanInter(AdSettings rules, double now, bool adBreak, double playTime = 0)
        {
            if (Round < rules.InterStart || now < rules.FirstInter || now - interAt < rules.InterDelay ||
                now - lastFullScreen < 2) return false;
            return adBreak
                ? rules.Break != null && !counted && playTime - lastBreak >= rules.BreakAfter
                : rules.Interstitial != null && counted && Round % rules.RoundInterval == 0;
        }

        internal void Closed(AdSlot slot, double now, double playTime)
        {
            lastFullScreen = now;
            if (slot == AdSlot.Open) openAt = now;
            else interAt = now;
            if (slot == AdSlot.Break) lastBreak = playTime;
        }

        internal void RewardClosed(AdSettings rules, double now)
        {
            lastFullScreen = now;
            if (rules.ResetAfterReward) interAt = now;
        }
    }
}
