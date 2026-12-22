using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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
        private int cardPile, cardAt;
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
            cardSource = Pile.None;
            cardFoundations = new int[4];
            freeCells = new[] { -1, -1, -1, -1 };
            cardWaste = new List<int>();
            int[] deck = Enumerable.Range(0, level.count).ToArray();
            Shuffle(deck);
            int count = level.columns;
            cardColumns = Enumerable.Range(0, count).Select(_ => new List<PlayingCard>()).ToArray();
            if (PlayingKlondike) DealKlondike(deck);
            else if (PlayingFreeCell) DealFreeCell(deck);
            else DealSpider(deck);
        }

        private static string CardName(int card)
        {
            string rank = Rank(card) switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", int n => n.ToString() };
            return rank + CardSuits[Suit(card)];
        }

        private void DrawStock()
        {
            if (ended || GameplayPaused) return;
            if (PlayingKlondike) DrawKlondikeStock();
            else if (PlayingSpider) DealSpiderRow();
        }

        private bool IsCardRun(List<PlayingCard> cards, int first)
        {
            if (!cards[first].Up) return false;
            for (int i = first + 1; i < cards.Count; i++)
            {
                if (!cards[i].Up || Rank(cards[i-1].Value) != Rank(cards[i].Value) + 1) return false;
                if (PlayingSpider ? SpiderSuit(cards[i-1].Value) != SpiderSuit(cards[i].Value) : RedSuit(cards[i-1].Value) == RedSuit(cards[i].Value)) return false;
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

    }
}
