using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private enum Pile { None, Column, Waste, Cell, Foundation }
        private struct PlayingCard
        {
            public int Value;
            public bool Up;
            public PlayingCard(int value, bool up) { Value = value; Up = up; }
        }

        private List<PlayingCard>[] cardColumns;
        private List<int> cardStock, cardWaste;
        private int[] cardFoundations, freeCells;
        private Pile cardSource;
        private int cardPile, cardAt, cardMoves, spiderRuns;
        private RectTransform cardTable;
        private static readonly string[] CardSuits = { "♣", "♦", "♥", "♠" };

        private bool PlayingSpider => current == Game.Spider;
        private bool PlayingKlondike => current == Game.Klondike;
        private bool PlayingFreeCell => current == Game.FreeCell;
        private static int Rank(int card) => card % 13 + 1;
        private static int Suit(int card) => card / 13;
        private static bool RedSuit(int card) => Suit(card) == 1 || Suit(card) == 2;

        private void StartSolitaire()
        {
            cardMoves = spiderRuns = 0;
            cardSource = Pile.None;
            cardFoundations = new int[4];
            freeCells = new[] { -1, -1, -1, -1 };
            cardWaste = new List<int>();
            int[] deck = PlayingSpider ? Enumerable.Range(0, level.count).Select(i => i % (13 * level.initial)).ToArray() :
                Enumerable.Range(0, level.count).ToArray();
            Shuffle(deck);
            int count = level.columns;
            cardColumns = Enumerable.Range(0, count).Select(_ => new List<PlayingCard>()).ToArray();
            int index = 0;
            if (PlayingKlondike)
            {
                DealKlondike(deck);
                return;
            }
            if (PlayingFreeCell)
            {
                DealFreeCell(deck);
                return;
            }
            for (int c = 0; c < count; c++)
            {
                int length = c < 4 ? 6 : 5;
                for (int i = 0; i < length; i++)
                    cardColumns[c].Add(new PlayingCard(deck[index++], i == length - 1));
            }
            cardStock = deck.Skip(index).ToList();
            cardTable = Stack(body, new RectOffset(14, 14, 14, 14), 12);
            var felt = cardTable.gameObject.AddComponent<Image>();
            StyleFrame(felt, new Color32(29, 99, 75, 255));
            felt.raycastTarget = false;
            var support = AddUndoRow(allowUnlimited: false);
            Button(support, "Hint   •   1", ShowCardHint, SkyTheme, 23, icon: "UI/ticket_48");
            DrawSolitaire();
        }

        private static string CardName(int card)
        {
            string rank = Rank(card) switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", int n => n.ToString() };
            return rank + CardSuits[Suit(card)];
        }

        private Button CardButton(Transform parent, string text, Action click, int value, bool selected)
        {
            var button = Button(parent, text, click, selected ? Gold : value >= 0 ? Ink : Panel, 21, ButtonKind.Tile);
            if (value < 0) return button;
            var face = Piece(button, "PlayingCards/Face", 0);
            face.color = selected ? Gold : Ink;
            var suit = Piece(button, "PlayingCards/Suits/" + value, 0);
            suit.color = RedSuit(value) ? new Color32(155, 39, 63, 255) : Background;
            var rank = Piece(button, "PlayingCards/Ranks/" + (Rank(value) - 1), 0);
            rank.color = suit.color;
            var label = button.GetComponentInChildren<Text>();
            label.enabled = suit.sprite == null || rank.sprite == null;
            label.color = suit.color;
            return button;
        }

        private void DrawSolitaire()
        {
            Clear(cardTable);
            SetGameStatus($"Complete runs {spiderRuns}/8", $"{cardMoves} moves");
            var trays = Row(cardTable, 65);
            Button(trays, $"Deal row ({cardStock.Count / 10})", DrawStock, Tile, 24, icon: "UI/copy_48");
            Label(trays, "K → A in matching suits", 23, -1, Muted);
            var columnRow = Row(cardTable, 542);
            for (int i = 0; i < cardColumns.Length; i++) DrawCardColumn(columnRow, i);
        }

        private void DrawCardColumn(Transform root, int column)
        {
            var slot = Element($"Column {column + 1}", root);
            var cards = cardColumns[column];
            if (cards.Count == 0)
            {
                var pad = CardButton(slot, "+", () => TapColumn(column, -1), -1, false);
                PinCard((RectTransform)pad.transform, 0);
                return;
            }
            int exposed = cards.Count(c => c.Up);
            float openStep = Mathf.Min(30, (460f - (cards.Count - exposed) * 11) / Mathf.Max(1, exposed - 1));
            float top = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                int index = i;
                var card = cards[i];
                var button = CardButton(slot, card.Up ? CardName(card.Value) : "", card.Up ? () => TapColumn(column, index) : null,
                    card.Up ? card.Value : -1, cardSource == Pile.Column && cardPile == column && i >= cardAt);
                PinCard((RectTransform)button.transform, top);
                if (!card.Up)
                {
                    Piece(button, "PlayingCards/Back", 0);
                    Piece(button, "PlayingCards/BackMark", 0);
                }
                var label = button.GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.fontSize = PlayingSpider ? 17 : 22;
                    label.alignment = TextAnchor.UpperCenter;
                    label.rectTransform.offsetMax = new Vector2(0, -3);
                }
                top += card.Up ? openStep : 11;
            }
        }

        private static void PinCard(RectTransform rect, float top)
        {
            rect.anchorMin = new Vector2(0,1);
            rect.anchorMax = new Vector2(1,1);
            rect.pivot = new Vector2(.5f,1);
            rect.sizeDelta = new Vector2(0, 65);
            rect.anchoredPosition = new Vector2(0, -top);
        }

        private void DrawStock()
        {
            if (ended || PlayingFreeCell) return;
            if (PlayingKlondike) { DrawKlondikeStock(); return; }
            if (cardStock.Count == 0) return;
            if (cardColumns.Any(c => c.Count == 0))
            {
                SetGameStatus("Fill empty columns before dealing");
                return;
            }
            cardSource = Pile.None;
            RememberCardMove();
            foreach (var column in cardColumns)
            {
                column.Add(new PlayingCard(cardStock[^1], true));
                cardStock.RemoveAt(cardStock.Count - 1);
            }
            CompleteCardMove();
        }

        private void TapColumn(int column, int at)
        {
            if (ended) return;
            if (cardSource != Pile.None && !(cardSource == Pile.Column && cardPile == column))
            {
                if (CanPutColumn(column))
                {
                    RememberCardMove();
                    var moving = TakeSelection();
                    foreach (int card in moving) cardColumns[column].Add(new PlayingCard(card, true));
                    CompleteCardMove();
                    return;
                }
            }
            if (at >= 0 && IsCardRun(cardColumns[column], at))
                SelectCard(Pile.Column, column, at);
            else if (cardSource != Pile.None) SetGameStatus("That stack cannot go here");
        }

        private bool IsCardRun(List<PlayingCard> cards, int first)
        {
            if (!cards[first].Up) return false;
            for (int i = first + 1; i < cards.Count; i++)
            {
                if (!cards[i].Up || Rank(cards[i-1].Value) != Rank(cards[i].Value) + 1) return false;
                if (PlayingSpider ? Suit(cards[i-1].Value) != Suit(cards[i].Value) : RedSuit(cards[i-1].Value) == RedSuit(cards[i].Value)) return false;
            }
            return true;
        }

        private int SelectionCount() => cardSource == Pile.Column ? cardColumns[cardPile].Count - cardAt : 1;

        private int FirstSelectedCard() => cardSource switch
        {
            Pile.Column => cardColumns[cardPile][cardAt].Value,
            Pile.Waste => cardWaste[^1],
            Pile.Cell => freeCells[cardPile],
            Pile.Foundation => cardPile * 13 + cardFoundations[cardPile] - 1,
            _ => -1
        };

        private bool CanPutColumn(int column)
        {
            var target = cardColumns[column];
            int card = FirstSelectedCard();
            if (PlayingFreeCell)
            {
                if (SelectionCount() > FreeCapacity(column)) return false;
            }
            if (target.Count == 0) return true;
            int top = target[^1].Value;
            return Rank(top) == Rank(card) + 1 && (PlayingSpider || RedSuit(top) != RedSuit(card));
        }

        private void SelectCard(Pile source, int pile, int at)
        {
            cardSource = cardSource == source && cardPile == pile && cardAt == at ? Pile.None : source;
            cardPile = pile;
            cardAt = at;
            DrawSolitaire();
        }

        private int[] TakeSelection()
        {
            int first = FirstSelectedCard();
            switch (cardSource)
            {
                case Pile.Column:
                    var column = cardColumns[cardPile];
                    int[] moving = column.Skip(cardAt).Select(c => c.Value).ToArray();
                    column.RemoveRange(cardAt, moving.Length);
                    RevealCard(column);
                    return moving;
                case Pile.Waste: cardWaste.RemoveAt(cardWaste.Count - 1); break;
                case Pile.Cell: freeCells[cardPile] = -1; break;
                case Pile.Foundation: cardFoundations[cardPile]--; break;
            }
            return new[] { first };
        }

        private static void RevealCard(List<PlayingCard> column)
        {
            if (column.Count > 0)
                column[^1] = new PlayingCard(column[^1].Value, true);
        }

        private void CompleteCardMove()
        {
            PlayGameSound("card");
            cardMoves++;
            cardSource = Pile.None;
            AfterCardMove();
        }

        private void AfterCardMove()
        {
            if (PlayingSpider)
            {
                foreach (var column in cardColumns)
                {
                    while (column.Count >= 13)
                    {
                        int start = column.Count - 13;
                        if (Rank(column[start].Value) != 13 || !IsCardRun(column, start)) break;
                        column.RemoveRange(start, 13);
                        spiderRuns++;
                        RevealCard(column);
                    }
                }
                score = spiderRuns * 13;
            }
            else score = cardFoundations.Sum();

            DrawSolitaire();
            if (score == (PlayingSpider ? 104 : 52)) Finish($"Table cleared in {cardMoves} moves", won: true);
        }

        private void RememberCardMove()
        {
            var columns = cardColumns.Select(column => new List<PlayingCard>(column)).ToArray();
            var stock = new List<int>(cardStock);
            var waste = new List<int>(cardWaste);
            var foundations = (int[])cardFoundations.Clone();
            var cells = (int[])freeCells.Clone();
            int moves = cardMoves, runs = spiderRuns, points = score;
            RememberMove(() =>
            {
                cardColumns = columns;
                cardStock = stock;
                cardWaste = waste;
                cardFoundations = foundations;
                freeCells = cells;
                cardMoves = moves;
                spiderRuns = runs;
                cardSource = Pile.None;
                score = points;
                DrawSolitaire();
            });
        }

        private void ShowCardHint()
        {
            if (ended) return;
            var before = (cardSource, cardPile, cardAt);
            string hint = FindCardHint();
            var selected = (cardSource, cardPile, cardAt);
            (cardSource, cardPile, cardAt) = before;
            if (hint == null)
            {
                SetGameStatus("No available move");
                return;
            }
            if (!SpendSupportTicket(allowUnlimited: false)) return;
            (cardSource, cardPile, cardAt) = selected;
            DrawSolitaire();
            SetGameStatus(hint);
        }

        private string FindCardHint()
        {
            for (int i = 0; i < cardColumns.Length; i++)
            {
                var column = cardColumns[i];
                for (int first = column.Count - 1; first >= 0 && IsCardRun(column, first); first--)
                {
                    (cardSource, cardPile, cardAt) = (Pile.Column, i, first);
                    string hint = CheckCardHint($"Column {i + 1}");
                    if (hint != null) return hint;
                }
            }
            if (cardWaste.Count > 0)
            {
                cardSource = Pile.Waste;
                string hint = CheckCardHint("Waste");
                if (hint != null) return hint;
            }
            for (int i = 0; i < freeCells.Length; i++)
            {
                if (freeCells[i] < 0) continue;
                (cardSource, cardPile) = (Pile.Cell, i);
                string hint = CheckCardHint($"Free cell {i + 1}");
                if (hint != null) return hint;
            }
            cardSource = Pile.None;
            if (PlayingSpider) return cardStock.Count > 0 && cardColumns.All(column => column.Count > 0) ? "Deal a row" : null;
            return cardStock.Count > 0 || cardWaste.Count > 0 ? "Draw from the stock" : null;
        }

        private string CheckCardHint(string source)
        {
            int card = FirstSelectedCard();
            if (!PlayingSpider && SelectionCount() == 1 && cardFoundations[Suit(card)] + 1 == Rank(card))
                return $"{source} → foundation";
            for (int i = 0; i < cardColumns.Length; i++)
            {
                if (cardSource == Pile.Column && (cardPile == i || cardAt == 0 && cardColumns[i].Count == 0)) continue;
                if (CanPutColumn(i)) return $"{source} → column {i + 1}";
            }
            return null;
        }

    }
}
