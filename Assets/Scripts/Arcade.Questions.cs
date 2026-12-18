using System.Linq;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int[] scanValues;
        private int scanNext;

        private void StartScan() => BeginScan(level.columns);

        private void BeginScan(int size)
        {
            Clear(body);
            scanValues = Enumerable.Range(1, size * size).ToArray();
            Shuffle(scanValues);
            scanNext = 1;
            float start = gameplayTime;
            var grid = Grid(body, size, size, 550f / size, 5);
            foreach (int number in scanValues)
            {
                var button = Button(grid, number.ToString(), null, Tile, size > 7 ? 23 : 34, ButtonKind.Key);
                button.onClick.AddListener(() =>
                {
                    if (ended || number != scanNext) return;
                    scanNext++;
                    button.interactable = false;
                    ApplyGloss(button.image, LimeTheme);
                    if (scanNext <= scanValues.Length) return;
                    float seconds = gameplayTime - start;
                    score = Mathf.Max(1, 10000 - Mathf.RoundToInt(seconds * 100));
                    Finish($"Completed in {seconds:0.0}s", won: true);
                });
            }
            tick = () =>
            {
                float elapsed = gameplayTime - start;
                SetGameStatus($"Find {scanNext}", $"{elapsed:0.0}s   ·   Target {level.seconds:0}s");
            };
        }
    }
}
