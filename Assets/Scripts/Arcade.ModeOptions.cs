using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private void AddArrowOptions(LevelPreset[] presets)
        {
            gameBodyWidth = gameContentWidth = 420;
            var panel = body.GetComponent<VerticalLayoutGroup>();
            panel.padding = new RectOffset(16, 16, 14, 16);
            panel.spacing = 8;
            Size(status.rectTransform, -1, 48);

            var difficulty = AddDifficultySlider();
            var stage = Label(body, "", 26, 40, Ink);
            var actions = Row(body, 60);
            ArrowSave saved = null;
            var load = Button(actions, "Load", () =>
            {
                if (saved != null)
                    PlayConfiguredLevel(Game.Arrows, saved.difficulty, saved.seed, presets[saved.difficulty], saved);
            }, SkyTheme, 27, icon: "UI/left_48");
            void RefreshStage(float value)
            {
                int index = (int)value;
                stage.text = $"Level {ArrowStage(index) + 1} / {ArrowCounts[index]}";
                saved = ReadArrowProgress(index);
                load.interactable = saved != null;
            }
            difficulty.value = Mathf.Clamp(PlayerPrefs.GetInt(ArrowDifficultyKey), 0, presets.Length - 1);
            difficulty.onValueChanged.AddListener(RefreshStage);
            RefreshStage(difficulty.value);
            Button(actions, "Start", () => BeginLevel(Game.Arrows, (int)difficulty.value, seedSource.Next()), LimeTheme, 27, icon: "UI/right_48");
        }

        private Slider AddDifficultySlider()
        {
            string[] levels = { "Easy", "Medium", "Hard" };
            return AddModeRange("Difficulty", 0, levels.Length - 1, 1, 0, format: index => levels[index]);
        }

        private Slider AddModeRange(string name, int min, int max, int step, int initial, Action<int> change = null,
            Func<int, string> format = null)
        {
            var row = Row(body, 56);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.spacing = 10;

            var caption = Label(row, name, 23, -1, Ink, TextAnchor.MiddleLeft);
            Size(caption.rectTransform, Mathf.Clamp(caption.preferredWidth + 4, 96, 150), -1);
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 17;
            caption.resizeTextMaxSize = 23;

            var track = Element(name, row);
            track.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.sprite = LoadArt("UI/Tile");
            trackImage.type = Image.Type.Sliced;
            trackImage.color = Panel;

            var travel = Element("Slider travel", track);
            Stretch(travel);
            travel.offsetMin = new Vector2(12, 8);
            travel.offsetMax = new Vector2(-12, -8);

            var fill = Element("Slider fill", travel);
            Stretch(fill);
            var progress = fill.gameObject.AddComponent<Image>();
            progress.color = NumberColor(4);
            progress.raycastTarget = false;

            var handle = Element("Slider thumb", travel);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.up;
            handle.sizeDelta = new Vector2(18, 2);
            var thumb = handle.gameObject.AddComponent<Image>();
            thumb.sprite = trackImage.sprite;
            thumb.type = Image.Type.Sliced;
            thumb.pixelsPerUnitMultiplier = 2;
            thumb.color = NumberColor(2);

            var valueBox = Element("Slider value", row);
            Size(valueBox, format != null ? 102 : 70, -1);
            var valueFace = valueBox.gameObject.AddComponent<Image>();
            valueFace.sprite = trackImage.sprite;
            valueFace.type = Image.Type.Sliced;
            valueFace.color = NumberColor(2);
            valueFace.raycastTarget = false;
            var valueText = Label(valueBox, "", 23, -1, Background);
            Stretch(valueText.rectTransform);
            valueText.fontStyle = FontStyle.Bold;

            if (current == Game.DotsAndBoxes)
            {
                trackImage.color = DotBlue;
                progress.color = BeatCyan;
                thumb.color = Color.white;
                valueFace.color = DotBlue;
                valueText.color = Color.white;
            }
            var slider = track.gameObject.AddComponent<Slider>();
            slider.targetGraphic = thumb;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.minValue = 0;
            slider.maxValue = (max - min) / step;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify((initial - min) / step);
            slider.onValueChanged.AddListener(value =>
            {
                int currentValue = min + Mathf.RoundToInt(value) * step;
                valueText.text = format?.Invoke(currentValue) ?? currentValue.ToString();
                change?.Invoke(currentValue);
            });
            int startValue = min + Mathf.RoundToInt(slider.value) * step;
            valueText.text = format?.Invoke(startValue) ?? startValue.ToString();
            return slider;
        }
    }
}
