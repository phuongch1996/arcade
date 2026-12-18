using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const string KlSaveKey = "klondike.round.v1";
        private const int KlStart = 500;
        private KlRound klResume;
        private bool klCheckEnd;

        [Serializable]
        private sealed class KlRound
        {
            public int difficulty, points;
            public double seconds;
            public int[] sizes, cards, foundations, stock, waste;
        }

        private KlRound CaptureKlondike() => new()
        {
            difficulty = levelIndex, points = score, seconds = freeTime,
            sizes = cardColumns.Select(c => c.Count).ToArray(),
            // Signed one-based IDs retain the exact face-down boundary of each column.
            cards = cardColumns.SelectMany(c => c.Select(v => (v.Value+1)*(v.Up ? 1 : -1))).ToArray(),
            stock = cardStock.ToArray(), waste = cardWaste.ToArray(), foundations = (int[])cardFoundations.Clone()
        };

        private void SaveKlondikeRound()
        {
            if (!inGame || !PlayingKlondike || level == null || ended || cardColumns == null) return;
            PlayerPrefs.SetString(KlSaveKey, JsonUtility.ToJson(CaptureKlondike()));
            PlayerPrefs.Save();
        }

        private KlRound ReadKlondikeRound()
        {
            if (!PlayerPrefs.HasKey(KlSaveKey)) return null;
            KlRound data;
            try { data = JsonUtility.FromJson<KlRound>(PlayerPrefs.GetString(KlSaveKey)); }
            catch (ArgumentException) { return null; }
            if (data?.sizes?.Length != 7 || data.foundations?.Length != 4 || data.cards == null ||
                data.stock == null || data.waste == null || data.difficulty < 0 || data.difficulty > 2 ||
                data.points > KlStart || data.seconds < 0 || !double.IsFinite(data.seconds) ||
                data.sizes.Any(n=>n<0 || n>52) || data.sizes.Sum()!=data.cards.Length ||
                data.cards.Any(n=>n==0 || n< -52 || n>52) || data.stock.Length+data.waste.Length>24 ||
                data.foundations.Any(n=>n<0 || n>13) || data.foundations.Sum()==52) return null;
            var ids = data.cards.Select(n=>Math.Abs(n)-1).Concat(data.stock).Concat(data.waste)
                .Concat(data.foundations.SelectMany((count,suit)=>Enumerable.Range(suit*13,count)));
            if (!ids.OrderBy(n=>n).SequenceEqual(Enumerable.Range(0,52))) return null;
            int pos = 0;
            foreach (int count in data.sizes)
            {
                int previous = 0;
                for (int i=0; i<count; i++)
                {
                    int id = data.cards[pos++];
                    if (previous>0 && (id<0 || Rank(previous-1)!=Rank(id-1)+1 || RedSuit(previous-1)==RedSuit(id-1))) return null;
                    previous = id;
                }
                if (previous<0) return null;
            }
            return data;
        }

        private void RestoreKlondike(KlRound data)
        {
            int pos=0;
            for (int col=0; col<7; col++)
            {
                var column=cardColumns[col];
                column.Clear();
                for (int j=0; j<data.sizes[col]; j++)
                {
                    int id=data.cards[pos++];
                    column.Add(new PlayingCard(Math.Abs(id)-1,id>0));
                }
            }
            cardFoundations=data.foundations;
            cardStock=new List<int>(data.stock);
            cardWaste=new List<int>(data.waste);
            cardSource=Pile.None;
        }

        private void DealKlondike(int[] deck)
        {
            score=KlStart;
            freeTime=0;
            klCheckEnd=false;
            if (klResume!=null)
            {
                RestoreKlondike(klResume);
                score=klResume.points;
                freeTime=klResume.seconds;
                klResume=null;
            }
            else
            {
                BalanceKlondike(deck);
                int at=0;
                for (int col=0; col<7; col++)
                    for (int i=0; i<=col; i++) cardColumns[col].Add(new PlayingCard(deck[at++],i==col));
                cardStock=deck.Skip(at).ToList();
            }
            BuildKlondikeTable();
            RenderKlondike(0);
            SaveKlondikeRound();
            tick=TickKlondike;
        }

        private void BalanceKlondike(int[] deck)
        {
            // Reduce suit clusters, then favor low ranks on the exposed row and at the stock boundary.
            int[] accessible={0,2,5,9,14,20,27,28,29,30};
            for (int pass=0; pass<10; pass++)
            {
                bool changed=false;
                for (int col=0; col<7; col++)
                {
                    int last=accessible[col];
                    for (int suit=0; suit<4; suit++)
                    {
                        int count=0;
                        for (int i=last-col; i<=last; i++) if (Suit(deck[i])==suit) count++;
                        if (count<=(col+1)*.6f) continue;
                        for (int attempt=0; attempt<5; attempt++)
                        {
                            int other=random.Next(28);
                            if (Suit(deck[other])==suit) continue;
                            (deck[last],deck[other])=(deck[other],deck[last]);
                            changed=true;
                            break;
                        }
                        break;
                    }
                }
                if (!changed) break;
            }
            int low=accessible.Count(i=>Rank(deck[i])<=4);
            for (int attempt=0; attempt<20 && low<3; attempt++)
            {
                int a=accessible[random.Next(accessible.Length)], b=random.Next(52);
                if (accessible.Contains(b) || Rank(deck[a])<=4 || Rank(deck[b])>4) continue;
                (deck[a],deck[b])=(deck[b],deck[a]);
                low++;
            }
        }

        private void RememberKlondike()
        {
            var before=CaptureKlondike();
            RememberMove(()=>
            {
                RestoreKlondike(before);
                CommitKlondike(.4f);
            });
        }

        private void CommitKlondike(float duration)
        {
            score--;
            cardSource=Pile.None;
            PlayGameSound("card");
            RenderKlondike(duration);
            klCheckEnd=true;
            SaveKlondikeRound();
        }

        private void DrawKlondikeStock()
        {
            if (ended || GameplayPaused || freeHolding || cardStock.Count+cardWaste.Count==0) return;
            RememberKlondike();
            if (cardStock.Count==0)
            {
                cardWaste.Reverse();
                cardStock.AddRange(cardWaste);
                cardWaste.Clear();
            }
            else
            {
                for (int i=0; i<level.initial && cardStock.Count>0; i++)
                {
                    cardWaste.Add(cardStock[^1]);
                    cardStock.RemoveAt(cardStock.Count-1);
                }
            }
            CommitKlondike(.4f);
        }

        // 0..6 are tableau columns. 7..10 are the four foundations, indexed by suit.
        private bool CanKlondikeMove(int target)
        {
            if (target<0 || target>10 || cardSource==Pile.None) return false;
            if (target<7) return !(cardSource==Pile.Column && cardPile==target) && CanPutColumn(target);
            int card=FirstSelectedCard();
            return SelectionCount()==1 && Suit(card)==target-7 && Rank(card)==cardFoundations[target-7]+1;
        }

        private int BestKlondikeTarget(out int priority)
        {
            int home=7+Suit(FirstSelectedCard());
            if (CanKlondikeMove(home)) { priority=10000; return home; }
            int best=-1;
            priority=0;
            for (int col=0; col<7; col++)
            {
                if (!CanKlondikeMove(col)) continue;
                int weight=SelectionCount()+cardColumns[col].Count(c=>c.Up);
                if (weight<=priority) continue;
                priority=weight;
                best=col;
            }
            return best;
        }

        private bool MoveKlondike(int target)
        {
            if (!CanKlondikeMove(target)) return false;
            RememberKlondike();
            int[] cards=TakeSelection();
            if (target<7)
                foreach (int card in cards) cardColumns[target].Add(new PlayingCard(card,true));
            else cardFoundations[target-7]++;
            CommitKlondike(.2f);
            foreach (int card in cards) freeViews[card].face.transform.SetAsLastSibling();
            return true;
        }

        private bool FindKlondikeHint()
        {
            int best=0, source=-1, index=-1;
            for (int col=0; col<7; col++)
                for (int i=cardColumns[col].Count-1; i>=0 && cardColumns[col][i].Up; i--)
                {
                    (cardSource,cardPile,cardAt)=(Pile.Column,col,i);
                    BestKlondikeTarget(out int weight);
                    if (weight<=best) continue;
                    best=weight;
                    source=col;
                    index=i;
                }
            if (source>=0)
            {
                (cardSource,cardPile,cardAt)=(Pile.Column,source,index);
                return true;
            }
            if (cardWaste.Count>0)
            {
                cardSource=Pile.Waste;
                if (BestKlondikeTarget(out _)>=0) return true;
            }
            cardSource=Pile.None;
            return cardStock.Count+cardWaste.Count>0;
        }

        private void CheckKlondikeEnd()
        {
            klCheckEnd=false;
            bool won=cardFoundations.Sum()==52;
            if (!won && (cardStock.Count+cardWaste.Count>0 || cardColumns.Any(c=>c.Count==0) || FindKlondikeHint()))
            {
                cardSource=Pile.None;
                return;
            }
            float fast=180+90*level.difficulty;
            float bonus=Mathf.Clamp01((3*fast-(float)freeTime)/(2*fast));
            score=(int)(score*(1+bonus));
            PlayerPrefs.DeleteKey(KlSaveKey);
            PlayerPrefs.Save();
            freeHint.interactable=undoButton.interactable=gamePauseButton.interactable=false;
            PlayGameSound(won ? "won" : "lost");
            Finish($"{(won ? "Victory" : "No moves left")}   {score}",won);
        }
    }
}
