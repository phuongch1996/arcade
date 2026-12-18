using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int[] board;
        private RectTransform boardView;
        private int tileSize;
        private RectTransform tiles2048;
        private RectTransform[] numberViews;
        private float numberSide;
        private const float NumberGap = 7;
        private Coroutine numberSlide;
        private Vector2Int nextNumberMove;

        private Color NumberColor(int n) => n switch
        {
            0 => Panel,
            2 => new Color32(255,249,135,255),
            4 => new Color32(255,163,66,255),
            8 => new Color32(255,96,68,255),
            16 => new Color32(255,70,91,255),
            32 => new Color32(199,106,255,255),
            64 => new Color32(98,138,255,255),
            128 => PocketColors[0],
            256 => PocketColors[5],
            512 => PocketColors[2],
            1024 => new Color32(255,115,0,255),
            _ => new Color32(252,248,0,255)
        };

        private void Start2048() => Begin2048(level.columns);

        private void Begin2048(int size)
        {
            Clear(body);
            Clear(controls);
            tileSize = size;
            numberSlide = null;
            nextNumberMove = Vector2Int.zero;
            board = new int[size * size];
            Spawn2048();
            Spawn2048();
            AddUndoRow(row: AddHudActionRow());
            numberSide = 532f / size;
            boardView = Grid(body, size, size, numberSide, NumberGap);
            boardView.gameObject.AddComponent<ArcadeSwipe>().Move = (_, x, y) => Move2048(x, y);
            for (int i = 0; i < board.Length; i++) MakeNumberTile(boardView, 0);
            tiles2048 = Element("Moving tiles", boardView);
            Stretch(tiles2048);
            tiles2048.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            numberViews = new RectTransform[board.Length];
            Draw2048();
            tick = () => ReadDirections(Move2048);
        }

        private static void ReadDirections(Action<int, int> move)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)) move(-1, 0);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) move(1, 0);
            else if (Input.GetKeyDown(KeyCode.UpArrow)) move(0, -1);
            else if (Input.GetKeyDown(KeyCode.DownArrow)) move(0, 1);
        }

        private int Spawn2048()
        {
            var empty = Enumerable.Range(0, board.Length).Where(i => board[i] == 0).ToArray();
            if (empty.Length == 0) return -1;
            int cell = empty[random.Next(empty.Length)];
            board[cell] = random.Next(10) == 0 ? 4 : 2;
            return cell;
        }

        private void Draw2048()
        {
            SetGameStatus(score.ToString(), $"Best {PlayerPrefs.GetInt(LevelScoreKey())}   ·   Largest {board.Max()}");
            DrawNumberTiles(board);
        }

        private RectTransform MakeNumberTile(Transform parent, int value)
        {
            var tile = Button(parent, value == 0 ? "" : value.ToString(), null, NumberColor(value),
                tileSize > 5 ? 26 : 39, ButtonKind.Piece);
            tile.image.sprite = LoadArt("Pocket/Tile");
            tile.image.type = Image.Type.Simple;
            if (value > 0) tile.GetComponentInChildren<Text>().color = Background;
            return (RectTransform)tile.transform;
        }

        private Vector2 NumberPoint(int cell) => BoardPoint(tileSize, numberSide + NumberGap, cell % tileSize, cell / tileSize);

        private void DrawNumberTiles(int[] values)
        {
            Clear(tiles2048);
            Array.Clear(numberViews, 0, numberViews.Length);
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == 0) continue;
                var tile = MakeNumberTile(tiles2048, values[i]);
                tile.sizeDelta = Vector2.one * numberSide;
                tile.anchoredPosition = NumberPoint(i);
                numberViews[i] = tile;
            }
        }

        private void Move2048(int dx, int dy)
        {
            if (ended || GameplayPaused) return;
            if (numberSlide != null)
            {
                nextNumberMove = new Vector2Int(dx, dy);
                return;
            }
            var previous = (int[])board.Clone();
            var paths = new List<(int from, int to)>();
            var mergedCells = new List<int>();
            bool moved = false;
            int priorScore = score;
            int last = tileSize - 1;
            for (int line = 0; line < tileSize; line++)
            {
                int first = dx == 0 ? line + (dy < 0 ? 0 : last * tileSize) : line * tileSize + (dx < 0 ? 0 : last);
                int step = dx == 0 ? -dy * tileSize : -dx;
                var tiles = new List<int>();
                for (int i = 0; i < tileSize; i++)
                    if (previous[first + i * step] != 0) tiles.Add(first + i * step);
                var merged = new List<int>();
                for (int i = 0; i < tiles.Count; i++)
                {
                    int target = first + merged.Count * step;
                    int value = previous[tiles[i]];
                    paths.Add((tiles[i], target));
                    if (i + 1 < tiles.Count && value == previous[tiles[i + 1]])
                    {
                        i++;
                        paths.Add((tiles[i], target));
                        mergedCells.Add(target);
                        value *= 2;
                        score += value;
                    }
                    merged.Add(value);
                }
                for (int i = 0; i < tileSize; i++)
                {
                    int index = first + i * step;
                    int value = i < merged.Count ? merged[i] : 0;
                    moved |= board[index] != value;
                    board[index] = value;
                }
            }
            if (!moved) return;
            RememberMove(() =>
            {
                if (numberSlide != null) StopCoroutine(numberSlide);
                numberSlide = null;
                nextNumberMove = Vector2Int.zero;
                board = previous;
                score = priorScore;
                Draw2048();
            });
            PlayGameSound(score > priorScore ? "crunch" : "slide_down");
            int spawned = Spawn2048();
            bool canMove = board.Any(n => n == 0);
            for (int i = 0; i < board.Length && !canMove; i++)
                canMove = (i % tileSize < last && board[i] == board[i + 1]) ||
                    (i / tileSize < last && board[i] == board[i + tileSize]);
            DrawNumberTiles(previous);
            numberSlide = StartCoroutine(AnimateNumberMove(paths, mergedCells, spawned, canMove));
        }

        private IEnumerator AnimateNumberMove(List<(int from, int to)> paths, List<int> merged, int spawned, bool canMove)
        {
            const float duration = .12f;
            float start = gameplayTime;
            while (gameplayTime < start + duration)
            {
                float progress = Mathf.SmoothStep(0, 1, (gameplayTime - start) / duration);
                foreach (var (from, to) in paths)
                    numberViews[from].anchoredPosition = Vector2.LerpUnclamped(NumberPoint(from), NumberPoint(to), progress);
                yield return null;
            }

            Draw2048();
            foreach (int cell in merged) PlayScaleFeedback(numberViews[cell], 1.16f, .15f);
            if (spawned >= 0) PlayScaleFeedback(numberViews[spawned], .65f, .15f);
            numberSlide = null;
            var queued = nextNumberMove;
            nextNumberMove = Vector2Int.zero;
            if (!canMove) Finish($"Board full. Score {score}");
            else if (queued != Vector2Int.zero) Move2048(queued.x, queued.y);
        }

        private int computerLevel;
        private int turn;
        private int TicHuman => level.second ? 2 : 1;
        private CellView[] ticCells;
        private static readonly int[][] WinningLines =
        {
            new[] { 0,1,2 }, new[] { 3,4,5 }, new[] { 6,7,8 },
            new[] { 0,3,6 }, new[] { 1,4,7 }, new[] { 2,5,8 },
            new[] { 0,4,8 }, new[] { 2,4,6 }
        };

        private void StartTicTacToe()
        {
            computerLevel = level.difficulty;
            board = new int[9];
            turn = 1;
            MakeActionField(486, Panel, 486);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape("Vertical line", Muted, 4, 438, side * 81, 0);
                Shape("Horizontal line", Muted, 438, 4, 0, side * 81);
            }
            ticCells = MakeFieldCells(3, 3, 162, 0, MakeTicMove, 59);
            AddUndoRow();
            if (computerLevel != 3 && level.second) PlayTicBot();
            DrawTicTacToe();
        }

        private void DrawTicTacToe()
        {
            SetGameStatus($"{(turn == 1 ? "X" : "O")} to play", new[] { "Easy", "Medium", "Hard", "Two players" }[computerLevel]);
            for (int i = 0; i < 9; i++)
            {
                int mark = board[i];
                var cell = ticCells[i];
                bool placed = mark > 0 && (cell.Icon == null || !cell.Icon.enabled);
                var color = mark == 1 ? Coral : Accent;
                string key = mark == 0 ? null : mark == 1 ? "Pieces/TicCross" : "Pieces/TicRing";
                Paint(cell, Color.clear, mark == 0 ? "" : mark == 1 ? "X" : "O");
                PaintIcon(cell, key, color);
                cell.Text.enabled = cell.Icon == null || !cell.Icon.enabled;
                cell.Text.color = color;
                if (cell.Icon != null)
                {
                    cell.Icon.rectTransform.offsetMin = Vector2.one * 31;
                    cell.Icon.rectTransform.offsetMax = -Vector2.one * 31;
                    if (placed) PlayScaleFeedback(cell.Icon.rectTransform, .6f, .15f);
                }
            }
        }

        private void MakeTicMove(int cell)
        {
            if (ended || board[cell] != 0 || computerLevel != 3 && turn != TicHuman) return;
            var previous = (int[])board.Clone();
            int previousTurn = turn;
            RememberMove(() =>
            {
                board = previous;
                turn = previousTurn;
                DrawTicTacToe();
            });
            board[cell] = turn;
            if (TicResult()) return;
            turn = 3 - turn;
            if (computerLevel != 3 && PlayTicBot()) return;
            DrawTicTacToe();
        }

        private bool PlayTicBot()
        {
            var available = Enumerable.Range(0, 9).Where(i => board[i] == 0).ToArray();
            int choice = available.Length == 9 || computerLevel == 0 || computerLevel == 1 && random.Next(2) == 0
                ? available[random.Next(available.Length)]
                : available.OrderByDescending(i => TicMoveRating(i, turn, 0)).First();
            board[choice] = turn;
            if (TicResult()) return true;
            turn = TicHuman;
            return false;
        }

        private bool TicResult()
        {
            if (!TicWinner(turn) && board.Any(value => value == 0)) return false;
            DrawTicTacToe();
            if (TicWinner(turn))
            {
                score = computerLevel == 3 || turn == TicHuman ? 1 : 0;
                Finish(turn == 1 ? "X wins" : "O wins", score > 0);
            }
            else Finish("Draw");
            return true;
        }

        private bool TicWinner(int player) =>
            WinningLines.Any(line => board[line[0]] == player && board[line[1]] == player && board[line[2]] == player);

        private int TicMoveRating(int cell, int player, int depth)
        {
            board[cell] = player;
            int result = 0;
            if (TicWinner(player)) result = 10 - depth;
            else
            {
                int best = int.MinValue;
                for (int i = 0; i < board.Length; i++)
                    if (board[i] == 0) best = Math.Max(best, -TicMoveRating(i, 3 - player, depth + 1));
                if (best != int.MinValue) result = best;
            }
            board[cell] = 0;
            return result;
        }
    }
}

