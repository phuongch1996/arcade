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
        private CellView[] memoryTiles;
        private int[] memoryDeck;
        private bool[] memoryMatched;
        private readonly List<int> keyPattern = new();
        private int firstCard, secondCard, cardAttempts, memoryNext, memoryRound;
        private bool memoryReady;

        private void StartMemoryCards()
        {
            int pairs = level.columns * level.rows / 2;
            memoryDeck = Enumerable.Range(0, pairs).SelectMany(value => new[] { value, value }).ToArray();
            Shuffle(memoryDeck);
            memoryMatched = new bool[memoryDeck.Length];
            firstCard = secondCard = -1;
            cardAttempts = 0;
            memoryTiles = MakeCells(body, level.columns, level.rows, 560f / level.columns - 5, 5, FlipMemoryCard,
                level.columns > 8 ? 28 : 33);
            DrawMemoryCards();
            tick = UpdateMemoryClock;
        }

        private void UpdateMemoryClock() =>
            SetGameStatus($"Pairs {score}/{memoryDeck.Length / 2}", $"Turns {cardAttempts}   ·   {Mathf.FloorToInt(gameplayTime)}s");

        private void FlipMemoryCard(int card)
        {
            if (ended || secondCard >= 0 || memoryMatched[card] || card == firstCard) return;
            if (firstCard < 0)
            {
                firstCard = card;
                DrawMemoryCards();
                AnimateMemoryCard(card);
                return;
            }
            secondCard = card;
            cardAttempts++;
            if (memoryDeck[firstCard] == memoryDeck[secondCard])
            {
                memoryMatched[firstCard] = memoryMatched[secondCard] = true;
                firstCard = secondCard = -1;
                score++;
                PlayGameSound("card");
                DrawMemoryCards();
                AnimateMemoryCard(card);
                if (score == memoryDeck.Length / 2) Finish($"{score} pairs in {cardAttempts} turns", won: true);
                return;
            }
            DrawMemoryCards();
            AnimateMemoryCard(card);
            StartCoroutine(HideMemoryCards());
        }

        private IEnumerator HideMemoryCards()
        {
            yield return WaitForGameplay(.25f);
            if (ended) yield break;
            int first = firstCard, second = secondCard;
            firstCard = secondCard = -1;
            DrawMemoryCards();
            AnimateMemoryCard(first);
            AnimateMemoryCard(second);
        }

        private void AnimateMemoryCard(int cell) =>
            PlayScaleFeedback((RectTransform)memoryTiles[cell].Button.transform, .2f, .14f, horizontalOnly: true);

        private void DrawMemoryCards()
        {
            UpdateMemoryClock();
            for (int i = 0; i < memoryTiles.Length; i++)
            {
                bool shown = memoryMatched[i] || i == firstCard || i == secondCard;
                int card = memoryDeck[i];
                var art = shown ? $"Pieces/Animals/{card}" : "PlayingCards/Back";
                Paint(memoryTiles[i], shown ? GameColors[card % GameColors.Length] : Tile,
                    shown && LoadArt(art) == null ? (card + 1).ToString() : "", shown);
                PaintIcon(memoryTiles[i], art,
                    shown ? Background : Ink);
            }
        }

        private void StartMemoryKeys()
        {
            keyPattern.Clear();
            memoryReady = false;
            memoryRound = 0;
            int columns = level.count == 6 ? 3 : 4;
            memoryTiles = MakeCells(body, columns, level.count / columns, 460f / columns, 12, RecallKey, 45, ButtonKind.Key);
            for (int i = 0; i < memoryTiles.Length; i++)
                Paint(memoryTiles[i], Tile, (i + 1).ToString());
            SetGameStatus("Watch the keys, then repeat the order");
            Button(Row(controls, 68), "Start sequence", NextKeySequence, Accent, icon: "UI/right_48");
        }

        private void NextKeySequence()
        {
            Clear(controls);
            memoryRound++;
            memoryNext = 0;
            memoryReady = false;
            int newKeys = keyPattern.Count == 0 ? level.initial : 1;
            for (int i = 0; i < newKeys; i++) keyPattern.Add(random.Next(level.count));
            StartCoroutine(PlayKeySequence());
        }

        private IEnumerator PlayKeySequence()
        {
            SetGameStatus($"Round {memoryRound}", "Watch");
            yield return WaitForGameplay(1);
            foreach (int key in keyPattern)
            {
                Paint(memoryTiles[key], GameColors[key], (key + 1).ToString(), true);
                PlaySoundAsset("Memory/" + KeyNotes[key], .65f);
                yield return WaitForGameplay(.25f);
                Paint(memoryTiles[key], Tile, (key + 1).ToString());
                yield return WaitForGameplay(.25f);
            }
            memoryReady = true;
            SetGameStatus($"Repeat 0/{keyPattern.Count}");
        }

        private static readonly string[] KeyNotes = { "c6", "d6", "e6", "f6", "g6", "a6", "b6", "c7" };

        private void RecallKey(int key)
        {
            if (!memoryReady || ended) return;
            PlaySoundAsset("Memory/" + KeyNotes[key], .55f);
            if (key != keyPattern[memoryNext])
            {
                memoryReady = false;
                Paint(memoryTiles[key], Coral, (key + 1).ToString(), true);
                Finish($"Missed key {keyPattern[memoryNext] + 1}", revive: () =>
                {
                    Paint(memoryTiles[key], Tile, (key + 1).ToString());
                    memoryNext = 0;
                    StartCoroutine(PlayKeySequence());
                });
                return;
            }
            memoryNext++;
            score++;
            SetGameStatus($"Repeat {memoryNext}/{keyPattern.Count}");
            if (memoryNext < keyPattern.Count) return;
            memoryReady = false;
            SetGameStatus("Sequence correct");
            Button(Row(controls, 65), "Next sequence", NextKeySequence, Accent, icon: "UI/right_48");
        }

        private CellView[] quickTiles;
        private int[] quickNumbers;
        private int quickExpected;

        private void StartQuick100()
        {
            quickExpected = 1;
            int columns = Mathf.CeilToInt(Mathf.Sqrt(level.goal * .8f));
            int rows = Mathf.CeilToInt(level.goal / (float)columns);
            float stride = Mathf.Min(635f / columns, 780f / rows);
            float side = stride * .88f;
            int[] slots = Order(columns * rows);
            quickNumbers = new int[level.goal];
            quickTiles = new CellView[level.goal];
            MakeActionField(rows * stride, Background, columns * stride);
            for (int i = 0; i < level.goal; i++)
            {
                int cell = i;
                quickNumbers[i] = i + 1;
                var button = Button(actionField, " ", () => TapQuick(cell), Panel,
                    Mathf.RoundToInt(side * (level.goal >= 100 ? .38f : .45f)), ButtonKind.Piece);
                var rect = (RectTransform)button.transform;
                rect.sizeDelta = Vector2.one * side;
                float jitter() => ((float)random.NextDouble() - .5f) * .11f;
                rect.anchoredPosition = new Vector2(slots[i] % columns - (columns - 1) * .5f + jitter(),
                    slots[i] / columns - (rows - 1) * .5f + jitter()) * stride;
                quickTiles[i] = new CellView { Button = button, Text = button.GetComponentInChildren<Text>() };
            }
            quickBegan = gameplayTime;
            quickDeadline = quickBegan + level.seconds;
            tick = () =>
            {
                float now = gameplayTime;
                if (level.seconds > 0 && now >= quickDeadline)
                {
                    Finish($"Time up. {quickExpected - 1} numbers", revive: () => quickDeadline = gameplayTime + level.seconds * .5f);
                    return;
                }
                string clock = level.seconds > 0 ? $"{quickDeadline - now:0.0}s left" : $"{now - quickBegan:0.0}s";
                SetGameStatus($"Find {quickExpected}/{level.goal}", clock);
            };
            DrawQuick();
        }

        private float quickBegan, quickDeadline;

        private void TapQuick(int cell)
        {
            if (ended || quickNumbers[cell] != quickExpected) return;
            quickExpected++;
            PlayGameSound("pop", .4f);
            quickNumbers[cell] = 0;
            quickTiles[cell].Button.gameObject.SetActive(false);
            if (quickExpected <= level.goal) { score = quickExpected - 1; return; }
            float seconds = gameplayTime - quickBegan;
            score = Mathf.Max(1, 10000 - Mathf.RoundToInt(seconds * 50));
            Finish($"{level.goal} bubbles in {seconds:0.0}s", won: true);
        }

        private void DrawQuick()
        {
            for (int i = 0; i < quickTiles.Length; i++)
            {
                int n = quickNumbers[i];
                Paint(quickTiles[i], n > 0 ? GameColors[n % GameColors.Length] : Color.clear,
                    n > 0 ? n.ToString() : "", n > 0);
                quickTiles[i].Button.image.sprite = LoadArt("UI/circle_192");
                quickTiles[i].Button.image.raycastTarget = n > 0;
            }
        }

        private CellView[] lampTiles;
        private Image[] lampBeams, lampPrizes;
        private bool[] lampOn;
        private bool[] lampTreasure;
        private ArcadeWallet.Currency?[] lampRewards;

        private void StartSwitch()
        {
            MakeActionField(364, new Color32(38, 40, 62, 255), 546);
            Shape("Room floor", new Color32(60, 54, 73, 255), 546, 18, 0, -173);
            Shape("Shelf", new Color32(90, 75, 91, 255), 546, 8, 0, 0);
            lampTiles = MakeFieldCells(3, 2, 182, 0, UseLamp, 32);
            lampBeams = new Image[lampTiles.Length];
            lampPrizes = new Image[lampTiles.Length];
            for (int i = 0; i < lampTiles.Length; i++)
            {
                var cell = lampTiles[i];
                Paint(cell, Color.clear);
                var beam = lampBeams[i] = Piece(cell.Button, "Pieces/LampShade", 0);
                beam.rectTransform.offsetMin = new Vector2(12, 2);
                beam.rectTransform.offsetMax = new Vector2(-12, -91);
                PaintIcon(cell, "Pieces/Lamp", Muted);
                cell.Icon.rectTransform.offsetMin = new Vector2(24, 72);
                cell.Icon.rectTransform.offsetMax = new Vector2(-24, -6);
                var prize = lampPrizes[i] = Piece(cell.Button, "UI/star_48", 0);
                prize.rectTransform.offsetMin = new Vector2(69, 21);
                prize.rectTransform.offsetMax = new Vector2(-69, -117);
            }
            lampOn = new bool[6];
            lampTreasure = new bool[6];
            lampRewards = new ArcadeWallet.Currency?[lampTiles.Length];
            score = PlayerPrefs.GetInt(LevelScoreKey());
            DrawLamps();
        }

        private void UseLamp(int lamp)
        {
            if (ended) return;
            if (lampOn[lamp])
            {
                if (lampRewards[lamp] is ArcadeWallet.Currency reward) wallet.Earn(reward, 1);
                lampRewards[lamp] = null;
                lampTreasure[lamp] = false;
                lampOn[lamp] = false;
                PlaySoundAsset("Switch/off");
            }
            else
            {
                lampOn[lamp] = true;
                if (score < int.MaxValue) score++;
                PlayerPrefs.SetInt(LevelScoreKey(), score);
                PlayerPrefs.Save();
                double roll = random.NextDouble();
                lampTreasure[lamp] = roll < .25;
                if (roll < .01) lampRewards[lamp] = ArcadeWallet.Currency.Ticket;
                else if (roll < .245) lampRewards[lamp] = ArcadeWallet.Currency.Gold;
                PlaySoundAsset("Switch/on");
            }
            DrawLamps();
        }

        private void DrawLamps()
        {
            SetGameStatus($"Switches {score}");
            for (int i = 0; i < lampTiles.Length; i++)
            {
                bool treasure = lampTreasure[i];
                lampTiles[i].Icon.color = lampOn[i] ? Gold : Muted;
                lampBeams[i].color = lampOn[i] ? new Color(1, .77f, .36f, .55f) : Color.clear;
                var reward = lampRewards[i];
                if (treasure) SetArt(lampPrizes[i], reward switch
                {
                    ArcadeWallet.Currency.Ticket => "UI/ticket_48",
                    ArcadeWallet.Currency.Gold => "UI/coin_48",
                    _ => "UI/star_48"
                }, reward == ArcadeWallet.Currency.Ticket ? SkyTheme : Gold);
                else lampPrizes[i].color = Color.clear;
            }
        }
    }
}
