using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static readonly KeyCode[] HorseKeys = { KeyCode.Z, KeyCode.X, KeyCode.N, KeyCode.M };
        private static readonly string[] HorseNotes = { "G4","C5","D5","E5","B4","G5","F5","A5","A4","FSharp5" };
        // One-based note indices from the supplied horse scene. The tune follows steps, not pad positions.
        private static readonly byte[] HorseTune =
        {
            1,1,1,1,1,1,1,1,2,3,4,1,1,1,1,1,2,4,4,3,5,1,1,1,
            1,1,1,1,1,1,2,3,4,2,4,6,7,4,3,2,4,2,1,1,1,1,1,1,
            1,1,2,3,4,1,1,1,1,1,2,4,4,3,5,1,1,1,1,1,1,1,1,1,
            2,3,4,2,4,6,7,4,3,2,4,2,4,4,4,4,4,4,4,4,4,8,4,8,
            4,8,4,3,2,5,9,4,4,4,4,4,4,4,4,4,8,4,8,4,8,6,10,6,
            10,6,4,4,4,4,4,4,4,4,4,8,4,8,4,8,4,3,2,5,9,4,4,4,
            4,4,4,4,4,4,8,4,8,4,8,6,10,6,3,3,3,3,3,3,4,7,3,7,
            4,2,4,3,1,3,3,3,3,3,3,4,7,3,7,4,2,4,3
        };

        private bool horseEndless, horseRunning;
        private int horsePrompt, horseNext;
        private float horseBeat, horseLimit;

        private void StartHorse()
        {
            horseEndless = level.endless;
            horseRunning = false;
            horseBeat = 0;
            horseLimit = level.speed;
            horsePrompt = random.Next(4);
            horseNext = random.Next(4);
            BuildHoofbeat(false);
            BindPlayInput(horsePads, TapHoofbeat);
            tick = TickHoofbeat;
        }

        private void TapHoofbeat(Vector2 point)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(horsePads, point, canvas.worldCamera, out var local)) return;
            float x = local.x + 360 - 16;
            int pad = Mathf.FloorToInt(x / 176);
            if (pad >= 0 && pad < 4 && x - pad * 176 <= 160) PlayHoofbeat(pad);
        }

        private void TickHoofbeat()
        {
            AdvanceHoofbeat(Time.unscaledDeltaTime);
            for (int i = 0; i < 4 && !ended; i++)
                if (Input.GetKeyDown(HorseKeys[i]) || Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                    PlayHoofbeat(i);
        }

        private void AdvanceHoofbeat(float dt)
        {
            if (!horseRunning || ended || GameplayPaused) return;
            horseBeat = Mathf.Max(0, horseBeat - dt);
            DrawHoofbeatTime();
            if (horseBeat <= 0) EndHoofbeat();
        }

        private void PlayHoofbeat(int pad)
        {
            if (ended || GameplayPaused) return;
            PlaySoundAsset("Horse/" + HorseNotes[HorseTune[score % HorseTune.Length] - 1]);
            if (pad != horsePrompt)
            {
                EndHoofbeat();
                return;
            }

            score++;
            horsePrompt = horseNext;
            horseNext = random.Next(4);
            horseRunning = true;
            if (!horseEndless) horseLimit = Mathf.Max(.1f, horseLimit * .99f);
            horseBeat = horseLimit;
            DrawHoofbeatStep();
            DrawHoofbeatTime();
        }

        private void EndHoofbeat()
        {
            horseRunning = false;
            DrawHoofbeatTime();
            PlayGameSound("lost");
            Finish("Game over", revive: () =>
            {
                gamePauseButton.interactable = true;
                // Keep the current pad and wait for the first tap after revival.
                horseBeat = 0;
            });
            horseBest.text = "Best " + PlayerPrefs.GetInt(LevelScoreKey());
        }
    }
}
