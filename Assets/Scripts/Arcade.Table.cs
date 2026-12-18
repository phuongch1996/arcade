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
        private int gomokuSize, dotSize;
        private Image[] dotMarks;
        private bool TableLocal => level.local;
        private int TableHuman => level.second ? 2 : 1;
        private int tableTurn, tableMoves;
        private readonly int[] dotScores = new int[3];
        private static readonly (int dx, int dy)[] Lines = { (1,0), (0,1), (1,1), (1,-1) };

        private bool IsDotEdge(int i) => ((i % dotSize + i / dotSize) & 1) == 1;
        private bool IsDotBox(int i) => ((i % dotSize) & 1) != 0 && ((i / dotSize) & 1) != 0;

        private void PlayDots(int at)
        {
            if (ended || GameplayPaused || !IsDotEdge(at) || board[at] > 0 || !TableLocal && tableTurn != TableHuman) return;
            var previous = (int[])board.Clone();
            var points = (int[])dotScores.Clone();
            int previousTurn = tableTurn;
            RememberMove(() =>
            {
                board = previous;
                Array.Copy(points, dotScores, points.Length);
                tableTurn = previousTurn;
                DrawDots();
            });
            TakeEdge(at);
            if (!ended) DrawDots();
        }

        private void TickDotBot()
        {
            if (tableTurn == TableHuman || gameplayTime < dotBotAt) return;
            var options = Enumerable.Range(0,board.Length).Where(i => IsDotEdge(i) && board[i] == 0);
            if (level.difficulty > 0) options = options.OrderByDescending(DotEdgeRating).ThenBy(_ => random.Next());
            else options = options.OrderBy(_ => random.Next());
            TakeEdge(options.First());
            if (!ended) DrawDots();
        }

        private int DotEdgeRating(int at)
        {
            int rating = 0;
            foreach (int box in Adjacent(at, dotSize, dotSize).Where(IsDotBox))
            {
                int occupied = Adjacent(box, dotSize, dotSize).Count(edge => board[edge] > 0);
                if (occupied == 3) rating += 100;
                else if (occupied == 2 && level.difficulty == 2) rating -= 10;
            }
            return rating;
        }

        private void TakeEdge(int at)
        {
            board[at] = tableTurn;
            int earned = 0;
            foreach (int box in Adjacent(at, dotSize, dotSize).Where(IsDotBox))
            {
                if (board[box] != 0 || Adjacent(box, dotSize, dotSize).Any(edge => board[edge] == 0)) continue;
                board[box] = tableTurn;
                earned++;
            }
            dotScores[tableTurn] += earned;
            if (earned == 0) tableTurn = 3 - tableTurn;
            if (dotScores[1] + dotScores[2] != level.columns * level.columns) return;
            DrawDots();
            score = dotScores[TableLocal ? 1 : TableHuman];
            Finish(dotScores[1] == dotScores[2] ? "Draw" : dotScores[1] > dotScores[2] ? "Red wins" : "Yellow wins",
                dotScores[TableHuman] > dotScores[3 - TableHuman]);
        }

        private const int LudoSize = 15;
        private static readonly (int x, int y)[] Track =
        {
            (6,0),(6,1),(6,2),(6,3),(6,4),(6,5),(5,6),(4,6),(3,6),(2,6),(1,6),(0,6),
            (0,7),(0,8),(1,8),(2,8),(3,8),(4,8),(5,8),(6,9),(6,10),(6,11),(6,12),(6,13),(6,14),
            (7,14),(8,14),(8,13),(8,12),(8,11),(8,10),(8,9),(9,8),(10,8),(11,8),(12,8),(13,8),(14,8),
            (14,7),(14,6),(13,6),(12,6),(11,6),(10,6),(9,6),(8,5),(8,4),(8,3),(8,2),(8,1),(8,0),(7,0)
        };
        private static readonly string[] LudoColors = { "Teal", "Rose", "Amber", "Blue" };
        private int[][] ludoPawns;
        private int[] ludoSeats;
        private int ludoSeat, ludoRoll;
        private bool ludoWaiting;
        private bool LudoCurrentIsBot => (level.players & (1 << ludoSeats[ludoSeat])) == 0;
        private RectTransform ludoActions, ludoPieces;
        private const float LudoUnit = 39;

        private void StartLudo()
        {
            Clear(body);
            Clear(controls);
            ludoSeats = new[] { 0, 1, 2, 3 };
            ludoPawns = Enumerable.Range(0, 4).Select(_ => new[] { -1,-1,-1,-1 }).ToArray();
            ludoSeat = ludoRoll = 0;
            ludoWaiting = false;
            MakeActionField(LudoSize * LudoUnit, new Color32(23, 34, 46, 255), LudoSize * LudoUnit);
            DrawLudoBoard();
            ludoPieces = Element("Pawns", actionField);
            Stretch(ludoPieces);
            ludoActions = Stack(controls, null, 8);
            DrawLudo();
        }

        private static int TrackIndex(int player, int progress) => (1 + player * 13 + progress) % 52;
        private static (int x, int y) HomeLane(int player, int progress)
        {
            int step = progress - 50;
            return player switch
            {
                0 => (7, step), 1 => (step, 7), 2 => (7, 14 - step), _ => (14 - step, 7)
            };
        }

        private static (int x, int y) HomeBase(int player, int pawn)
        {
            int x = player is 0 or 1 ? 2 : 11, y = player is 0 or 3 ? 2 : 11;
            return (x + pawn % 2, y + pawn / 2);
        }

        private bool IsSafeLudo(int track) => level.safe && track % 13 is 1 or 8;

        private bool CanLudoMove(int color, int pawn)
        {
            int progress = ludoPawns[color][pawn];
            if (progress < 0) return (level.startDice & (1 << (ludoRoll - 1))) != 0;
            int next = progress + ludoRoll;
            if (next > 56) return false;
            if (!level.jump)
                for (int at = progress + 1; at < next && at < 51; at++)
                {
                    int crossed = TrackIndex(color, at);
                    if (ludoSeats.Any(p => ludoPawns[p].Any(x => x >= 0 && x < 51 && TrackIndex(p, x) == crossed)))
                        return false;
                }
            if (next >= 51) return true;
            int track = TrackIndex(color, next);
            if (IsSafeLudo(track)) return true;
            return !ludoSeats.Any(p => p != color &&
                ludoPawns[p].Count(x => x >= 0 && x < 51 && TrackIndex(p, x) == track) >= (level.crash ? 2 : 1));
        }

        private void RollLudo()
        {
            if (ended || ludoRoll != 0 || ludoWaiting) return;
            ludoRoll = random.Next(1, 7);
            PlayGameSound("card", .55f);
            int color = ludoSeats[ludoSeat];
            if (Enumerable.Range(0, 4).Any(i => CanLudoMove(color, i)))
            {
                DrawLudo();
                return;
            }
            ludoWaiting = true;
            DrawLudo();
            StartCoroutine(LudoPass());
        }

        private IEnumerator LudoPass()
        {
            yield return WaitForGameplay(.8f);
            EndLudoTurn(false);
        }

        private void MoveLudoPawn(int pawn)
        {
            if (ended || ludoRoll == 0 || ludoWaiting) return;
            int color = ludoSeats[ludoSeat];
            if (!CanLudoMove(color, pawn)) return;
            int progress = ludoPawns[color][pawn];
            int next = progress < 0 ? 0 : progress + ludoRoll;
            ludoPawns[color][pawn] = next;
            ludoTravel = (color, pawn, progress, next);
            if (next < 51 && level.crash)
            {
                int track = TrackIndex(color, next);
                if (!IsSafeLudo(track))
                    foreach (int other in ludoSeats.Where(other => other != color))
                        for (int i = 0; i < 4; i++)
                        {
                            int rival = ludoPawns[other][i];
                            if (rival >= 0 && rival < 51 && TrackIndex(other, rival) == track)
                                ludoPawns[other][i] = -1;
                        }
            }
            if (ludoPawns[color].All(n => n == 56))
            {
                score = LudoCurrentIsBot ? 0 : 1;
                DrawLudo();
                Finish($"{LudoColors[color]} wins", score > 0);
                return;
            }
            EndLudoTurn(ludoRoll == 6);
        }

        private void EndLudoTurn(bool extra)
        {
            ludoWaiting = false;
            ludoRoll = 0;
            if (!extra) ludoSeat = (ludoSeat + 1) % ludoSeats.Length;
            DrawLudo();
        }

        private IEnumerator LudoComputer()
        {
            int nextRoll = ludoRoll;
            yield return WaitForGameplay(.65f);
            if (ended || !LudoCurrentIsBot || nextRoll != ludoRoll) yield break;
            ludoWaiting = false;
            if (ludoRoll == 0) RollLudo();
            else
            {
                int color = ludoSeats[ludoSeat];
                var options = Enumerable.Range(0, 4).Where(i => CanLudoMove(color, i)).ToArray();
                if (options.Length > 0)
                    MoveLudoPawn(options.OrderByDescending(i => ludoPawns[color][i] == -1 ? 70 : ludoPawns[color][i]).First());
            }
        }

        private void DrawLudoBoard()
        {
            for (int color = 0; color < LudoColors.Length; color++)
            {
                bool active = ludoSeats.Contains(color);
                var (x, y) = HomeBase(color, 0);
                var yard = BoardPoint(LudoSize, LudoUnit, x < 6 ? 2 : 12, y < 6 ? 2 : 12);
                yard.x += x < 6 ? LudoUnit * .5f : -LudoUnit * .5f;
                yard.y += y < 6 ? -LudoUnit * .5f : LudoUnit * .5f;
                Color tint = active ? GameColors[color] : Tile;
                Shape("Yard", Color.Lerp(Background, tint, .43f), 6 * LudoUnit - 4, 6 * LudoUnit - 4, yard.x, yard.y);
                for (int pawn = 0; pawn < 4; pawn++)
                {
                    var home = HomeBase(color, pawn);
                    var point = BoardPoint(LudoSize, LudoUnit, home.x, home.y);
                    Shape("Pawn spot", tint, 28, 28, point.x, point.y, "UI/circle_96");
                }
                for (int i = 51; i <= 56; i++)
                {
                    var lane = HomeLane(color, i);
                    var point = BoardPoint(LudoSize, LudoUnit, lane.x, lane.y);
                    Shape("Home lane", Color.Lerp(Background, tint, .69f), LudoUnit - 2, LudoUnit - 2, point.x, point.y);
                }
            }
            foreach (var (cell, index) in Track.Select((cell, index) => (cell, index)))
            {
                var point = BoardPoint(LudoSize, LudoUnit, cell.x, cell.y);
                Shape("Track cell", IsSafeLudo(index) ? Tile : Panel, LudoUnit - 2, LudoUnit - 2, point.x, point.y);
                if (IsSafeLudo(index)) Shape("Safe square", Muted, 17, 17, point.x, point.y, "UI/star_48");
            }
            Shape("Finish", Ink, LudoUnit - 2, LudoUnit - 2, 0, 0, "UI/star_48");
        }

        private (int color, int pawn, int start, int end)? ludoTravel;

        private (int x, int y) LudoPosition(int color, int pawn, int progress) =>
            progress < 0 ? HomeBase(color, pawn) : progress >= 51 ? HomeLane(color, progress) : Track[TrackIndex(color, progress)];

        private void DrawLudo()
        {
            var travel = ludoTravel;
            ludoTravel = null;
            Clear(ludoPieces);
            var pawns = new List<(int x, int y, int color, int pawn)>();
            foreach (int color in ludoSeats)
            for (int pawn = 0; pawn < 4; pawn++)
            {
                int progress = ludoPawns[color][pawn];
                if (progress == 56) continue;
                var (x, y) = LudoPosition(color, pawn, progress);
                pawns.Add((x, y, color, pawn));
            }
            foreach (var group in pawns.GroupBy(p => (p.x, p.y)))
            {
                var point = BoardPoint(LudoSize, LudoUnit, group.Key.x, group.Key.y);
                int i = 0;
                int count = group.Count();
                foreach (var pawn in group)
                {
                    var image = Art(ludoPieces, "Pieces/LudoPawn");
                    var rect = image.rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                    float size = count == 1 ? 34 : count <= 4 ? 19 : 14;
                    int across = count == 1 ? 1 : Mathf.CeilToInt(Mathf.Sqrt(count));
                    rect.sizeDelta = Vector2.one * size;
                    rect.anchoredPosition = point + new Vector2(i % across - (across - 1) * .5f,
                        (across - 1) * .5f - i / across) * (size * .9f);
                    image.color = GameColors[pawn.color];
                    var marker = Label(rect, ((char)('A' + pawn.pawn)).ToString(), count == 1 ? 15 : 10, -1, Background);
                    Stretch(marker.rectTransform);
                    if (travel is { } move && pawn.color == move.color && pawn.pawn == move.pawn)
                        StartCoroutine(AnimateLudoPawn(rect, move.color, move.pawn, move.start, move.end));
                    i++;
                }
            }
            Clear(ludoActions);
            int turnColor = ludoSeats[ludoSeat];
            int finished = ludoPawns[turnColor].Count(n => n == 56);
            SetGameStatus(LudoColors[turnColor], $"Home {finished}/4" + (ludoRoll > 0 ? $"   ·   Rolled {ludoRoll}" : ""));
            if (finished == 4 || ludoWaiting) return;
            if (LudoCurrentIsBot)
            {
                ludoWaiting = true;
                StartCoroutine(LudoComputer());
                return;
            }
            var row = Row(ludoActions, 73);
            if (ludoRoll == 0)
            {
                Button(row, "Roll dice", RollLudo, Accent, 28, icon: "UI/dice_5");
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                int pawn = i;
                int progress = ludoPawns[turnColor][i];
                bool legal = CanLudoMove(turnColor, i);
                string label = $"{(char)('A' + i)}  {(progress == 56 ? "Home" : progress < 0 ? "Yard" : (progress + 1).ToString())}";
                var button = Button(row, label, legal ? () => MoveLudoPawn(pawn) : null,
                    GameColors[turnColor], 19, ButtonKind.Key, "Pieces/LudoPawn");
                button.interactable = legal;
            }
        }

        private IEnumerator AnimateLudoPawn(RectTransform pawn, int color, int index, int from, int to)
        {
            Vector2 destination = pawn.anchoredPosition;
            const float stepTime = .06f;
            for (int step = from; step < to; step++)
            {
                var (x, y) = LudoPosition(color, index, step);
                var (nextX, nextY) = LudoPosition(color, index, step + 1);
                Vector2 start = BoardPoint(LudoSize, LudoUnit, x, y);
                Vector2 end = step + 1 == to ? destination : BoardPoint(LudoSize, LudoUnit, nextX, nextY);
                float started = gameplayTime;
                while (gameplayTime < started + stepTime)
                {
                    if (pawn == null || !pawn.gameObject.activeInHierarchy) yield break;
                    float amount = (gameplayTime - started) / stepTime;
                    pawn.anchoredPosition = Vector2.LerpUnclamped(start, end, amount) +
                        Vector2.up * (Mathf.Sin(amount * Mathf.PI) * 7);
                    yield return null;
                }
            }
            if (pawn != null) pawn.anchoredPosition = destination;
        }
    }
}
