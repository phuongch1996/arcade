using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static readonly Color[] GameColors =
        {
            new Color32(59, 222, 184, 255), new Color32(255, 101, 158, 255),
            new Color32(255, 211, 76, 255), new Color32(94, 163, 255, 255),
            new Color32(190, 130, 255, 255), new Color32(161, 225, 87, 255),
            new Color32(255, 136, 69, 255), new Color32(103, 222, 252, 255)
        };
        // Tints of cyan, red, yellow, blue, violet, green, orange and sky for dark playfields.
        private static readonly Color[] PocketColors =
        {
            new Color32(0,226,245,255), new Color32(255,32,24,255),
            new Color32(252,248,0,255), new Color32(43,79,255,255),
            new Color32(162,33,255,255), new Color32(0,197,0,255),
            new Color32(255,98,0,255), new Color32(0,154,255,255)
        };
        private readonly Dictionary<Game, Sprite[]> gameCovers = new();

        private Image GameCover(Transform parent, Game game, Color? background = null)
        {
            var rect = Element("Cover " + game, parent);
            var image = rect.gameObject.AddComponent<Image>();
            StyleFrame(image, background ?? Color.Lerp(ShellBackdrop, GameColors[(int)game % GameColors.Length], .26f));
            image.raycastTarget = false;
            if (HasPocketArt(game))
            {
                var artwork = Art(rect,"Pocket/Home/" + game);
                Stretch(artwork.rectTransform);
                artwork.rectTransform.offsetMin = new Vector2(8,5);
                artwork.rectTransform.offsetMax = new Vector2(-14,-16);
                return image;
            }
            if (!gameCovers.TryGetValue(game, out Sprite[] layers))
            {
                var items = new List<Sprite>();
                string key = "Covers/" + game + "/";
                for (int i = 0; i < 12; i++)
                {
                    var sprite = LoadArt(key + i);
                    if (sprite == null) break;
                    items.Add(sprite);
                }
                layers = items.ToArray();
                gameCovers.Add(game, layers);
            }

            for (int i = 0; i < layers.Length; i++)
            {
                var layer = Element("Artwork layer " + i, rect);
                Stretch(layer);
                layer.offsetMin = new Vector2(5, 5);
                layer.offsetMax = -layer.offsetMin;
                var graphic = layer.gameObject.AddComponent<Image>();
                graphic.sprite = layers[i];
                graphic.color = layers.Length == 1 || i == layers.Length - 1 ? Ink :
                    GameColors[(i + (int)game) % GameColors.Length];
                graphic.preserveAspect = true;
                graphic.raycastTarget = false;
            }
            return image;
        }

        private sealed class CellView
        {
            public Button Button;
            public Text Text;
            public Image Icon;
        }

        private void PaintIcon(CellView cell, string art, Color color, float angle = 0)
        {
            if (cell.Icon == null)
            {
                if (art == null) return;
                cell.Icon = Piece(cell.Button, art, 2);
            }
            var icon = cell.Icon;
            var sprite = art == null ? null : LoadArt(art);
            if (icon.sprite != sprite) icon.sprite = sprite;
            icon.enabled = sprite != null;
            if (sprite == null) return;
            icon.color = color;
            icon.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
        }

        private CellView[] MakeCells(Transform root, int columns, int rows, float side, float gap,
            Action<int> onClick = null, int fontSize = 25, ButtonKind kind = ButtonKind.Tile)
        {
            var grid = Grid(root, columns, rows, side, gap);
            var cells = new CellView[columns * rows];
            for (int i = 0; i < cells.Length; i++)
            {
                int cell = i;
                var button = Button(grid, " ", onClick == null ? null : () => onClick(cell), Panel, fontSize, kind);
                cells[i] = new CellView { Button = button, Text = button.GetComponentInChildren<Text>() };
            }
            return cells;
        }

        private CellView[] MakeFieldCells(int width, int height, float unit, float gap,
            Action<int> onClick = null, int fontSize = 25, ButtonKind kind = ButtonKind.Piece)
        {
            var cells = MakeCells(actionField, width, height, unit - gap, gap, onClick, fontSize, kind);
            var grid = (RectTransform)cells[0].Button.transform.parent;
            grid.GetComponent<GridLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            Stretch(grid);
            return cells;
        }

        private static Vector2 BoardPoint(int size, float unit, int x, int y)
        {
            float center = (size - 1) * .5f;
            return new Vector2((x - center) * unit, (center - y) * unit);
        }

        private void Paint(CellView cell, Color color, string text = "", bool darkText = false)
        {
            if (cell.Button.image.color != color) cell.Button.image.color = color;
            if (cell.Text.text != text) cell.Text.text = text;
            Color foreground = darkText ? Background : Ink;
            if (cell.Text.color != foreground) cell.Text.color = foreground;
        }

        private int[] Order(int count)
        {
            var items = new int[count];
            for (int i = 0; i < count; i++) items[i] = i;
            Shuffle(items);
            return items;
        }

        private static int Neighbor(int cell, int width, int height, int dx, int dy)
        {
            int x = cell % width + dx, y = cell / width + dy;
            return x >= 0 && y >= 0 && x < width && y < height ? y * width + x : -1;
        }

        private static IEnumerable<int> Adjacent(int cell, int width, int height, bool diagonal = false)
        {
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                if ((x == 0 && y == 0) || (!diagonal && x != 0 && y != 0)) continue;
                int next = Neighbor(cell, width, height, x, y);
                if (next >= 0) yield return next;
            }
        }
    }
}
