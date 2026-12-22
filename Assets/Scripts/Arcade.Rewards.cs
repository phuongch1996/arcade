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

            // Pin Circle credits completed milestones during play. Only show the total here.
            int goldReward = GoldReward(won);
            bool prepaid = current == Game.Coreball;
            int earned = prepaid ? goldPaidThisRun : Math.Max(0, goldReward - goldPaidThisRun);
            bool awarded = prepaid ? earned > 0 : wallet.Earn(Currency.Gold, earned);
            if (awarded && !prepaid) goldPaidThisRun = goldReward;
            bool balloon = current == Game.Balloon;
            Text resultText;
            RectTransform result, actions;
            if (current is Game.Dino or Game.FallDown or Game.FruitMerge or Game.Gomoku or Game.Headcount or Game.Horse || UsesPuzzleSummary) result = ShowArcadeResult(best,out actions,out resultText);
            else if (balloon) result = ShowBalloonResult(won, best, out actions, out resultText);
            else
            {
                controls.gameObject.SetActive(false);
                result = ShowGameResult(message, best, out actions, out resultText);
            }

            string rewardText = awarded ? $"+{earned} Gold" : (prepaid ? goldReward : earned) > 0 ? "Gold wallet full" : "";
            ShowReward(rewardText);
            if (arrowWin)
            {
                bool last = arrowStage + 1 == ArrowCounts[levelIndex];
                ResultButton(last ? "Play from start" : "Next level", last ? "UI/redo_48" : "UI/right_48",
                    LimeTheme, () => RestartLevel(true));
            }
            else if (current is Game.Klotski or Game.FallDown or Game.FreeCell or Game.Klondike or Game.FruitMerge or Game.Gomoku or Game.Headcount or Game.Horse or Game.Pong || UsesPuzzleSummary) ResultButton("Play again", "UI/redo_48", LimeTheme, () => ChooseLevel(current));
            else ResultButton("Play again", "UI/redo_48", LimeTheme, () => RestartLevel(true));
            if (revive != null && !usedRevive)
            {
                ResultButton("Revive   •   1", "UI/ticket_48", SkyTheme, () =>
                {
                    if (!ended || usedRevive || !SpendSupportTicket()) return;
                    usedRevive = true;
                    ended = false;
                    result.gameObject.SetActive(false);
                    Destroy(result.gameObject);
                    resultPanel = null;
                    if (!balloon)
                    {
                        gameResult = null;
                        controls.gameObject.SetActive(!HasArcadeBoard(current));
                        if(HasArcadeBoard(current)) { gamePauseButton.interactable=true; gameStatusPanel.gameObject.SetActive(true); }
                    }
                    tick = resumeTick;
                    if (playTapArea != null) playTapArea.gameObject.SetActive(true);
                    revive();
                }, balloonText: wallet.UnlimitedTickets ? "Revive" : "Revive · 1 Ticket");
            }
            if (awarded && wallet.BonusAvailable(Currency.Gold))
            {
                var doubleButton = ResultButton("2× Gold", "UI/coin_48", AmberTheme, null, balloonText: "Double Gold");
                doubleButton.onClick.AddListener(() =>
                {
                    if (!doubleButton.interactable || !ended || !wallet.BonusAvailable(Currency.Gold)) return;
                    if (!wallet.Earn(Currency.Gold, earned)) return;
                    doubleButton.interactable = false;
                    ShowReward($"+{earned * 2} Gold");
                });
            }

            Button ResultButton(string name, string icon, Color color, Action action, string balloonText = null)
            {
                var button = Button(actions, balloon && balloonText != null ? balloonText : name,
                    action, balloon ? color : LimeTheme, 30, icon: icon);
                button.name = name;
                if (current is Game.Dino or Game.FallDown or Game.FruitMerge or Game.Gomoku or Game.Headcount or Game.Horse || UsesPuzzleSummary)
                {
                    if (current is Game.Gomoku or Game.Headcount or Game.Horse || UsesPuzzleSummary)
                        DotActionStyle(button, icon == "UI/redo_48" ? ThemePart.Button : ThemePart.Secondary);
                    button.image.sprite = LoadArt("UI/Tile");
                    if (current is Game.Dino or Game.FallDown or Game.FruitMerge)
                        BindTheme(button.image, ThemePart.Button);
                    var caption = button.GetComponentInChildren<Text>();
                    caption.fontStyle = FontStyle.Normal;
                    caption.GetComponent<Outline>().enabled = false;
                    caption.color = Color.white;
                    caption.resizeTextMaxSize = 26;
                    if (UsesPuzzleSummary)
                    {
                        caption.fontStyle = FontStyle.Bold;
                        caption.resizeTextMaxSize = 30;
                    }
                    FitActionButton(caption,current == Game.Dino ? 56 : 68);
                    if (icon=="UI/ticket_48") button.transform.SetAsFirstSibling();
                }
                else if (current is Game.DotsAndBoxes or Game.Pong or Game.FreeCell or Game.Klondike)
                {
                    DotActionStyle(button);
                    FitActionButton(button.GetComponentInChildren<Text>(),68);
                }
                else FitActionButton(button.GetComponentInChildren<Text>(), 80);
                return button;
            }

            void ShowReward(string reward)
            {
                if (current is Game.Dino or Game.FallDown or Game.FruitMerge or Game.Gomoku or Game.Headcount or Game.Horse || UsesPuzzleSummary) RefreshResultBalances();
                resultText.text = reward;
                resultText.gameObject.SetActive(reward.Length > 0);
            }
        }

        private bool UsesPuzzleSummary => current is Game.LiquidSort or Game.MemoryCard or Game.MemoryKey
            or Game.Minesweeper or Game.Quick100 or Game.Schulte or Game.SlidingPuzzle or Game.Snake or Game.Spider || HasArcadeBoard(current);

        private Text resultGold, resultTickets;

        private RectTransform ShowArcadeResult(int best, out RectTransform actions, out Text reward)
        {
            gamePauseButton.interactable = false;
            // Leave the playfield in place behind the result.
            if(current!=Game.Quick100 && current!=Game.Schulte && current!=Game.SlidingPuzzle && current!=Game.Snake) gameStatusPanel.gameObject.SetActive(false);
            gameResult = Element("Arcade result",page);
            gameResult.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(gameResult);
            FitGameVeil(gameResult);
            var shade = Element("Shade",gameResult);
            Stretch(shade);
            shade.offsetMin = new Vector2(-40,current is Game.Gomoku || UsesPuzzleSummary ? -page.rect.height : -actionField.rect.height*.2f);
            shade.offsetMax = new Vector2(40,160);
            shade.gameObject.AddComponent<Image>().color = new Color32(0,0,0,UsesPuzzleSummary ? (byte)194 : current==Game.Headcount ? (byte)163 : (byte)114);
            shade.GetComponent<Image>().raycastTarget = false;
            if (current != Game.Gomoku && !UsesPuzzleSummary) gameResult.SetSiblingIndex(1);
            resultPanel = Stack(gameResult,null,6);
            resultPanel.anchorMin = resultPanel.anchorMax = Vector2.one*.5f;
            resultPanel.sizeDelta = new Vector2(480,0);
            resultPanel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            bool portrait = current != Game.Dino;
            bool summaryCard = UsesPuzzleSummary;
            if (summaryCard) BuildPuzzleSummary(best);
            else if (current == Game.Gomoku) BuildGomokuResult();
            else
            {
                Label(resultPanel,"Game over",portrait ? 48 : 38,60,DinoInk);
                Size(Element("Score space",resultPanel),-1,portrait ? 110 : 54);
                Label(resultPanel,score.ToString(),portrait ? 50 : 40,portrait ? 60 : 49,DinoInk);
                Label(resultPanel,$"Best {best}",portrait ? 23 : 20,27,DinoInk);
            }
            reward = Label(resultPanel,"",summaryCard ? 28 : 22,summaryCard ? 38 : 28,Gold);
            if (current is Game.Gomoku or Game.Headcount or Game.Horse)
            {
                reward.rectTransform.SetParent(gameResult,false);
                PlaceBalloonHud(reward.rectTransform,Vector2.one,new Vector2(225,40),new Vector2(-24,-92));
                reward.alignment=TextAnchor.MiddleRight;
            }
            Size(Element("Action space",resultPanel),-1,summaryCard ? 8 : portrait ? 110 : 54);
            actions = Stack(resultPanel,null,summaryCard ? 18 : portrait ? 32 : 16);
            var layout = actions.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = false;
            resultTickets = AddBalance("UI/ticket_48",TicketBalance,0,new Color32(231,100,158,255));
            resultGold = AddBalance("UI/coin_48",GoldBalance,46,Gold);
            return gameResult;

            Text AddBalance(string icon,string value,float y,Color tint)
            {
                var row = Row(gameResult,40);
                PlaceBalloonHud(row,Vector2.one,new Vector2(225,40),new Vector2(-24,-y));
                var group = row.GetComponent<HorizontalLayoutGroup>();
                group.childForceExpandWidth = false;
                group.childAlignment = TextAnchor.MiddleRight;
                var symbol = Art(row,icon);
                symbol.color = tint;
                Size(symbol.rectTransform,31,31);
                return Label(row,value,26,-1,DinoInk);
            }
        }

        private void BuildPuzzleSummary(int best)
        {
            var layout = resultPanel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32,32,26,34);
            layout.spacing = 8;
            var rim = resultPanel.gameObject.AddComponent<Image>();
            DotTile(rim,ActivePalette.Edge,.4f);
            BindTheme(rim, ThemePart.Edge);
            var inset = Element("Victory background",resultPanel);
            inset.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(inset);
            inset.offsetMin = Vector2.one*4;
            inset.offsetMax = -inset.offsetMin;
            var panel = inset.gameObject.AddComponent<Image>();
            DotTile(panel,ActivePalette.Panel,.44f);
            BindTheme(panel, ThemePart.Panel);

            var yellow = new Color32(255,219,42,255);
            var stars = Element(current==Game.MemoryKey ? "Key motif" : "Victory stars",resultPanel);
            Size(stars,-1,76);
            bool snakeLost=current==Game.Snake && snakePhase==SnakePhase.Hit;
            bool timedOut=current==Game.SlidingPuzzle || (current==Game.Quick100 && quickExpected<=level.goal);
            if(current==Game.Storage)
            {
                shelfMeters.gameObject.SetActive(false);
                for(int i=0;i<3;i++)
                {
                    var icon=Art(stars,"Pieces/Animals/"+i);
                    icon.color=ShelfColors[i];
                    icon.rectTransform.sizeDelta=Vector2.one*64;
                    icon.rectTransform.anchoredPosition=new Vector2((i-1)*82,0);
                }
            }
            else if (PlayingSpider && SpiderRuns<8)
            {
                var icon=SpiderImage(stars,52+freeSkin);
                icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=icon.rectTransform.pivot=Vector2.one*.5f;
                icon.rectTransform.sizeDelta=new Vector2(52,76);
            }
            else if (snakeLost)
            {
                var fruit=Art(stars,"UI/circle_96");
                fruit.color=new Color32(255,89,154,255);
                fruit.rectTransform.anchorMin=fruit.rectTransform.anchorMax=Vector2.one*.5f;
                fruit.rectTransform.sizeDelta=Vector2.one*61;
                var glint=Art(fruit.transform,"UI/circle_96");
                glint.rectTransform.anchorMin=glint.rectTransform.anchorMax=Vector2.one*.5f;
                glint.rectTransform.sizeDelta=Vector2.one*13;
                glint.rectTransform.anchoredPosition=new Vector2(-10,11);
            }
            else if (timedOut || (current==Game.Minesweeper && safeOpened<mined.Length-mineCount))
            {
                var icon=Art(stars,timedOut ? "UI/stopwatch_48" : mineHit>=0 ? "Pieces/Mine" : "Pieces/Flag");
                icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=Vector2.one*.5f;
                icon.rectTransform.sizeDelta=Vector2.one*66;
            }
            else if (current==Game.MemoryKey)
            {
                for(int i=0;i<4;i++)
                {
                    var mini = Element("Note",stars);
                    mini.anchorMin = mini.anchorMax = Vector2.one*.5f;
                    mini.sizeDelta = new Vector2(32,58);
                    mini.anchoredPosition = new Vector2((i-1.5f)*40,i%2==0 ? 5 : -5);
                    DotTile(mini.gameObject.AddComponent<Image>(),KeyPalette[0][i],.5f);
                }
            }
            else for(int i=-1;i<=1;i++)
            {
                var star = Art(stars,"UI/star_48");
                star.color = yellow;
                star.rectTransform.anchorMin = star.rectTransform.anchorMax = Vector2.one*.5f;
                star.rectTransform.sizeDelta = Vector2.one*(i==0 ? 76 : 46);
                star.rectTransform.anchoredPosition = new Vector2(i*72,i==0 ? 0 : -11);
                star.rectTransform.localRotation = Quaternion.Euler(0,0,-i*15);
            }
            string titleText=current==Game.MemoryKey || snakeLost ? "Game over" : "VICTORY";
            if(current==Game.Minesweeper && safeOpened<mined.Length-mineCount) titleText=mineHit>=0 ? "Mine hit" : "Time up";
            if (PlayingSpider && SpiderRuns<8) titleText="No moves left";
            if(timedOut) titleText="Time up";
            if(HasArcadeBoard(current) && current!=Game.Sudoku)
                titleText=current==Game.TicTacToe ? (TicWinner(turn) ? (turn==1 ? "X wins" : "O wins") : "Draw") : "Game over";
            if(current==Game.Storage) titleText=gameplayTime>=shelfDeadline ? "Time up" : "Shelves full";
            Label(resultPanel,titleText,58,72,yellow).fontStyle = FontStyle.Bold;
            if(current==Game.TowerStack)
                Label(resultPanel,"Floor "+(floors.Count-1),32,44,Color.white);
            if (PlayingSpider) Label(resultPanel,$"{SpiderRuns}/8   •   {freeClock.text}",29,44,Color.white);
            if(current==Game.Schulte)
                Label(resultPanel,"Time  " + FormatRunTime(scanTimeMs),29,44,Color.white);
            var stats = Row(resultPanel,100);
            var statsLayer = stats.gameObject.AddComponent<Image>();
            DotTile(statsLayer, PageColor, .9f);
            BindTheme(statsLayer, ThemePart.Surface);
            void Stat(string title,int value,bool record = false)
            {
                var column = Stack(stats,null,0);
                column.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                Label(column,title,23,30,new Color32(202,221,255,255));
                bool clock=current is Game.Minesweeper or Game.Quick100 or Game.Sudoku;
                string display=clock ? (value==0 ? "-" : FormatRunTime(value)) : value.ToString();
                var number = Label(column,display,clock ? 32 : 45,54,Color.white);
                number.fontStyle = FontStyle.Bold;
                if (record) BindTheme(number, ThemePart.Edge);
            }
            Stat(current is Game.Minesweeper or Game.Quick100 or Game.Sudoku ? "Time" : current==Game.LiquidSort ? "Pours" : "Score",score);
            Stat("Best",best,record:true);
            FadeIn(resultPanel);
        }

        private void RefreshResultBalances()
        {
            resultGold.text = GoldBalance;
            resultTickets.text = TicketBalance;
        }

        private RectTransform ShowGameResult(string message, int best, out RectTransform actions, out Text reward)
        {
            gameResult = Element("Game result", page);
            gameResult.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            gameResult.gameObject.AddComponent<Image>().color = new Color32(31, 15, 35, 191);
            Stretch(gameResult);
            FitGameVeil(gameResult);
            resultPanel = GamePopup(gameResult, 550);
            var layout = resultPanel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 26, 26);
            layout.spacing = 12;
            var title = Label(resultPanel, message, 38, 58, Ink);
            title.fontStyle = FontStyle.Bold;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 20;
            title.resizeTextMaxSize = 38;
            if (current == Game.Pong)
            {
                title.color=pongLeftPoints>pongRightPoints ? PongPink : PongGold;
                var bar=Row(resultPanel,50);
                Label(bar,pongLeftPoints.ToString(),38,50,PongPink);
                Label(bar,pongRightPoints.ToString(),38,50,PongGold);
            }
            else if (current == Game.DotsAndBoxes)
            {
                title.color = dotScores[1] > dotScores[2] ? DotRed : DotYellow;
                Label(resultPanel,$"{dotScores[1]}  -  {dotScores[2]}",39,54,Color.white);
            }
            else if (current == Game.Klotski) Label(resultPanel, "Best "+SlideMetric(best),29,42,Muted);
            else Label(resultPanel, $"Best {best}", 29, 42, Muted);
            reward = Label(resultPanel, "", 26, 38, Gold);
            actions = Stack(resultPanel, null, 10);
            var buttons = actions.GetComponent<VerticalLayoutGroup>();
            buttons.childAlignment = TextAnchor.UpperCenter;
            buttons.childForceExpandWidth = false;
            return gameResult;
        }

        private void FitGameResult()
        {
            Vector2 available = ((RectTransform)resultPanel.parent).rect.size - new Vector2(28, 24);
            float height = LayoutUtility.GetPreferredHeight(resultPanel);
            if (available.x <= 0 || available.y <= 0 || height <= 0) return;
            float scale = Mathf.Min(1, Mathf.Min(available.x / resultPanel.rect.width, available.y / height));
            resultPanel.localScale = new Vector3(scale, scale, 1);
        }

        // Unity's scoring differs in a few modes. Convert their working scores to comparable rewards.
        private int GoldReward(bool won)
        {
            int difficulty = Mathf.Clamp(level.difficulty, 0, 2);
            float multiplier = 1 + difficulty * .25f;
            return current switch
            {
                Game.Game2048 => Mathf.Min(score / 1000, 100),
                Game.Arrows => won ? Mathf.FloorToInt((score >= 40 ? 60 : score >= 30 ? 40 : score >= 20 ? 25 : 10) * (1 + (level.columns - 6) * .125f)) : 0,
                Game.Balloon => won ? 10 : score * 10 / level.count,
                Game.Rhythm => Mathf.FloorToInt(50f * beatHits / Mathf.Max(1, beatTotal) * (1 + rhythmDifficulty * .25f)),
                Game.Bounce => Mathf.FloorToInt(score / 50f * multiplier),
                Game.BubbleShooter => won ? Mathf.FloorToInt((score >= 900 ? 60 : score >= 600 ? 40 : score >= 300 ? 25 : 10) * multiplier) : score / 40,
                Game.Coreball => (score / Mathf.Max(1, level.goal)) * 10 * (difficulty + 1),
                Game.Dino => score / 50,
                Game.DotsAndBoxes or Game.Gomoku => TableLocal ? 2 : won ? 5 << difficulty : 0,
                Game.FallDown => score / 50,
                Game.FreeCell => score / 100 * (5 + difficulty),
                Game.Klondike => Math.Max(0,(int)(score / 100 * 5 * (1f + difficulty * .5f))),
                Game.Spider => won ? 10 * (difficulty + 1) : SpiderRuns * 13 / 8,
                Game.FruitMerge => score / 20,
                Game.Headcount => Mathf.FloorToInt(score * multiplier / 10f),
                Game.Horse => score / 5,
                Game.Klotski => won ? 5 : 0,
                Game.LiquidSort => won ? 10 * (difficulty + 1) + Mathf.Max(0, level.columns * 3 - puzzleMoves) * 2 : 0,
                Game.MemoryCard => won ? Mathf.Min(100, score / 100) : 0,
                Game.MemoryKey => Mathf.FloorToInt(score * multiplier),
                Game.Minesweeper => won ? Mathf.FloorToInt(40 * Mathf.Clamp01(mineCount / (mineWidth * mineHeight * .35f))) : 0,
                Game.Pong => won ? difficulty == 2 ? 5 : difficulty + 1 : 0,
                Game.Quick100 => won ? Mathf.Clamp((10000 - Mathf.RoundToInt(quickElapsed * 50)) / 1000, 1, 10) * (level.challenge ? 2 : 1) : 0,
                Game.Schulte => won ? Mathf.Clamp(1 + (level.columns - 3) * 2 + score / 1000, 1, 25) : 0,
                Game.SlidingPuzzle => score / 100,
                Game.Snake => score / 2,
                Game.SpinAround => score / 25,
                Game.StepUp => score / 50,
                Game.Storage => Mathf.FloorToInt((score / 100) * (1 + difficulty * 1.5f)),
                Game.Sudoku => won ? difficulty == 0 ? 10 : difficulty == 1 ? 30 : 60 : 0,
                Game.Tetris => level.endless ? score / 200 : Mathf.Min(200, Mathf.FloorToInt(50 * Mathf.Pow(score / 1000f, 1.2f))),
                Game.TicTacToe => won ? 1 : 0,
                Game.TowerStack => score / 25,
                Game.Zuma => score / 50 * (level.endless ? 1 + difficulty * 2 : 5),
                _ => 0
            };
        }
    }
}
