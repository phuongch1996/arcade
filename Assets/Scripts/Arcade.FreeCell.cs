using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const string FreeSaveKey = "freecell.round.v1";
        private const int FreeStart = 500;
        private double freeTime;
        private FreeRound freeResume;
        private int freeAutoCursor;
        private bool freeCollecting,freeCheckEnd;

        [Serializable]
        private sealed class FreeRound
        {
            public int difficulty, points;
            public double seconds;
            public int[] sizes, cards, cells, foundations;
            public bool collecting,checkEnd;
        }

        private FreeRound ReadFreeRound()
        {
            if (!PlayerPrefs.HasKey(FreeSaveKey)) return null;
            FreeRound data;
            try { data = JsonUtility.FromJson<FreeRound>(PlayerPrefs.GetString(FreeSaveKey)); }
            catch (ArgumentException) { return null; }
            if (data?.cards == null || data.sizes?.Length != 8 || data.cells?.Length != 4 ||
                data.foundations?.Length != 4 || data.difficulty < 0 || data.difficulty > 2 ||
                data.sizes.Any(n=>n<0 || n>52) || data.sizes.Sum()!=data.cards.Length ||
                data.foundations.Any(n=>n<0 || n>13) || data.cells.Any(v=>v < -1) ||
                data.points > FreeStart || data.seconds < 0 || data.foundations.Sum()==52) return null;
            var cards = data.cards.Concat(data.cells.Where(v=>v>=0)).Concat(
                data.foundations.SelectMany((count,suit)=>Enumerable.Range(suit*13,count)));
            return cards.OrderBy(v=>v).SequenceEqual(Enumerable.Range(0,52)) ? data : null;
        }

        private FreeRound CaptureFreeRound() => new()
        {
            difficulty=levelIndex, points=score, seconds=freeTime, collecting=freeCollecting, checkEnd=freeCheckEnd,
            sizes=cardColumns.Select(c=>c.Count).ToArray(),
            cards=cardColumns.SelectMany(c=>c.Select(v=>v.Value)).ToArray(),
            cells=(int[])freeCells.Clone(), foundations=(int[])cardFoundations.Clone()
        };

        private void SaveFreeRound()
        {
            if (!inGame || !PlayingFreeCell || level == null || ended || cardColumns == null) return;
            PlayerPrefs.SetString(FreeSaveKey,JsonUtility.ToJson(CaptureFreeRound()));
            PlayerPrefs.Save();
        }

        private void RestoreFreeLayout(FreeRound data)
        {
            int at=0;
            for (int i=0;i<8;i++)
            {
                cardColumns[i].Clear();
                for (int j=0;j<data.sizes[i];j++) cardColumns[i].Add(new PlayingCard(data.cards[at++],true));
            }
            freeCells=data.cells;
            cardFoundations=data.foundations;
            cardSource=Pile.None;
        }

        private void DealFreeCell(int[] deck)
        {
            score=FreeStart;
            freeTime=0;
            freeCollecting=freeCheckEnd=false;
            freeAutoCursor=0;
            if (freeResume!=null)
            {
                RestoreFreeLayout(freeResume);
                score=freeResume.points;
                freeTime=freeResume.seconds;
                freeCollecting=freeResume.collecting;
                freeCheckEnd=freeResume.checkEnd;
                freeResume=null;
            }
            else
            {
                int start=0;
                for (int col=0;col<8;col++)
                {
                    int count=col<4 ? 7 : 6;
                    var group=deck.Skip(start).Take(count).ToArray();
                    ArrangeFreeColumn(group,level.difficulty);
                    foreach (int value in group) cardColumns[col].Add(new PlayingCard(value,true));
                    start+=count;
                }
            }
            BuildFreeTable();
            RenderFreeCards(false);
            SaveFreeRound();
            tick=TickFreeCell;
        }

        // Difficulty is measured separately in each column by the fraction of lower ranks buried under higher ones.
        private static float FreeDifficulty(int[] cards)
        {
            int pairs=0;
            for (int i=0;i<cards.Length;i++)
                for (int j=i+1;j<cards.Length;j++)
                    if (Rank(cards[i])<Rank(cards[j])) pairs++;
            return 2f*pairs/(cards.Length*(cards.Length-1));
        }

        private void ArrangeFreeColumn(int[] cards,int difficulty)
        {
            float min=difficulty==0 ? 0 : difficulty==1 ? .25f : .75f;
            float max=difficulty==0 ? .25f : difficulty==1 ? .75f : 1;
            for(int attempt=0;attempt<256;attempt++)
            {
                float ratio=FreeDifficulty(cards);
                if(ratio>=min && ratio<=max) return;
                Shuffle(cards);
            }
            // Ties can make the hardest band unreachable. Avoid an unbounded reshuffle.
            Array.Sort(cards,(a,b)=>(Rank(a)-Rank(b))*(difficulty==0 ? -1 : 1));
        }

        private int FreeCapacity(int column)
        {
            int spare=cardColumns.Count(c=>c.Count==0)-(cardColumns[column].Count==0 ? 1 : 0);
            return (1+freeCells.Count(c=>c<0))*(1+spare);
        }

        // Targets 0..7 are columns, 8..11 are free cells and 12..15 are foundations indexed by suit.
        private bool SelectFreeCard(int source,int at)
        {
            if (source<0 || source>=12) return false;
            if (source>=8)
            {
                if (freeCells[source-8]<0) return false;
                (cardSource,cardPile,cardAt)=(Pile.Cell,source-8,0);
            }
            else
            {
                var col=cardColumns[source];
                if (at<0 || at>=col.Count || !IsCardRun(col,at)) return false;
                (cardSource,cardPile,cardAt)=(Pile.Column,source,at);
            }
            return true;
        }

        private bool CanFreeMove(int target)
        {
            if (cardSource==Pile.None || target<0 || target>=16) return false;
            if (target<8) return !(cardSource==Pile.Column && cardPile==target) && CanPutColumn(target);
            if (SelectionCount()!=1) return false;
            if (target<12) return cardSource==Pile.Column && freeCells[target-8]<0;
            int card=FirstSelectedCard();
            return target==12+Suit(card) && cardFoundations[Suit(card)]+1==Rank(card);
        }

        private int BestFreeTarget(out int priority)
        {
            priority=0;
            int foundation=12+Suit(FirstSelectedCard());
            if (CanFreeMove(foundation)) { priority=10000; return foundation; }
            int best=-1;
            for (int col=0;col<8;col++)
            {
                if (!CanFreeMove(col)) continue;
                if (cardSource==Pile.Cell) { priority=1000; return col; }
                var dest=cardColumns[col];
                int weight=dest.Count==0 ? 2 : 2*SelectionCount();
                for (int i=dest.Count-1;i>=0 && IsCardRun(dest,i);i--) weight++;
                if (weight>priority) { priority=weight; best=col; }
            }
            if (best>=0) return best;
            for(int slot=8;slot<12;slot++)
                if (CanFreeMove(slot)) { priority=1; return slot; }
            return -1;
        }

        private bool FindFreeHint()
        {
            for (int cell=8;cell<12;cell++)
                if (SelectFreeCard(cell,0) && BestFreeTarget(out _)>=0) return true;
            int highest=0, source=-1, first=-1;
            for (int col=0;col<8;col++)
                for (int i=cardColumns[col].Count-1;i>=0 && SelectFreeCard(col,i);i--)
                {
                    BestFreeTarget(out int weight);
                    if (weight<=highest) continue;
                    highest=weight;
                    source=col;
                    first=i;
                }
            cardSource=Pile.None;
            return SelectFreeCard(source,first);
        }

        private bool MoveFreeCards(int target,bool automatic=false)
        {
            if (!CanFreeMove(target)) return false;
            var before=CaptureFreeRound();
            RememberMove(()=>
            {
                RestoreFreeLayout(before);
                score--;
                freeCollecting=freeCheckEnd=false;
                RenderFreeCards(true);
                SaveFreeRound();
            });
            // TapTap starts its sweep from cards exposed BEFORE the move. An ace just
            // uncovered by a normal transfer stays on the table until the next turn.
            bool Ready(int value) => value>=0 && cardFoundations[Suit(value)]+1==Rank(value);
            freeCollecting=automatic || cardColumns.Any(c=>c.Count>0 && Ready(c[^1].Value)) || freeCells.Any(Ready);
            freeCheckEnd=true;
            int[] cards=TakeSelection();
            if (target<8)
                foreach(int card in cards) cardColumns[target].Add(new PlayingCard(card,true));
            else if (target<12) freeCells[target-8]=cards[0];
            else cardFoundations[target-12]++;
            cardSource=Pile.None;
            // The reference charges both the manual move and the collection on a direct foundation tap.
            score-=target>=12 && !automatic ? 2 : 1;
            if (!automatic) freeAutoCursor=0;
            PlayGameSound("card");
            RenderFreeCards(true,automatic ? .105f : .18f);
            foreach (int card in cards) freeViews[card].face.transform.SetAsLastSibling();
            return true;
        }

        private void AdvanceFreeCollection()
        {
            // Visit the exposed cards left to right, then the four cells. Repeat until no suit advances.
            for (int step=0;step<12;step++)
            {
                int source=freeAutoCursor;
                freeAutoCursor=(freeAutoCursor+1)%12;
                if (!SelectFreeCard(source,source<8 ? cardColumns[source].Count-1 : 0)) continue;
                if (MoveFreeCards(12+Suit(FirstSelectedCard()),true)) return;
            }
            cardSource=Pile.None;
            freeCollecting=false;
            CheckFreeResult();
        }

        private void CheckFreeResult()
        {
            freeCheckEnd=false;
            bool won=cardFoundations.Sum()==52;
            if (!won && FindFreeHint())
            {
                cardSource=Pile.None;
                SaveFreeRound();
                return;
            }
            int unit=60*(level.difficulty+1);
            float bonus=Mathf.Clamp01((5*unit-(float)freeTime)/(4*unit));
            score=(int)(score*(1+bonus));
            PlayerPrefs.DeleteKey(FreeSaveKey);
            PlayerPrefs.Save();
            freeHint.interactable=undoButton.interactable=gamePauseButton.interactable=false;
            Finish($"{(won ? "Victory" : "No moves left")}   {score}",won);
        }
    }
}

