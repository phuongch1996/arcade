using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const float BalloonLayoutHalfHeight = 330, BalloonWidth = 58, BalloonHeight = 65;
        private const float BalloonSpacing = 48, BalloonDeadline = -244, BalloonLaunchY = -274;
        private const float BalloonArrowSpeed = 1780, BalloonArrowLength = 46, BalloonHitDistance = 32;
        private readonly List<RectTransform> balloonColumn = new();
        private RectTransform balloonArrow, balloonGuide, balloonLauncher;
        private float nextBalloonSound;
        private float balloonClock, balloonBaseY, balloonTip, balloonViewY, balloonPhase;
        private int balloonFirst, balloonNextHit, balloonBest;
        private bool balloonFired;

        private void StartBalloon()
        {
            balloonColumn.Clear();
            balloonClock = nextBalloonSound = 0;
            balloonPhase = (float)random.NextDouble() * Mathf.PI * 2;
            balloonBest = PlayerPrefs.GetInt(LevelScoreKey());

            balloonGuide = Shape("Balloon deadline", new Color32(132, 172, 194, 170), 0, 3, 0, BalloonDeadline);
            balloonGuide.anchorMin = new Vector2(0, .5f);
            balloonGuide.anchorMax = new Vector2(1, .5f);
            balloonGuide.sizeDelta = new Vector2(-56, 3);
            balloonLauncher = Shape("Balloon launcher", SkyTheme, 72, 20, 0, BalloonLaunchY - BalloonArrowLength);

            for (int slot = 0; slot < level.count; slot++)
            {
                var balloon = Shape("Balloon", PocketColors[slot % PocketColors.Length],
                    BalloonWidth, BalloonHeight, 0, 0, "Pocket/Balloon");
                balloonColumn.Add(balloon);
            }
            balloonArrow = Shape("Balloon arrow", Gold, 5, BalloonArrowLength, 0, BalloonLaunchY);
            balloonArrow.pivot = new Vector2(.5f, 1);
            var head = Art(balloonArrow, "Pocket/Arrow");
            head.color = Gold;
            head.rectTransform.anchorMin = head.rectTransform.anchorMax = new Vector2(.5f, 1);
            head.rectTransform.sizeDelta = new Vector2(19, 19);
            head.rectTransform.anchoredPosition = Vector2.down * 8;
            head.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);

            var trigger = actionField.gameObject.AddComponent<EventTrigger>();
            var fireOnTap = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            fireOnTap.callback.AddListener(data =>
            {
                if (data is PointerEventData { button: PointerEventData.InputButton.Left }) FireBalloonArrow();
            });
            trigger.triggers.Add(fireOnTap);
            AddBalloonHud();
            ResetBalloonLauncher();
            tick = TickBalloon;
        }

        private void ResetBalloonLauncher()
        {
            balloonBaseY = BalloonDeadline + 53;
            balloonTip = BalloonLaunchY;
            balloonViewY = 0;
            balloonFirst = balloonNextHit = 0;
            balloonFired = false;
            gamePauseButton.interactable = true;
            DrawBalloonBoard();
            DrawBalloonStatus();
        }

        private void FireBalloonArrow()
        {
            if (ended || balloonFired || GameplayPaused) return;
            balloonFired = true;
            balloonNextHit = balloonFirst;
        }

        private void TickBalloon()
        {
            if (Input.GetKeyUp(KeyCode.Space)) FireBalloonArrow();
            AdvanceBalloon(Mathf.Min(Time.unscaledDeltaTime, .05f));
        }

        private void AdvanceBalloon(float dt)
        {
            if (ended || GameplayPaused || dt <= 0) return;
            float previousBase = balloonBaseY;
            float previousTime = balloonClock;
            balloonClock += dt;
            balloonBaseY -= level.speed * dt;

            if (balloonFired)
            {
                float previousTip = balloonTip;
                balloonTip += BalloonArrowSpeed * dt;
                int previousScore = score;
                while (balloonNextHit < balloonColumn.Count && BalloonSlotY(balloonNextHit) <= balloonTip)
                {
                    int slot = balloonNextHit++;
                    // Solve when the arrow crosses this descending slot so the score is independent of frame rate.
                    float before = previousBase + slot * BalloonSpacing;
                    float crossing = Mathf.Clamp((before - previousTip) / (BalloonArrowSpeed + level.speed), 0, dt);
                    if (before - crossing * level.speed < BalloonDeadline) continue;
                    if (Mathf.Abs(BalloonSlotX(slot, previousTime + crossing)) > BalloonHitDistance) continue;
                    var balloon = balloonColumn[slot];
                    if (balloon == null) continue;
                    AnimatePop(balloon);
                    balloonColumn[slot] = null;
                    score++;
                }
                if (score > previousScore)
                {
                    if (balloonClock >= nextBalloonSound)
                    {
                        PlayGameSound("pop", .46f, .6f + (score - 1f) / Mathf.Max(1, level.count - 1));
                        nextBalloonSound = balloonClock + .05f;
                    }
                    DrawBalloonStatus();
                }
            }

            bool escaped = false;
            while (balloonFirst < balloonColumn.Count && BalloonSlotY(balloonFirst) < BalloonDeadline)
            {
                if (balloonColumn[balloonFirst] != null) escaped = true;
                balloonFirst++;
            }
            if (escaped) PlayGameSound("slide_down", .45f, .8f);

            bool complete = balloonFired ? balloonNextHit == balloonColumn.Count : balloonFirst == balloonColumn.Count;
            DrawBalloonBoard();
            if (!complete) return;
            bool won = score >= level.goal;
            Finish($"{(won ? "Victory" : "Goal missed")}   |   {score}/{level.count}",
                won, won ? null : ReviveBalloon);
        }

        private void ReviveBalloon()
        {
            balloonColumn.RemoveAll(balloon => balloon == null);
            ResetBalloonLauncher();
        }

        private float BalloonSlotY(int slot) => balloonBaseY + slot * BalloonSpacing;

        private float BalloonSlotX(int slot, float time)
        {
            float reachTime = slot * BalloonSpacing / (BalloonArrowSpeed + level.speed);
            float along = balloonColumn.Count > 1 ? 2f * slot / (balloonColumn.Count - 1) - 1 : 0;
            // The ends bend farther from the path while the middle stays accessible for the win quota.
            float bend = along * (.2f + .8f * along * along);
            float lean = 29 * Mathf.Sin(bend * Mathf.PI * .5f);
            return Mathf.Sin(balloonPhase + (time - reachTime) * 1.07f) * 56 + lean;
        }

        private void DrawBalloonBoard()
        {
            float half = actionField.rect.height * .5f;
            if (half <= 0) half = BalloonLayoutHalfHeight;
            float bottomOffset = BalloonLayoutHalfHeight - half;
            balloonViewY = balloonFired ? Mathf.Max(0, balloonTip + bottomOffset - half * .24f) : 0;
            float offset = bottomOffset - balloonViewY;
            for (int slot = 0; slot < balloonColumn.Count; slot++)
            {
                var balloon = balloonColumn[slot];
                if (balloon == null) continue;
                float y = BalloonSlotY(slot) + offset;
                bool visible = slot >= balloonFirst && Mathf.Abs(y) < half + BalloonHeight * .5f;
                if (balloon.gameObject.activeSelf != visible) balloon.gameObject.SetActive(visible);
                if (visible) balloon.anchoredPosition = new Vector2(BalloonSlotX(slot, balloonClock), y);
            }
            balloonArrow.anchoredPosition = new Vector2(0, balloonTip + offset);
            balloonGuide.anchoredPosition = new Vector2(0, BalloonDeadline + offset);
            balloonLauncher.anchoredPosition = new Vector2(0, BalloonLaunchY - BalloonArrowLength + offset);
        }

        private void DrawBalloonStatus()
        {
            status.text = $"{score}/{level.count}";
            balloonRecord.text = $"{Mathf.Max(balloonBest, score)}/{level.count}";
        }
    }
}
