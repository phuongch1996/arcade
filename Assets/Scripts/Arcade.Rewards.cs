using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Currency = PocketArcade.ArcadeWallet.Currency;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private readonly List<Action> undoHistory = new();
        private Button undoButton;
        private bool usedRevive;
        private int goldPaidThisRun;
        private RectTransform gameResult, resultPanel;

        private RectTransform AddUndoRow(bool allowUnlimited = true, RectTransform row = null)
        {
            row ??= Row(controls, 55);
            bool isHud = !IsBottomControls(row);
            string caption = current==Game.TowerStack ? "Undo ×2" : current is Game.Game2048 or Game.DotsAndBoxes or Game.Gomoku ? "Undo" : "Undo   •   1";
            undoButton = Button(row, caption, () =>
            {
                if (ended || undoHistory.Count == 0 || !SpendSupportTicket(allowUnlimited)) return;
                int last = undoHistory.Count - 1;
                var restore = undoHistory[last];
                undoHistory.RemoveAt(last);
                restore();
                undoButton.interactable = undoHistory.Count != 0;
            }, isHud ? LimeTheme : SkyTheme, 23, icon: "UI/ticket_48");
            if (isHud)
            {
                FitActionButton(undoButton.GetComponentInChildren<Text>(), HudButtonHeight);
                if (hudActionSpacer != null)
                    hudActionSpacer.preferredWidth = LayoutUtility.GetPreferredWidth((RectTransform)undoButton.transform);
            }
            undoButton.interactable = undoHistory.Count != 0;
            return row;
        }

        private void RememberMove(Action restore)
        {
            if (undoHistory.Count == 40) undoHistory.RemoveAt(0);
            undoHistory.Add(restore);
            if (undoButton != null) undoButton.interactable = true;
        }

        private static string FormatRunTime(int ms) => $"{ms/60000:00}:{ms/1000%60:00}.{ms%1000:000}";

        private void Finish(string message, bool won = false, Action revive = null)
        {
            if (ended) return;
            ended = true;
            PlayRoundResult(won);
            if (hudHint != null) hudHint.gameObject.SetActive(false);
            if(captureBoard!=null) { PlayerPrefs.DeleteKey(BoardKey(current)); PlayerPrefs.Save(); }
            if (playTapArea != null) playTapArea.gameObject.SetActive(false);
            else if (playInput != null) playInput.Cancel();
            if (current == Game.BubbleShooter)
            {
                ClearBubbleShots();
                PlayerPrefs.DeleteKey(BubbleKey(levelIndex));
                PlayerPrefs.Save();
            }
            bool arrowWin = current == Game.Arrows && won;
            if (arrowWin) AdvanceArrowStage();
            PlayVibration();
            var resumeTick = tick;
            tick = null;
            string scoreKey = LevelScoreKey();
            int best = PlayerPrefs.GetInt(scoreKey);
            bool lowerIsBetter = current is Game.Klotski or Game.LiquidSort or Game.Minesweeper or Game.Quick100 or Game.Sudoku;
            bool requiresWin = PlayingFreeCell || PlayingKlondike || PlayingSpider || current is Game.Minesweeper or Game.Quick100 or Game.Sudoku;
            if ((!requiresWin || won) && (lowerIsBetter ? best == 0 || score < best : score > best))
            {
                best = score;
                PlayerPrefs.SetInt(scoreKey, best);
                PlayerPrefs.Save();
            }

            if (current == Game.Quick100 && !level.challenge && won)
                statusDetail.text = "Best " + FormatRunTime(best);

            // A revive can grow the payout. Credit only the increase. Pin Circle has
            // already paid whole milestones, so include them in its summary and ad bonus.
            int due = Math.Max(0, GoldReward(won) - goldPaidThisRun);
            int basePaid = wallet.Earn(Currency.Gold, due) ? due : 0;
            goldPaidThisRun += basePaid;
            int earned = current == Game.Coreball ? goldPaidThisRun : basePaid;
            bool awarded = earned > 0;
            // Balloon Volley uses its toolbar as controls. Keep navigation available.
            bool hideControls = controls != gameToolbar && controls.gameObject.activeSelf;
            if (hideControls) controls.gameObject.SetActive(false);
            gamePauseButton.interactable = false;
            if (current == Game.Storage) shelfMeters.gameObject.SetActive(false);
            if (current == Game.Gomoku) undoButton.gameObject.SetActive(false);
            var result = ShowGameResult(won, message, best, out var actions, out var resultText);

            if (won)
            {
                var fireworks = Element("Victory fireworks", result);
                Stretch(fireworks);
                fireworks.SetSiblingIndex(resultPanel.GetSiblingIndex());
                fireworks.gameObject.AddComponent<VictoryFireworks>().Init(pitch => PlayGameSound("firework", .52f, pitch));
            }

            string rewardText = awarded ? $"+{earned} Gold" : due > 0 ? "Gold wallet full" : "";
            ShowReward(rewardText);
            if (arrowWin)
            {
                bool last = arrowStage + 1 == ArrowCounts[levelIndex];
                ResultButton(last ? "Play from start" : "Next level", last ? "Pocket/UI/redo_48" : "Pocket/UI/right_48",
                    LimeTheme, () => RestartLevel(true));
            }
            else if (ReplayFromPicker) ResultButton("Play again", "Pocket/UI/redo_48", LimeTheme, () => ChooseLevel(current));
            else ResultButton("Play again", "Pocket/UI/redo_48", LimeTheme, () => RestartLevel(true));
            if (revive != null && !usedRevive)
            {
                ResultButton("Revive   •   1", "Pocket/UI/ticket_48", SkyTheme, () =>
                {
                    if (!ended || usedRevive || !SpendSupportTicket()) return;
                    cancelAdLoad?.Invoke();
                    usedRevive = true;
                    ended = false;
                    AnimateDialog(gameResult, resultPanel, true);
                    resultPanel = null;
                    gameResult = null;
                    gamePauseButton.interactable = true;
                    if (hideControls) controls.gameObject.SetActive(true);
                    if (hudHint != null) hudHint.gameObject.SetActive(true);
                    tick = resumeTick;
                    if (playTapArea != null) playTapArea.gameObject.SetActive(true);
                    revive();
                }, caption: wallet.UnlimitedTickets ? "Revive" : "Revive · 1 Ticket");
            }
            if (awarded && AllowsReward && wallet.BonusAvailable(Currency.Gold))
            {
                var doubleButton = ResultButton("2× Gold", "Pocket/UI/coin_48", AmberTheme, null);
                var caption = AddGoldAdBadge(doubleButton);
                doubleButton.onClick.AddListener(() =>
                {
                    if (!doubleButton.interactable || !ended || GameplayPaused || rewardAd != null ||
                        !wallet.BonusAvailable(Currency.Gold)) return;
                    doubleButton.interactable = false;
                    caption.text = "Loading...";
                    bool credited = false;
                    WatchRewardAd(() => credited = wallet.Earn(Currency.Gold, earned), outcome =>
                    {
                        if (!doubleButton || !doubleButton.gameObject.activeInHierarchy) return;
                        if (credited)
                        {
                            doubleButton.gameObject.SetActive(false);
                            ShowReward($"+{earned * 2} Gold");
                            return;
                        }
                        caption.text = outcome == AdOutcome.Unavailable ? "Retry ad" : doubleButton.name;
                        doubleButton.interactable = true;
                    });
                });
            }

            OnRoundAdBoundary();

            Button ResultButton(string name, string icon, Color color, Action action, string caption = null)
            {
                var button = Button(actions, caption ?? name, action, color, 30, icon: icon);
                button.name = name;
                var label = button.GetComponentInChildren<Text>();
                label.rectTransform.offsetMax = new Vector2(-14, -4);
                FitActionButton(label, 74);
                return button;
            }

            void ShowReward(string reward)
            {
                RefreshResultBalances();
                resultText.text = reward;
                resultText.gameObject.SetActive(reward.Length > 0);
            }
        }

        private Text AddGoldAdBadge(Button button)
        {
            var caption = button.GetComponentInChildren<Text>();
            var coin = (RectTransform)button.transform.Find("Button icon");
            coin.anchorMin = coin.anchorMax = coin.pivot = new Vector2(1, .5f);
            coin.anchoredPosition = new Vector2(-16, 2);
            coin.sizeDelta = Vector2.one * 31;

            var badge = Art(button.transform, "UI/Tile");
            badge.name = "Video ad";
            badge.type = Image.Type.Sliced;
            badge.preserveAspect = false;
            var rect = badge.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = new Vector2(15, 2);
            rect.sizeDelta = new Vector2(65, 34);
            var ink = new Color32(17, 39, 82, 255);
            var play = Art(rect, "Pocket/UI/right_48");
            play.color = ink;
            play.rectTransform.anchoredPosition = Vector2.left * 18;
            play.rectTransform.sizeDelta = Vector2.one * 19;
            var ad = Label(rect, "AD", 22, -1, ink);
            ad.fontStyle = FontStyle.Bold;
            Stretch(ad.rectTransform);
            ad.rectTransform.offsetMin = new Vector2(19, 0);

            caption.rectTransform.offsetMin = new Vector2(84, 7);
            caption.rectTransform.offsetMax = new Vector2(-51, -3);
            FitActionButton(caption, button.GetComponent<LayoutElement>().preferredHeight);
            return caption;
        }

        private bool ReplayFromPicker => current is Game.Klotski or Game.FallDown or Game.FreeCell or Game.Klondike
            or Game.FruitMerge or Game.Gomoku or Game.Headcount or Game.Horse or Game.Pong or Game.LiquidSort
            or Game.MemoryCard or Game.MemoryKey or Game.Minesweeper or Game.Quick100 or Game.Schulte
            or Game.SlidingPuzzle or Game.Snake or Game.Spider || HasArcadeBoard(current);

        private Text resultGold, resultTickets;

        private RectTransform ShowGameResult(bool won, string message, int best, out RectTransform actions, out Text reward)
        {
            gameResult = Element("Game result", page);
            gameResult.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var veil = gameResult.gameObject.AddComponent<Image>();
            Stretch(gameResult);
            FitGameVeil(gameResult);
            resultPanel = GamePopup(gameResult, 520);
            resultPanel.name = "Result card";
            veil.color = new Color32(4, 7, 18, 203);
            var layout = resultPanel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 28, 24);
            layout.spacing = 12;

            bool draw = RoundIsDraw;
            Color accent = draw ? ActivePalette.Edge : won ? new Color32(255, 219, 65, 255) : new Color32(255, 123, 137, 255);
            var emblem = Element("Result emblem", resultPanel);
            Size(emblem, -1, 68);
            if (won)
            {
                for (int i = -1; i <= 1; i++)
                {
                    var star = Art(emblem, "Pocket/UI/star_48");
                    star.color = accent;
                    star.rectTransform.sizeDelta = Vector2.one * (i == 0 ? 68 : 43);
                    star.rectTransform.anchoredPosition = new Vector2(i * 67, i == 0 ? 0 : -10);
                    star.rectTransform.localRotation = Quaternion.Euler(0, 0, -i * 15);
                }
            }
            else
            {
                var disk = Art(emblem, "UI/circle_96");
                disk.color = accent;
                disk.rectTransform.sizeDelta = Vector2.one * 66;
                var symbol = Art(disk.transform, draw ? "Pocket/UI/pause_48" : "Pocket/UI/cross_48");
                symbol.color = ActivePalette.Panel;
                symbol.rectTransform.sizeDelta = Vector2.one * 34;
                if (draw) symbol.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            ResultLabel(resultPanel, draw ? "DRAW" : won ? "VICTORY" : "GAME OVER", 52, 62, accent);
            string detail = ResultDetail(message, won);
            if (!string.IsNullOrEmpty(detail))
                ResultLabel(resultPanel, detail, 26, 36, Color.white);

            var stats = Row(resultPanel, 100);
            stats.name = "Round stats";
            var backdrop = stats.gameObject.AddComponent<Image>();
            DotTile(backdrop, ActivePalette.Panel, .65f);
            BindTheme(backdrop, ThemePart.Panel);
            AddResultStats(stats, best);
            reward = ResultLabel(resultPanel, "", 30, 40, Gold);
            reward.name = "Round reward";

            actions = Stack(resultPanel, null, 14);
            actions.name = "Result actions";
            var buttons = actions.GetComponent<VerticalLayoutGroup>();
            buttons.childAlignment = TextAnchor.UpperCenter;
            buttons.childForceExpandWidth = false;

            var balances = Row(resultPanel, 42);
            balances.name = "Wallet balances";
            var row = balances.GetComponent<HorizontalLayoutGroup>();
            row.childForceExpandWidth = false;
            row.childAlignment = TextAnchor.MiddleCenter;
            resultGold = Balance("Pocket/UI/coin_48", Gold);
            Size(Element("Gap", balances), 12, 1);
            resultTickets = Balance("Pocket/UI/ticket_48", new Color32(255, 152, 195, 255));
            return gameResult;

            Text Balance(string icon, Color tint)
            {
                var symbol = Art(balances, icon);
                symbol.color = tint;
                Size(symbol.rectTransform, 27, 27);
                return Label(balances, "", 23, -1, Color.white);
            }
        }

        private Text ResultLabel(RectTransform parent, string text, int size, int height, Color color)
        {
            var label = Label(parent, text, size, height, color);
            label.fontStyle = FontStyle.Bold;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = size;
            return label;
        }

        private string ResultDetail(string message, bool won) => current switch
        {
            Game.Pong or Game.DotsAndBoxes => RoundIsDraw ? null : message,
            Game.Schulte => "Time  " + FormatRunTime(scanTimeMs),
            Game.TowerStack => "Floor " + (floors.Count - 1),
            Game.Spider => $"{SpiderRuns}/8   •   {freeClock.text}" + (won ? "" : "   •   No moves left"),
            Game.Balloon => won ? null : "Goal missed",
            Game.FreeCell or Game.Klondike => won ? null : "No moves left",
            Game.Coreball => "Pins collided",
            Game.Game2048 => "Board full",
            Game.Bounce => "Missed the platform",
            Game.BubbleShooter => won ? "Board cleared" : "Wall too low",
            Game.Rhythm or Game.Minesweeper or Game.Storage or Game.Arrows or Game.Tetris or Game.Zuma
                or Game.SlidingPuzzle or Game.StepUp or Game.SpinAround or Game.Quick100 => message,
            _ => null
        };

        private void AddResultStats(RectTransform stats, int best)
        {
            void Stat(string title, string value, Color color)
            {
                var column = Stack(stats, null, 0);
                var size = column.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = 0;
                size.flexibleWidth = 1;
                column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                Label(column, title, 23, 30, new Color32(213, 222, 245, 255));
                ResultLabel(column, value, 40, 50, color);
            }
            if (current == Game.Pong)
            {
                Stat("Pink", pongLeftPoints.ToString(), PongPink);
                Stat("Yellow", pongRightPoints.ToString(), PongGold);
            }
            else if (current == Game.DotsAndBoxes)
            {
                Stat("Red", dotScores[1].ToString(), new Color32(255, 123, 137, 255));
                Stat("Yellow", dotScores[2].ToString(), DotYellow);
            }
            else if (current is Game.Gomoku or Game.TicTacToe)
            {
                bool stones = current == Game.Gomoku;
                string winner = stones ? (gomokuWinner == 1 ? "Red" : "Yellow") : (turn == 1 ? "X" : "O");
                Stat("Winner", RoundIsDraw ? "—" : winner, Color.white);
                Stat("Moves", (stones ? tableMoves : Array.FindAll(board, v => v != 0).Length).ToString(), ActivePalette.Edge);
            }
            else
            {
                bool clock = current is Game.Minesweeper or Game.Quick100 or Game.Sudoku;
                string Value(int n) => current switch
                {
                    Game.Balloon => $"{n}/{level.count}",
                    Game.Klotski => level.challenge ? n.ToString() : SlideMetric(n),
                    _ => clock ? (n == 0 ? "—" : FormatRunTime(n)) : n.ToString()
                };
                string metric = current switch
                {
                    Game.LiquidSort => "Pours",
                    Game.Klotski => level.challenge ? "Moves" : "Time",
                    Game.Coreball => "Pins",
                    Game.Arrows => "Arrows",
                    _ => clock ? "Time" : "Score"
                };
                Stat(metric, Value(score), Color.white);
                Stat("Best", Value(best), ActivePalette.Edge);
            }
        }

        private void RefreshResultBalances()
        {
            resultGold.text = GoldBalance;
            resultTickets.text = TicketBalance;
        }

        private void FitGameResult()
        {
            Vector2 available = ((RectTransform)resultPanel.parent).rect.size - new Vector2(28, 24);
            float height = LayoutUtility.GetPreferredHeight(resultPanel);
            if (available.x <= 0 || available.y <= 0 || height <= 0) return;
            float scale = Mathf.Min(1, Mathf.Min(available.x / resultPanel.rect.width, available.y / height));
            if (movingPanel == resultPanel) scale *= popupScale;
            resultPanel.localScale = new Vector3(scale, scale, 1);
        }

        // Reward units follow the source game's final score, not necessarily the HUD counter.
        private static double UnitRange(double value) => Math.Min(1.0, Math.Max(0.0, value));

        private static int ArrowGold(int difficulty, int moves, double seconds)
        {
            int targetMoves = difficulty == 0 ? 12 : difficulty == 1 ? 24 : 40;
            int targetTime = difficulty == 0 ? 90 : difficulty == 1 ? 180 : 300;
            double efficiency = .65 * UnitRange((double)targetMoves / Math.Max(1, moves))
                              + .35 * UnitRange(targetTime / Math.Max(1, seconds));
            int rating = (int)Math.Round(100 * efficiency, MidpointRounding.AwayFromZero);
            int reward = rating >= 90 ? 60 : rating >= 70 ? 40 : rating >= 40 ? 25 : 10;
            int originalGold = reward * (4 + difficulty) / 4;
            // Arrow Escape pays 25% of the original amount, rounded down before the optional ad.
            return originalGold / 4;
        }

        private static int RhythmGold(int difficulty, int notes, int hits, int perfect, int longestCombo)
        {
            if (notes <= 0) return 0;
            // Perfect / good / missed count as 1 / .5 / 0. Combo contributes the last 10%.
            long weighted = 4500L * (hits + perfect) + 1000L * longestCombo;
            long rating = Math.Min(10000L, (weighted + notes / 2) / notes);
            // Quadratic coin curve on the 0–10000 scale.
            int originalGold = (int)(rating * rating * (50 << difficulty) / 100000000L);
            return originalGold * 20 / 100;
        }

        private static int LiquidGold(int difficulty, int moves)
        {
            int target = difficulty == 0 ? 60 : difficulty == 1 ? 160 : 340;
            int originalGold = 10 * (difficulty + 1) + 2 * Math.Max(0, target - moves);
            return originalGold * 10 / 100;
        }

        private static int NormalBlocksGold(int points)
        {
            // Apply the rate after the original rounding and cap, before any ad bonus.
            int originalGold = (int)Math.Min(200, 50 * Math.Pow(points / 1000.0, 1.2));
            return originalGold * 15 / 100;
        }

        private static int GridGold(int size, double metric, bool picture = false)
        {
            double sizeFactor = UnitRange((size - 3) / 6.0);
            double scoreFactor = UnitRange((500 - metric) / 495.0);
            double coins = 1 + 24 * (.8 * sizeFactor + .2 * scoreFactor);
            return (int)(coins * (picture ? 2 : 1));
        }

        private static int QuickGold(int count, double seconds, bool challenge)
        {
            double sizeFactor = UnitRange((count - 10) / 390.0);
            double timeFactor = UnitRange((500 - seconds) / 490.0);
            double coins = 1 + 9 * (.6 * sizeFactor + .4 * timeFactor);
            return (int)(coins * (challenge ? 2 : 1));
        }

        private static int SpiderGold(int points, int difficulty, double seconds)
        {
            int unit = 60 * (1 + difficulty);
            double bonus = UnitRange((5 * unit - seconds) / (4 * unit));
            int finalPoints = (int)(Math.Max(0, points) * (1 + bonus));
            return finalPoints / 1000 * (25 + difficulty * 5);
        }

        private int GoldReward(bool won)
        {
            int difficulty = Mathf.Clamp(level.difficulty, 0, 2);
            float multiplier = 1 + difficulty * .25f;
            return current switch
            {
                Game.Game2048 => Mathf.Min(score / 1000, 100),
                Game.Arrows => won ? ArrowGold(difficulty, arrowMoves, gameplayTime) : 0,
                Game.Balloon => won ? 10 : score * 10 / level.count,
                Game.Rhythm => RhythmGold(rhythmDifficulty, beatTotal, beatHits, beatPerfect, beatBest),
                Game.Bounce => Mathf.FloorToInt(score / 50f * multiplier),
                Game.BubbleShooter => won ? Mathf.FloorToInt((score >= 900 ? 60 : score >= 600 ? 40 : score >= 300 ? 25 : 10) * multiplier) : score / 40,
                Game.Coreball => (int)((long)score * 10 * (difficulty + 1) / Math.Max(1, level.goal)),
                Game.Dino => score / 50,
                Game.DotsAndBoxes or Game.Gomoku => TableLocal ? 2 : won ? 5 << difficulty : 0,
                Game.FallDown => score / 50,
                Game.FreeCell => won ? Math.Max(0, score / 100) * (5 + difficulty) / 5 : 0,
                Game.Klondike => Math.Max(0,(int)(score / 100 * 5 * (1f + difficulty * .5f))),
                Game.Spider => SpiderGold(score, difficulty, freeTime),
                Game.FruitMerge => score / 100,
                Game.Headcount => Mathf.FloorToInt(score * multiplier / 10f),
                Game.Horse => score / 5,
                Game.Klotski => won ? GridGold(level.columns, level.challenge ? score : score / 1000.0, level.content != 0) : 0,
                Game.LiquidSort => won ? LiquidGold(difficulty, puzzleMoves) : 0,
                Game.MemoryCard => won ? Mathf.Min(100, score / 100) : 0,
                Game.MemoryKey => (int)((long)score * (4 + difficulty) / 60),
                Game.Minesweeper => won ? (int)(40 * UnitRange((double)mineCount / (mineWidth * mineHeight) / .3)) : 0,
                Game.Pong => level.local ? 2 : !won ? 0 : difficulty == 2 ? 5 : difficulty + 1,
                Game.Quick100 => won ? QuickGold(level.goal, quickElapsed, level.challenge) : 0,
                Game.Schulte => won ? GridGold(level.columns, score) : 0,
                Game.SlidingPuzzle => score / 100,
                Game.Snake => score / 2,
                Game.SpinAround => score / 25,
                Game.StepUp => score / 50,
                Game.Storage => score / 100 * (1 + difficulty) * 3 / 2,
                Game.Sudoku => won ? difficulty == 0 ? 10 : difficulty == 1 ? 30 : 60 : 0,
                Game.Tetris => level.endless ? (int)((long)score * Math.Max(1, level.initial) / 200)
                    : NormalBlocksGold(score),
                Game.TicTacToe => won ? 1 : 0,
                Game.TowerStack => score / 25,
                Game.Zuma => score / 50 * (level.endless ? 1 + difficulty * 2 : 5),
                _ => 0
            };
        }
    }
}
