using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int[] solution;
        private bool[] fixedCells;
        private int selectedCell;

        private void StartSudoku() => BeginSudoku(level.count);

        private void BeginSudoku(int target)
        {
            Clear(body);
            Clear(controls);
            selectedCell = -1;
            var digits = Enumerable.Range(1, 9).ToArray();
            var bands = new[] { 0, 1, 2 };
            var stacks = new[] { 0, 1, 2 };
            Shuffle(digits);
            Shuffle(bands);
            Shuffle(stacks);
            int[] rows = ScrambleSudokuAxis(bands), cols = ScrambleSudokuAxis(stacks);
            solution = Enumerable.Range(0, 81).Select(i =>
                digits[(rows[i / 9] * 3 + rows[i / 9] / 3 + cols[i % 9]) % 9]).ToArray();
            var puzzle = (int[])solution.Clone();
            var cells = Enumerable.Range(0, 81).ToArray();
            Shuffle(cells);
            int removed = 0;
            foreach (int cell in cells)
            {
                puzzle[cell] = 0;
                if (CountSudokuSolutions(puzzle) != 1) puzzle[cell] = solution[cell];
                else if (++removed == target) break;
            }
            fixedCells = puzzle.Select(value => value != 0).ToArray();
            board = solution.Select((value, i) => fixedCells[i] ? value : 0).ToArray();
            var keypad = Grid(controls, 5, 2, 64, 8);
            for (int i = 1; i <= 9; i++)
            {
                int digit = i;
                Button(keypad, i.ToString(), () => EnterGridNumber(digit), Panel, kind: ButtonKind.Key);
            }
            Button(keypad, "", () => EnterGridNumber(0), Panel, kind: ButtonKind.Key, icon: "UI/backspace_48").name = "Del";
            Button(Row(controls, 52), "Hint   •   1", RevealSudokuHint, SkyTheme, 23, icon: "UI/ticket_48");
            DrawNumberGrid();
        }

        private void RevealSudokuHint()
        {
            if (ended) return;
            int hint = selectedCell;
            if (hint < 0 || board[hint] == solution[hint])
                hint = Array.FindIndex(board, value => value == 0);
            if (hint < 0)
                for (int i = 0; i < board.Length; i++)
                    if (board[i] != solution[i]) { hint = i; break; }
            if (hint < 0 || !SpendSupportTicket()) return;
            selectedCell = hint;
            EnterGridNumber(solution[hint]);
        }

        private int[] ScrambleSudokuAxis(int[] groups)
        {
            var axis = new List<int>();
            foreach (int group in groups)
            {
                var items = new[] { group * 3, group * 3 + 1, group * 3 + 2 };
                Shuffle(items);
                axis.AddRange(items);
            }
            return axis.ToArray();
        }

        private static int CountSudokuSolutions(int[] numbers)
        {
            int cell = -1, mask = 0, best = 10;
            for (int i = 0; i < 81; i++)
            {
                if (numbers[i] != 0) continue;
                int used = 0, row = i / 9, col = i % 9, box = row / 3 * 27 + col / 3 * 3;
                for (int j = 0; j < 9; j++)
                {
                    used |= 1 << numbers[row * 9 + j];
                    used |= 1 << numbers[j * 9 + col];
                    used |= 1 << numbers[box + j / 3 * 9 + j % 3];
                }
                int options = 0x3fe & ~used;
                int count = 0;
                for (int bits = options; bits != 0; bits &= bits - 1) count++;
                if (count == 0) return 0;
                if (count >= best) continue;
                cell = i;
                mask = options;
                best = count;
                if (count == 1) break;
            }
            if (cell < 0) return 1;
            int solutions = 0;
            for (int digit = 1; digit <= 9; digit++)
            {
                if ((mask & (1 << digit)) == 0) continue;
                numbers[cell] = digit;
                solutions += CountSudokuSolutions(numbers);
                if (solutions >= 2) break;
            }
            numbers[cell] = 0;
            return solutions;
        }

        private void DrawNumberGrid()
        {
            Clear(body);
            SetGameStatus($"Empty cells {board.Count(n => n == 0)}");
            var grid = Grid(body, 3, 3, 189, 8);
            for (int box = 0; box < 9; box++)
            {
                var region = Grid(grid, 3, 3, 61, 3);
                for (int i = 0; i < 9; i++)
                {
                    int cell = (box / 3 * 3 + i / 3) * 9 + box % 3 * 3 + i % 3;
                    NumberCell(region, cell);
                }
            }
        }

        private void NumberCell(Transform parent, int index)
        {
            int value = board[index];
            Color color = selectedCell == index ? Gold : fixedCells[index] ? Panel :
                value != 0 && value != solution[index] ? Coral : Tile;
            Button(parent, value != 0 ? value.ToString() : "·", fixedCells[index] ? null : () =>
            {
                selectedCell = index;
                DrawNumberGrid();
            }, color, 26, ButtonKind.Tile);
        }

        private void EnterGridNumber(int digit)
        {
            if (ended || selectedCell < 0) return;
            board[selectedCell] = digit;
            DrawNumberGrid();
            if (!board.SequenceEqual(solution)) return;
            score = board.Length;
            Finish("Grid complete", won: true);
        }
    }
}
