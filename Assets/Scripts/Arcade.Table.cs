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
            PlayGameSound("pop", .5f);
            int earned = 0;
            foreach (int box in Adjacent(at, dotSize, dotSize).Where(IsDotBox))
            {
                if (board[box] != 0 || Adjacent(box, dotSize, dotSize).Any(edge => board[edge] == 0)) continue;
                board[box] = tableTurn;
                earned++;
            }
            if (earned > 0) PlayGameSound("fill");
            dotScores[tableTurn] += earned;
            if (earned == 0) tableTurn = 3 - tableTurn;
            if (dotScores[1] + dotScores[2] != level.columns * level.columns) return;
            DrawDots();
            score = dotScores[TableLocal ? 1 : TableHuman];
            Finish(dotScores[1] == dotScores[2] ? "Draw" : dotScores[1] > dotScores[2] ? "Red wins" : "Yellow wins",
                TableLocal ? dotScores[1] != dotScores[2] : dotScores[TableHuman] > dotScores[3 - TableHuman]);
        }
    }
}
