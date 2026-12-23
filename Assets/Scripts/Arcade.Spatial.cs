using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static readonly (int x, int y)[] Directions = { (0,-1), (1,0), (0,1), (-1,0) };
        private sealed class ArrowPath
        {
            public int Direction;
            public List<int> Cells;
            public RectTransform View;
            public CanvasGroup Tint;
            public ArrowStroke Stroke;
            public ArrowMotionPath Route;
            public float Departed, Duration, ImpactTime, Obstacle, Travel;
            public int Revealed;
            public bool HitObstacle;
        }

        [Serializable]
        private sealed class ArrowSave
        {
            public int version, seed, difficulty, moves, pathCount, stage, source;
            public float elapsed;
            public int[] cleared;
        }

#pragma warning disable CS0649 // Populated from the imported Classic packs.
        [Serializable] private sealed class ArrowPack { public ArrowBoard[] boards; }
        [Serializable] private sealed class ArrowBoard
        {
            public int source, width, height;
            public ArrowLine[] paths;
        }
        [Serializable] private sealed class ArrowLine { public int[] cells; }
#pragma warning restore CS0649

        private const int ArrowProgressVersion = 2;
        private const string ArrowDifficultyKey = "arrow.classic.difficulty";
        private static readonly int[] ArrowCounts = { 334, 333, 333 };
        private static string ArrowProgressKey(int difficulty) => "arrow.classic.save." + difficulty;
        private static string ArrowStageKey(int difficulty) => "arrow.classic.stage." + difficulty;
        private static int ArrowStage(int difficulty) =>
            Mathf.Clamp(PlayerPrefs.GetInt(ArrowStageKey(difficulty)), 0, ArrowCounts[difficulty] - 1);
        private ArrowPack arrowPack;
        private int arrowPackIndex = -1;
        private int arrowSize, arrowRows, arrowStage, arrowSource;
        private float arrowCell;
        private ArrowDots arrowDots;
        private readonly List<ArrowPath> arrowPaths = new();
        private int arrowMoves;
        private float arrowHintUntil, arrowBlockedUntil;
        private ArrowPath arrowHint;

        private ArrowBoard GetArrowBoard(int difficulty, int stage)
        {
            if (arrowPackIndex != difficulty)
            {
                var key = "ArcadeLevels/Arrow" + levelSets[Game.Arrows][difficulty].label;
                var asset = Resources.Load<TextAsset>(key);
                var pack = JsonUtility.FromJson<ArrowPack>(asset.text);
                Resources.UnloadAsset(asset);
                if (pack.boards.Length != ArrowCounts[difficulty])
                    throw new InvalidOperationException("Unexpected board count in " + key);
                arrowPack = pack;
                arrowPackIndex = difficulty;
            }
            return arrowPack.boards[stage];
        }

        private void LoadArrowBoard(ArrowBoard data)
        {
            arrowSize = data.width;
            arrowRows = data.height;
            arrowSource = data.source;
            board = new int[arrowSize * arrowRows];
            arrowPaths.Clear();
            foreach (var line in data.paths)
            {
                int delta = line.cells[0] - line.cells[1];
                int direction = delta == -arrowSize ? 0 : delta == 1 ? 1 : delta == arrowSize ? 2 : 3;
                arrowPaths.Add(new ArrowPath { Direction = direction, Cells = new List<int>(line.cells) });
                foreach (int cell in line.cells) board[cell] = arrowPaths.Count;
            }
        }

        private void StartArrows(ArrowSave saved)
        {
            PlayerPrefs.SetInt(ArrowDifficultyKey, levelIndex);
            arrowStage = ArrowStage(levelIndex);
            LoadArrowBoard(GetArrowBoard(levelIndex, arrowStage));
            arrowCell = Mathf.Min(620f / arrowSize, 840f / arrowRows);
            gameContentWidth = arrowCell * arrowSize;
            float height = arrowCell * arrowRows;
            actionField = Element("Arrow playfield", CenteredGameRow(height));
            Size(actionField, gameContentWidth, height);
            actionField.gameObject.AddComponent<RectMask2D>();
            var trail = Element("Cleared cells", actionField);
            Stretch(trail);
            arrowDots = trail.gameObject.AddComponent<ArrowDots>();
            arrowDots.Init(Enumerable.Range(0, board.Length).Select(ArrowPoint).ToArray(), arrowCell);
            arrowMoves = 0;
            arrowHint = null;
            arrowHintUntil = arrowBlockedUntil = 0;
            if (saved != null && saved.stage == arrowStage && saved.source == arrowSource &&
                saved.pathCount == arrowPaths.Count)
            {
                arrowMoves = saved.moves;
                gameplayTime = saved.elapsed;
                score = saved.cleared.Length;
                foreach (int id in saved.cleared)
                    foreach (int cell in arrowPaths[id - 1].Cells)
                    {
                        board[cell] = 0;
                        arrowDots.Reveal(cell, gameplayTime, false);
                    }
            }
            for (int i = 0; i < arrowPaths.Count; i++)
                if (board[arrowPaths[i].Cells[0]] != 0)
                    AddArrowView(arrowPaths[i], i + 1);
            AddHintButton(HighlightArrow, SkyTheme);
            UpdateArrowStatus();
            tick = TickArrows;
            SaveArrowProgress();
        }

        private static ArrowSave ReadArrowProgress(int difficulty)
        {
            string data = PlayerPrefs.GetString(ArrowProgressKey(difficulty));
            if (data.Length == 0) return null;
            try
            {
                var progress = JsonUtility.FromJson<ArrowSave>(data);
                if (progress == null || progress.version != ArrowProgressVersion ||
                    progress.difficulty != difficulty || progress.stage != ArrowStage(difficulty) ||
                    progress.pathCount <= 0 || progress.cleared == null ||
                    progress.moves < progress.cleared.Length || progress.elapsed < 0 ||
                    float.IsNaN(progress.elapsed) || float.IsInfinity(progress.elapsed) ||
                    progress.cleared.Any(id => id < 1 || id > progress.pathCount) ||
                    progress.cleared.Distinct().Count() != progress.cleared.Length)
                    return null;
                return progress;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private void SaveArrowProgress()
        {
            if (!inGame || current != Game.Arrows || level == null || ended || arrowPaths.Count == 0) return;
            var cleared = new List<int>();
            for (int i = 0; i < arrowPaths.Count; i++)
                if (board[arrowPaths[i].Cells[0]] == 0) cleared.Add(i + 1);
            var progress = new ArrowSave
            {
                version = ArrowProgressVersion,
                seed = runSeed,
                stage = arrowStage,
                source = arrowSource,
                difficulty = levelIndex,
                moves = arrowMoves,
                pathCount = arrowPaths.Count,
                elapsed = gameplayTime,
                cleared = cleared.ToArray()
            };
            PlayerPrefs.SetString(ArrowProgressKey(levelIndex), JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        private void AdvanceArrowStage()
        {
            PlayerPrefs.DeleteKey(ArrowProgressKey(levelIndex));
            PlayerPrefs.SetInt(ArrowStageKey(levelIndex), (arrowStage + 1) % ArrowCounts[levelIndex]);
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) ApplyFrameRate();
            AdPauseChanged(paused);
            if (paused && current == Game.BubbleShooter) CancelBubbleAim();
            if (paused && current == Game.FallDown && playInput != null) playInput.Cancel();
            if (paused) { SaveArrowProgress(); SaveBubbleRound(); SaveFreeRound(); SaveKlondikeRound(); SaveSpiderRound(); SaveSlide(); SaveLiquid(); SaveOrchard(); SaveBoardRound(); }
        }

        private void OnApplicationQuit() { StopAdvertising(); ReleaseRewardAd(); SaveArrowProgress(); SaveBubbleRound(); SaveFreeRound(); SaveKlondikeRound(); SaveSpiderRound(); SaveSlide(); SaveLiquid(); SaveOrchard(); SaveBoardRound(); }

        private int ArrowNeighbor(int cell, int direction)
        {
            var (dx, dy) = Directions[direction];
            int x = cell % arrowSize + dx, y = cell / arrowSize + dy;
            return x >= 0 && y >= 0 && x < arrowSize && y < arrowRows ? y * arrowSize + x : -1;
        }

        private bool ArrowOpen(int head, int direction, int ownId)
        {
            for (int next = ArrowNeighbor(head, direction); next >= 0; next = ArrowNeighbor(next, direction))
                if (board[next] != 0 && board[next] != ownId) return false;
            return true;
        }

        private Vector2 ArrowPoint(int cell) => new(
            (cell % arrowSize - (arrowSize - 1) * .5f) * arrowCell,
            ((arrowRows - 1) * .5f - cell / arrowSize) * arrowCell);

        private void AddArrowView(ArrowPath path, int id)
        {
            Color color = PocketColors[(id - 1) % PocketColors.Length];
            path.View = Element("Arrow", actionField);
            Stretch(path.View);
            path.Tint = path.View.gameObject.AddComponent<CanvasGroup>();
            var stroke = path.Stroke = path.View.gameObject.AddComponent<ArrowStroke>();
            stroke.raycastTarget = false;
            stroke.color = color;
            // The pack stores head first. ArrowMotionPath measures travel from the tail.
            var route = new List<Vector2>(path.Cells.Count);
            for (int i = path.Cells.Count - 1; i >= 0; --i)
                route.Add(ArrowPoint(path.Cells[i]) / arrowCell);
            var (dx, dy) = Directions[path.Direction];
            path.Route = new ArrowMotionPath(route, new Vector2(dx, -dy), 0);
            stroke.points = new List<Vector2>(path.Cells.Count + 1);
            stroke.weight = arrowCell * .26f;
            stroke.tipWidth = arrowCell * .83f;
            stroke.tipLength = arrowCell * .79f;
            for (int i = 0; i < path.Cells.Count; i++)
            {
                var hit = Button(path.View, "", () => ReleaseArrow(id), Color.clear, kind: ButtonKind.Piece);
                var target = (RectTransform)hit.transform;
                target.anchorMin = target.anchorMax = Vector2.one * .5f;
                target.anchoredPosition = ArrowPoint(path.Cells[i]);
                target.sizeDelta = Vector2.one * arrowCell;
            }

            DrawArrow(path, 0);
        }

        private void DrawArrow(ArrowPath path, float distance)
        {
            var points = path.Stroke.points;
            path.Route.Slice(distance, points);
            points.Reverse();
            for (int i = 0; i < points.Count; i++) points[i] *= arrowCell;
            path.Stroke.SetVerticesDirty();
        }

        private void SweepArrowDots(ArrowPath path, float distance)
        {
            float start = Mathf.Min(distance, path.Travel), end = Mathf.Max(distance, path.Travel);
            int cell = path.Cells[0];
            for (int step = 1; step <= end; step++)
            {
                cell = ArrowNeighbor(cell, path.Direction);
                if (cell < 0) break;
                if (step >= start && arrowDots.Visible(cell)) arrowDots.Reveal(cell, gameplayTime);
            }
            path.Travel = distance;
        }

        private void UpdateArrowStatus()
        {
            int seconds = Mathf.FloorToInt(gameplayTime);
            string message = gameplayTime < arrowBlockedUntil ? "  ·  Blocked" : "";
            SetGameStatus($"{level.label}  {arrowStage + 1}/{ArrowCounts[levelIndex]}",
                $"{seconds / 60:00}:{seconds % 60:00}  ·  Moves {arrowMoves}{message}");
        }

        private void HighlightArrow()
        {
            if (ended || GameplayPaused || arrowHint != null && gameplayTime < arrowHintUntil) return;
            var candidate = arrowPaths.FirstOrDefault(path =>
            {
                int head = path.Cells[0];
                return path.ImpactTime == 0 && board[head] != 0 && ArrowOpen(head, path.Direction, board[head]);
            });
            if (candidate == null || !SpendHintTicket()) return;
            ClearArrowHint();
            arrowHint = candidate;
            arrowHintUntil = gameplayTime + 1.4f;
            arrowHint.Tint.alpha = .5f;
        }

        private void ClearArrowHint()
        {
            if (arrowHint == null) return;
            arrowHint.Tint.alpha = 1;
            arrowHint = null;
        }

        private void ReleaseArrow(int id)
        {
            if (ended || GameplayPaused) return;
            var path = arrowPaths[id - 1];
            if (board[path.Cells[0]] == 0 || path.ImpactTime > 0) return;
            ClearArrowHint();
            arrowMoves++;
            if (!ArrowOpen(path.Cells[0], path.Direction, id))
            {
                arrowBlockedUntil = gameplayTime + 1;
                UpdateArrowStatus();
                int steps = 1;
                for (int cell = ArrowNeighbor(path.Cells[0], path.Direction);
                     cell >= 0 && board[cell] == 0; cell = ArrowNeighbor(cell, path.Direction))
                    steps++;
                // Allow for the half-head in front of the center of the leading cell.
                path.HitObstacle = false;
                path.Obstacle = steps - .12f - path.Stroke.tipLength * .5f / arrowCell;
                path.ImpactTime = Mathf.Clamp(.14f + path.Obstacle * .035f, .18f, .48f);
                path.Departed = gameplayTime;
                PlayGameSound("crunch", .5f);
                return;
            }

            foreach (int cell in path.Cells) board[cell] = 0;
            foreach (var button in path.View.GetComponentsInChildren<Button>()) button.gameObject.SetActive(false);
            path.View.SetAsLastSibling();
            PlayGameSound("pop");
            path.Departed = gameplayTime;
            path.Duration = Mathf.Clamp(.45f + path.Route.Length * .018f, .6f, 1.15f);
            score++;
            UpdateArrowStatus();
        }

        private void TickArrows()
        {
            if (arrowHint != null && gameplayTime >= arrowHintUntil) ClearArrowHint();
            UpdateArrowStatus();
            bool moving = false;
            foreach (var path in arrowPaths)
            {
                if (path.View == null) continue;
                if (path.Duration == 0 && path.ImpactTime == 0) continue;
                float elapsed = gameplayTime - path.Departed;
                if (path.ImpactTime > 0)
                {
                    float impact = path.ImpactTime;
                    if (!path.HitObstacle && elapsed >= impact)
                    {
                        SweepArrowDots(path, path.Obstacle);
                        path.HitObstacle = true;
                    }
                    float offset = elapsed < impact
                        ? path.Obstacle * Mathf.SmoothStep(0, 1, elapsed / impact)
                        : path.Obstacle * (1 - Mathf.SmoothStep(0, 1, (elapsed - impact) / .28f));
                    SweepArrowDots(path, offset);
                    DrawArrow(path, offset);
                    if (elapsed >= impact + .28f) path.ImpactTime = 0;
                    continue;
                }
                float t = Mathf.Clamp01(elapsed / path.Duration);
                float distance = (path.Route.Length + Mathf.Max(arrowSize, arrowRows) + 3) * t * t * (2 - t);
                while (path.Revealed < path.Cells.Count && path.Revealed < distance)
                {
                    arrowDots.Reveal(path.Cells[path.Cells.Count - 1 - path.Revealed], gameplayTime);
                    path.Revealed++;
                }
                SweepArrowDots(path, distance);
                if (t >= 1)
                {
                    path.View.gameObject.SetActive(false);
                    Destroy(path.View.gameObject);
                    path.View = null;
                    continue;
                }
                DrawArrow(path, distance);
                path.Tint.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.82f, 1, t));
                moving = true;
            }
            arrowDots.Advance(gameplayTime);
            if (!moving && score == arrowPaths.Count) Finish($"{score} arrows freed", won: true);
        }
    }
}
