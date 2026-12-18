using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private enum ButtonKind { Control, Tab, Choice, Key, Tile, Piece }
        private const float HeaderButtonSize = 72;
        private const float BottomActionScale = 1.5f;

        private static readonly Color ShellBackdrop = new Color32(31, 42, 60, 255);
        private static readonly Color LimeTheme = new Color32(119, 211, 39, 255);
        private static readonly Color SkyTheme = new Color32(38, 173, 243, 255);
        private static readonly Color GrapeTheme = new Color32(182, 68, 233, 255);
        private static readonly Color AmberTheme = new Color32(255, 202, 51, 255);

        private static Color CategoryTheme(string category) => category switch
        {
            "Puzzles" => SkyTheme,
            "Arcade" => GrapeTheme,
            "Table" => LimeTheme,
            "Memory" => AmberTheme,
            _ => SkyTheme
        };

        private string GameCategory => Array.Find(Catalog, entry => entry.Id == current).Category;
        private Color GameTheme => CategoryTheme(GameCategory);
        private Color GamePageColor => Color.Lerp(PageColor, GameCategory switch
        {
            "Arcade" => new Color32(112, 49, 103, 255),
            "Memory" => new Color32(120, 63, 66, 255),
            "Table" => new Color32(104, 53, 76, 255),
            _ => new Color32(90, 51, 105, 255)
        }, .82f);

        private void ApplyGloss(Image face, Color color)
        {
            string key;
            if (color == LimeTheme || color == Accent || color == GameColors[0]) key = "Lime";
            else if (color == GrapeTheme || color == Coral || color == GameColors[1] || color == GameColors[4]) key = "Grape";
            else if (color == AmberTheme || color == Gold || color == GameColors[2] || color == GameColors[6]) key = "Amber";
            else key = "Sky";

            face.sprite = LoadArt("UI/" + key);
            face.color = Color.white;
        }

        private Image CasualFrame(Transform parent, Color color)
        {
            var image = Art(parent, "UI/CasualFrame");
            image.name = "Casual frame";
            StyleFrame(image, color);
            image.preserveAspect = false;
            Stretch(image.rectTransform);
            return image;
        }

        private void StyleFrame(Image image, Color color, float scale = 1.25f)
        {
            image.sprite = LoadArt("UI/CasualFrame");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = scale;
            image.color = color;
        }

        private RectTransform FramedArea(Transform parent, string name, float width, float height, Color color)
        {
            var surround = Element(name + " surround", parent);
            Size(surround, width, height);
            var rim = CasualFrame(surround, Color.Lerp(GamePageColor, Coral, .58f));
            rim.rectTransform.offsetMin = -Vector2.one * 7;
            rim.rectTransform.offsetMax = Vector2.one * 7;

            var surface = Element(name, surround);
            Stretch(surface);
            var image = surface.gameObject.AddComponent<Image>();
            StyleFrame(image, color, 2);
            return surface;
        }

        private Button Button(Transform parent, string value, Action action, Color color, int pixels = 28,
            ButtonKind kind = ButtonKind.Control, string icon = null)
        {
            bool bottomAction = IsBottomControls(parent);
            float scale = bottomAction ? BottomActionScale : 1;
            var rect = Element(value.Length == 0 ? "Card" : value, parent);
            var backing = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(.89f, .96f, 1);
            colors.pressedColor = new Color(.63f, .73f, .83f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.53f, .62f, .7f, .8f);
            colors.fadeDuration = .075f;
            button.colors = colors;

            bool hasFrame = kind != ButtonKind.Piece && (kind != ButtonKind.Tile || action != null);
            Image face = backing;
            if (hasFrame)
            {
                backing.color = Color.clear;
                var frame = Element("Button face", rect);
                Stretch(frame);
                face = frame.gameObject.AddComponent<Image>();
                face.type = Image.Type.Sliced;
                face.raycastTarget = false;
                face.pixelsPerUnitMultiplier = kind == ButtonKind.Tile ? 2.6f : 1.48f;
                if (kind == ButtonKind.Tile)
                {
                    face.sprite = LoadArt("UI/GlossTile");
                    face.color = color;
                }
                else
                {
                    ApplyGloss(face, bottomAction ? LimeTheme : color);
                    if (bottomAction && kind == ButtonKind.Tab && color == Panel)
                        face.color = new Color(.70f, .82f, .70f);
                }
            }
            else
            {
                if (kind == ButtonKind.Tile)
                {
                    face.sprite = LoadArt("UI/Tile");
                    face.type = Image.Type.Sliced;
                }
                face.color = color;
            }
            button.targetGraphic = face;
            if (action == null && (kind is ButtonKind.Piece or ButtonKind.Tile))
                button.transition = Selectable.Transition.None;

            bool glossyControl = hasFrame && kind != ButtonKind.Tile;
            Color foreground = glossyControl ? Color.white : ButtonTextColor(color);
            bool choice = kind == ButtonKind.Choice;
            if (icon != null)
            {
                var symbol = Art(rect, icon);
                symbol.name = "Button icon";
                var pivot = new Vector2(value.Length == 0 ? .5f : choice ? 1 : 0, .5f);
                symbol.rectTransform.anchorMin = symbol.rectTransform.anchorMax = pivot;
                symbol.rectTransform.pivot = pivot;
                symbol.rectTransform.anchoredPosition = new Vector2(value.Length == 0 ? 0 : choice ? -18 : 14, hasFrame ? 3 : 0) * scale;
                symbol.rectTransform.sizeDelta = Vector2.one * (value.Length == 0 ? 30 : 25) * scale;
                symbol.color = foreground;
                if (glossyControl) AddControlShadow(symbol.gameObject, false);
            }
            if (value.Length > 0)
            {
                int textSize = Mathf.RoundToInt(pixels * scale);
                var label = Label(rect, value, textSize, -1, foreground, choice ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
                Stretch(label.rectTransform);
                if (hasFrame)
                {
                    label.rectTransform.offsetMin = new Vector2(icon != null && !choice ? 46 : choice ? 22 : 7, 8) * scale;
                    label.rectTransform.offsetMax = new Vector2(icon != null && choice ? -55 : -7, -4) * scale;
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = Mathf.Max(14, pixels - 9);
                    label.resizeTextMaxSize = textSize;
                }
                if (glossyControl)
                {
                    label.fontStyle = FontStyle.Bold;
                    AddControlShadow(label.gameObject, true);
                }
                bool setupAction = parent.parent == body && kind == ButtonKind.Control &&
                    value is "Start" or "Load" or "Back";
                if (glossyControl && (bottomAction || setupAction) &&
                    parent.TryGetComponent<HorizontalLayoutGroup>(out var row))
                {
                    row.childForceExpandWidth = false;
                    row.childAlignment = TextAnchor.MiddleCenter;
                    if (setupAction)
                    {
                        // Keep the glyph beside the caption, with equal outer margins.
                        label.rectTransform.offsetMax = new Vector2(-14, -4);
                        Size(rect, Mathf.Max(148, Mathf.Ceil(label.preferredWidth) + (icon == null ? 28 : 64)), -1);
                    }
                    else FitActionButton(label, scale: scale);
                }
            }

            if (action != null) button.onClick.AddListener(() =>
            {
                if (!beatPlaying) PlayGameSound("click", .35f);
                if (glossyControl && !beatPlaying) PlayScaleFeedback(face.rectTransform, .94f, .12f);
                action();
            });
            return button;
        }

        private bool IsBottomControls(Transform parent) => controls != null && parent.IsChildOf(controls);

        private static void FitActionButton(Text label, float height = -1, float scale = 1)
        {
            var text = label.rectTransform;
            float sideSpace = text.offsetMin.x - text.offsetMax.x + 18 * scale;
            Size((RectTransform)text.parent, Mathf.Max(60 * scale, Mathf.Ceil(label.preferredWidth + sideSpace)), height);
        }

        private static void AddControlShadow(GameObject item, bool outline)
        {
            var effect = outline ? item.AddComponent<Outline>() : item.AddComponent<Shadow>();
            effect.effectColor = new Color32(25, 26, 46, 200);
            effect.effectDistance = new Vector2(1.6f, -2.2f);
        }

        private Button HeaderIcon(Transform parent, string name, string icon, Color color, Action action)
        {
            var button = Button(parent, "", action, color, icon: icon);
            button.name = name;
            Size((RectTransform)button.transform, HeaderButtonSize, HeaderButtonSize);
            ((RectTransform)button.transform.Find("Button icon")).sizeDelta = Vector2.one * (HeaderButtonSize * .5f);
            return button;
        }

        private static Color ButtonTextColor(Color face) =>
            face.r * .2126f + face.g * .7152f + face.b * .0722f >= .57f ? Background : Ink;

        private void SetButtonIcon(Button button, string key)
        {
            var icon = button.transform.Find("Button icon").GetComponent<Image>();
            SetArt(icon, key, Color.white);
        }
    }
}
