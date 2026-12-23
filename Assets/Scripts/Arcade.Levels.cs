using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
#pragma warning disable CS0649 // Level data is assigned by JsonUtility.
        [Serializable]
        private sealed class LevelPreset
        {
            public string label, record;
            public int columns, rows, difficulty, count, initial, goal, content;
            public float seconds, speed;
            public bool endless, challenge, local, second, aim;

            public LevelPreset Copy() => (LevelPreset)MemberwiseClone();
        }

        [Serializable]
        private sealed class LevelSet
        {
            public string game, sourceId;
            public LevelPreset[] presets;
        }

        [Serializable]
        private sealed class LevelBook
        {
            public LevelSet[] games;
            public RhythmTrack[] rhythmTracks;
            public ZumaRoute[] zumaRoutes;
        }

        [Serializable]
        private sealed class RhythmTrack
        {
            public string audio, chart;
            public string artist, source, license;
            public float bpm;
            public int leadBeats;
        }

        [Serializable]
        private sealed class ZumaRoute
        {
            public Vector2[] points;
        }
#pragma warning restore CS0649

        private LevelBook levelBook;
        private Dictionary<Game, LevelPreset[]> levelSets;
        private LevelPreset level;
        private int levelIndex, runSeed;
        private readonly System.Random seedSource = new();

        private void LoadLevelSets()
        {
            var file = Resources.Load<TextAsset>("ArcadeLevels/LevelSets");
            levelBook = file == null ? null : JsonUtility.FromJson<LevelBook>(file.text);
            levelSets = new Dictionary<Game, LevelPreset[]>();
            if (levelBook?.games != null)
                foreach (var set in levelBook.games)
                {
                    if (!Enum.TryParse(set.game, out Game id) || string.IsNullOrEmpty(set.sourceId) ||
                        set.presets == null || set.presets.Length == 0)
                        throw new InvalidOperationException($"Invalid level set for {set.game}");
                    levelSets.Add(id, set.presets);
                }
            if (levelSets.Count != GameCount)
                throw new InvalidOperationException("The level catalog must cover all games.");
            if (levelBook.rhythmTracks?.Length != 7 || levelBook.zumaRoutes?.Length != 3)
                throw new InvalidOperationException("The custom content counts do not match the level catalog.");
        }

        private void ResetGamePage(Game game)
        {
            StopAllCoroutines();
            StopGameAudio();
            captureBoard = null;
            current = game;
            SetGameMusicLevel(game);
            inGame = true;
            ended = false;
            score = 0;
            undoHistory.Clear();
            undoButton = null;
            // A resumed board keeps the original payout even after returning to Home.
            usedRevive = restoringBoard?.revived ?? false;
            goldPaidThisRun = Math.Max(0, restoringBoard?.paid ?? 0);
            gameplayTime = 0;
            tick = null;
            BuildPage(true);
        }

        private void ChooseLevel(Game game)
        {
            SaveArrowProgress();
            SaveBubbleRound();
            SaveFreeRound();
            SaveKlondikeRound(); SaveSpiderRound();
            SaveSlide(); SaveLiquid();
            SaveOrchard(); SaveBoardRound();
            if (levelSets == null) LoadLevelSets();
            var list = levelSets[game];
            var wellHud = game == Game.FallDown && inGame && current == game && level != null
                ? (score.ToString(),statusDetail.text) : default;
            collapseRequested = true;
            level = null;
            if (game == Game.Rhythm)
            {
                BeginLevel(game, Mathf.Clamp(PlayerPrefs.GetInt("beat.song"), 0, list.Length - 1), seedSource.Next());
                return;
            }
            if (game == Game.FruitMerge)
            {
                ResetGamePage(game);
                ShowOrchardOptions();
                return;
            }
            if (HasArcadeBoard(game))
            {
                ResetGamePage(game);
                ShowArcadeOptions(game,list);
                return;
            }
            if (!HasLevelChoices(game))
            {
                BeginLevel(game, 0, seedSource.Next());
                return;
            }
            ResetGamePage(game);
            if (game == Game.Pong) { ShowPongOptions(); return; }
            if (game == Game.Minesweeper) { ShowMineOptions(); return; }
            if (game == Game.Snake) { ShowSnakeOptions(list); return; }
            if (game == Game.SlidingPuzzle) { ShowOrbOptions(); return; }
            if (game == Game.Schulte) { ShowScanOptions(list); return; }
            if (game == Game.Quick100) { ShowQuickOptions(); return; }
            if (game == Game.MemoryKey) { ShowKeyOptions(); return; }
            if (game == Game.MemoryCard) { ShowPairOptions(); return; }
            if (game == Game.LiquidSort) { ShowLiquidOptions(); return; }
            if (game == Game.Klotski) { ShowSlideOptions(); return; }
            if (game is Game.FreeCell or Game.Klondike or Game.Spider)
            {
                ShowSolitaireOptions();
                return;
            }
            if (game == Game.FallDown)
            {
                ShowWellOptions(wellHud);
                return;
            }
            if (game == Game.BubbleShooter)
            {
                ShowBubbleOptions();
                return;
            }
            if (game == Game.Horse)
            {
                ShowHoofbeatOptions();
                return;
            }
            if (game == Game.Headcount)
            {
                ShowHeadcountOptions();
                return;
            }
            if (game == Game.Gomoku)
            {
                ShowGomokuOptions(list);
                return;
            }
            if (game == Game.DotsAndBoxes)
            {
                ShowDotOptions(list);
                return;
            }
            FadeIn(body);
            var entry = Array.Find(Catalog, item => item.Id == game);
            status.text = entry.Title;
            var tint = GameTheme;
            if (game == Game.Arrows)
            {
                AddArrowOptions(list);
                return;
            }
            int firstExtra = 0;
            if (list.Length >= 3 && list[0].label == "Easy" && list[1].label == "Medium" && list[2].label == "Hard")
            {
                var difficulty = AddDifficultySlider();
                Button(Row(body, 72), "Start", () => SelectPreset((int)difficulty.value),
                    LimeTheme, 28, icon: "UI/right_48");
                firstExtra = 3;
            }
            for (int i = firstExtra; i < list.Length; i++)
            {
                int index = i;
                AddModeChoice(list[i].label, () => SelectPreset(index));
            }
            void AddModeChoice(string label, Action select)
            {
                var row = Row(body, 72);
                Button(row, label, select, tint, 27, ButtonKind.Choice, "UI/right_24");
            }

            void SelectPreset(int index) => BeginLevel(game, index, seedSource.Next());
        }

        private bool HasLevelChoices(Game game) =>
            game is Game.SlidingPuzzle or Game.DotsAndBoxes or Game.TowerStack || levelSets[game].Length > 1;

        private void BeginLevel(Game game, int index, int seed) =>
            PlayConfiguredLevel(game, index, seed, levelSets[game][index]);

        private void PlayConfiguredLevel(Game game, int index, int seed, LevelPreset preset, ArrowSave arrowSave = null)
        {
            levelIndex = index;
            runSeed = seed;
            level = preset;
            random = new System.Random(runSeed);
            adSchedule?.BeginRound();
            ResetGamePage(game);
            OpenGameplay(game, arrowSave);
            FadeIn(body);
        }

        private void RestartLevel(bool newSeed)
        {
            if (level == null) ChooseLevel(current);
            else PlayConfiguredLevel(current, levelIndex, newSeed ? seedSource.Next() : runSeed, level);
        }

        private string LevelScoreKey()
        {
            if (current == Game.Sudoku) return "time.Sudoku."+levelIndex;
            if (current == Game.Minesweeper) return $"time.Minesweeper.{level.rows}.{level.count}.{(int)level.seconds}";
            if (current == Game.Schulte) return ScanScoreKey(level.columns);
            if (current == Game.Quick100) return $"time.Quick100.{level.challenge}.{level.goal}.{(int)level.seconds}";
            if (current == Game.MemoryCard) return "score.MemoryCard.pairs";
            if (current == Game.LiquidSort) return LiquidKey(levelIndex)+".best";
            if (current == Game.Klotski) return SlideKey(level)+".best";
            string key = "score." + current;
            if (current == Game.TowerStack) return key+".rules2";
            if (current == Game.Snake) return SnakeRecord(levelIndex);
            if (current == Game.SlidingPuzzle) return OrbScoreKey;
            if (current == Game.Storage) return ShelfScoreKey(levelIndex);
            if (current is Game.Bounce or Game.FallDown or Game.Tetris
                or Game.Zuma) key += ".rules2";
            if (current == Game.Game2048) return level.columns == 4 ? key : key + "." + level.columns;
            if (current == Game.Rhythm) return key + ".cube." + levelBook.rhythmTracks[level.content].audio + ".chart." + rhythmDifficulty;
            if (current == Game.FreeCell && level.difficulty == 1) return key;
            if (!string.IsNullOrEmpty(level.record)) return key + level.record;
            return levelSets[current].Length == 1 ? key : key + ".level." + levelIndex;
        }
    }
}
