using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static bool HasModeOptions(Game game, LevelPreset preset) => game switch
        {
            Game.DotsAndBoxes or Game.Pong or Game.Ludo or Game.Zuma => true,
            Game.TicTacToe => preset.difficulty < 3,
            Game.Minesweeper or Game.Quick100 => preset.challenge,
            Game.Tetris => preset.endless,
            _ => false
        };

        private void ShowModeOptions(Game game, int index, LevelPreset selected = null)
        {
            for (int i = body.childCount - 1; i > 0; i--)
            {
                var option = body.GetChild(i).gameObject;
                option.SetActive(false);
                Destroy(option);
            }
            var setup = selected ?? levelSets[game][index].Copy();
            status.text = setup.label;
            switch (game)
            {
                case Game.Pong:
                case Game.TicTacToe:
                    AddModeToggle("Play second vs CPU", () => setup.second, () => setup.second = !setup.second);
                    break;
                case Game.Minesweeper:
                    Slider mineSlider = null;
                    AddModeRange("Rows", 1, 23, 1, setup.rows, n =>
                    {
                        setup.rows = n;
                        if (mineSlider != null) mineSlider.maxValue = Mathf.RoundToInt(n * 13 * .3f) - 1;
                    });
                    mineSlider = AddModeRange("Mines", 1, Mathf.RoundToInt(setup.rows * 13 * .3f), 1, setup.count,
                        n => setup.count = n);
                    AddModeRange("Time (seconds)", 1, 1800, 1, (int)setup.seconds, n => setup.seconds = n);
                    break;
                case Game.Quick100:
                    AddModeRange("Bubbles", 10, 400, 1, setup.goal, n => setup.goal = n);
                    AddModeRange("Time (seconds)", 1, 600, 1, (int)setup.seconds, n => setup.seconds = n);
                    break;
                case Game.Tetris:
                    AddModeRange("Speed", 1, 10, 1, setup.initial, n =>
                    {
                        setup.initial = n;
                        setup.speed = 1f / n;
                    });
                    break;
                case Game.Zuma:
                    AddModeRange("Colors", 4, 6, 1, setup.count, n => setup.count = n);
                    AddModeRange("Route", 1, levelBook.zumaRoutes.Length, 1, setup.content + 1, n => setup.content = n - 1);
                    AddModeToggle("Aim guide", () => setup.aim, () => setup.aim = !setup.aim);
                    if (setup.endless)
                        AddModeRange("Speed", 1, 3, 1, setup.difficulty + 1, n =>
                        {
                            setup.difficulty = n - 1;
                            setup.speed = 40 * n;
                        });
                    break;
                case Game.Ludo:
                    AddLudoOptions(setup);
                    break;
            }

            Button(Row(body, 64), "Start", () =>
            {
                string key = !string.IsNullOrEmpty(setup.record) ? setup.record :
                    levelSets[game].Length == 1 ? "" : ".level." + index;
                setup.record = game switch
                {
                    Game.Minesweeper => $".timed.{setup.rows}.{setup.count}.{setup.seconds}",
                    Game.Quick100 => $".timed.{setup.goal}.{setup.seconds}",
                    Game.Tetris => key + ".speed" + setup.initial,
                    Game.Zuma => key + $".{setup.content}.{setup.count}.{setup.difficulty}",
                    Game.Ludo => $".{setup.players}.{setup.startDice}.{setup.jump}.{setup.crash}.{setup.safe}",
                    _ => key
                };
                PlayConfiguredLevel(game, index, seedSource.Next(), setup);
            }, LimeTheme, 28, icon: "UI/right_48");
            if (levelSets[game].Length > 1)
                Button(Row(body, 52), "Back", () => ChooseLevel(game), AmberTheme, 24, icon: "UI/left_48");
        }

        private void AddLudoOptions(LevelPreset setup)
        {
            Label(body, "Players", 26, 35, Ink);
            var playerRow = Row(body, 48);
            for (int i = 0; i < 4; i++)
            {
                int seat = i;
                int mask = 1 << seat;
                var button = Button(playerRow, $"{seat + 1}", null, GameColors[seat], 23, icon: "UI/human_96");
                void Refresh() => SetButtonIcon(button, (setup.players & mask) != 0 ? "UI/human_96" : "UI/bot_96");
                button.onClick.AddListener(() =>
                {
                    int next = setup.players ^ mask;
                    if (next == 0) return;
                    setup.players = next;
                    Refresh();
                });
                Refresh();
            }
            Label(body, "Rolls to leave the yard", 26, 35, Ink);
            var diceRow = Row(body, 48);
            for (int i = 0; i < 6; i++)
            {
                int mask = 1 << i;
                var button = Button(diceRow, (i + 1).ToString(), null, Tile, 25);
                void Refresh() => ApplyGloss(button.image, (setup.startDice & mask) != 0 ? LimeTheme : SkyTheme);
                button.onClick.AddListener(() =>
                {
                    int next = setup.startDice ^ mask;
                    if (next == 0) return;
                    setup.startDice = next;
                    Refresh();
                });
                Refresh();
            }
            AddModeToggle("Jump over pawns", () => setup.jump, () => setup.jump = !setup.jump);
            AddModeToggle("Capture pawns", () => setup.crash, () => setup.crash = !setup.crash);
            AddModeToggle("Safe zones", () => setup.safe, () => setup.safe = !setup.safe);
        }

        private void AddModeToggle(string name, Func<bool> enabled, Action change)
        {
            var button = Button(Row(body, 54), name, null, SkyTheme, 24, icon: "UI/checkbox_on_48");
            void Refresh()
            {
                SetButtonIcon(button, enabled() ? "UI/checkbox_on_48" : "UI/checkbox_off_l_48");
                ApplyGloss(button.image, enabled() ? LimeTheme : SkyTheme);
            }
            button.onClick.AddListener(() => { change(); Refresh(); });
            Refresh();
        }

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
