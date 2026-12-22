using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private readonly struct ArcadeTheme
        {
            public readonly string Name;
            public readonly Color Base, Sky, Panel, Card, Button, Edge, Secondary;
            public string Scene => "Pocket/Themes/" + Name;

            public ArcadeTheme(string name, Color32 background, Color32 sky, Color32 button, Color32 edge, Color32 secondary)
            {
                Name = name;
                Base = background;
                Sky = sky;
                Button = button;
                Edge = edge;
                Secondary = secondary;
                Panel = Color.Lerp(background, new Color32(3, 7, 23, 255), .44f);
                Card = Color.Lerp(background, new Color32(10, 13, 27, 255), .58f);
            }
        }

        // The wallet stores these indices and ownership bits. Keep their order stable.
        private static readonly ArcadeTheme[] WalletThemes =
        {
            new("Classic",  new(29,39,70,255), new(44,83,149,255), new(30,104,230,255), new(79,205,255,255), new(103,66,198,255)),
            new("Midnight", new(48,30,81,255), new(105,55,162,255), new(127,66,220,255), new(219,156,255,255), new(63,74,196,255)),
            new("Lagoon",   new(8,51,76,255),  new(0,119,145,255), new(0,126,163,255), new(67,237,232,255), new(33,91,193,255)),
            new("Forest",   new(14,54,51,255), new(29,111,82,255), new(12,133,84,255), new(157,237,114,255), new(9,106,122,255))
        };

        private ArcadeTheme ActivePalette => WalletThemes[Mathf.Clamp(wallet.ActiveTheme, 0, WalletThemes.Length - 1)];
        private Color PageColor => ActivePalette.Base;
        private enum ThemePart { Card, Panel, Button, Secondary, Edge, Surface }
        private readonly List<(Graphic image, ThemePart part)> themeViews = new();
        private Image homeSky, homeHorizon;
        private LayoutElement homeSceneSpace;

        // Track only interface surfaces. Board pieces and input indicators keep their own colours.
        private void BindTheme(Graphic image, ThemePart part)
        {
            themeViews.Add((image, part));
            PaintTheme(image, part);
        }

        private void PaintTheme(Graphic image, ThemePart part)
        {
            var palette = ActivePalette;
            image.color = part switch
            {
                ThemePart.Card => palette.Card,
                ThemePart.Panel => palette.Panel,
                ThemePart.Button => palette.Button,
                ThemePart.Edge => palette.Edge,
                ThemePart.Secondary => palette.Secondary,
                _ => palette.Base
            };
            if ((part == ThemePart.Button || part == ThemePart.Secondary) && image.TryGetComponent<Shadow>(out var shadow))
                shadow.effectColor = Color.Lerp(image.color, palette.Panel, .62f);
            if (part == ThemePart.Surface && image.TryGetComponent<Outline>(out var rim))
                rim.effectColor = palette.Edge;
        }

        private void ApplySelectedTheme()
        {
            // Equipping from a paused game must not rebuild the page or reset a run.
            if (!inGame) UpdateScreenBackdrop(false);
            foreach (var view in themeViews)
                if (view.image != null) PaintTheme(view.image, view.part);
        }

        private void CreateHomeScene(RectTransform root)
        {
            homeSky = Art(root, "Pocket/Themes/Sky");
            homeSky.preserveAspect = false;
            Stretch(homeSky.rectTransform);
            homeHorizon = Art(root, ActivePalette.Scene);
            homeHorizon.preserveAspect = false;
            var band = homeHorizon.rectTransform;
            band.anchorMin = band.anchorMax = band.pivot = new Vector2(.5f, 0);
        }

        private void FitHomeScene()
        {
            var size = ((RectTransform)canvas.transform).rect.size;
            float width = Mathf.Max(size.x, size.y * .45f);
            // Keep the natural proportions on tablets as well as tall phones.
            float height = width * (272f / 720);
            var band = homeHorizon.rectTransform;
            float visible = Mathf.Min(height * .94f, size.y * .20f);
            var bandSize = new Vector2(width, height);
            var offset = Vector2.down * Mathf.Max(0, height * .81f - visible);
            if (band.sizeDelta != bandSize) band.sizeDelta = bandSize;
            if (band.anchoredPosition != offset) band.anchoredPosition = offset;
            if (homeSceneSpace == null) return;
            // Reserve the illustration above the existing bottom inset, only in the library.
            var layout = page.GetComponent<VerticalLayoutGroup>();
            float inset = page.anchorMin.y * size.y;
            homeSceneSpace.preferredHeight = Mathf.Max(0, visible - layout.padding.bottom - layout.spacing - inset);
        }
    }
}
