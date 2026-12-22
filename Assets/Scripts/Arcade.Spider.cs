using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        // Spider has multiple copies of a face. Keep each physical card's ID (0..103)
        // throughout a round and map its 13-card pack to a suit only when needed.
        private const string SpiderSaveKey = "spider.round.v1";
        private static readonly int[] SpiderSuits = {3,0,1,2};
        private int SpiderSuit(int id) => SpiderSuits[id / 13 % level.initial];
        private readonly List<int> spiderCleared = new();
        private int SpiderRuns => spiderCleared.Count / 13;
        private SpiderRound spiderResume;
        private int spiderPending;
        private bool spiderCheckEnd;

        [Serializable]
        private sealed class SpiderRound
        {
            public int difficulty, points;
            public double seconds;
            public int[] sizes, cards, stock, cleared;
        }

        private SpiderRound CaptureSpider() => new()
        {
            difficulty=levelIndex, points=score, seconds=freeTime,
            sizes=cardColumns.Select(c=>c.Count).ToArray(),
            cards=cardColumns.SelectMany(c=>c.Select(v=>(v.Value+1)*(v.Up ? 1 : -1))).ToArray(),
            stock=cardStock.ToArray(), cleared=spiderCleared.ToArray()
        };

        private void SaveSpiderRound()
        {
            if (!inGame || !PlayingSpider || level==null || ended || cardColumns==null) return;
            if (SpiderRuns==8) PlayerPrefs.DeleteKey(SpiderSaveKey);
            else PlayerPrefs.SetString(SpiderSaveKey,JsonUtility.ToJson(CaptureSpider()));
            PlayerPrefs.Save();
        }

        private SpiderRound ReadSpiderRound()
        {
            if (!PlayerPrefs.HasKey(SpiderSaveKey)) return null;
            SpiderRound data;
            try { data=JsonUtility.FromJson<SpiderRound>(PlayerPrefs.GetString(SpiderSaveKey)); }
            catch (ArgumentException) { return null; }
            if (data?.sizes?.Length!=10 || data.cards==null || data.stock==null || data.cleared==null ||
                data.difficulty<0 || data.difficulty>2 || data.seconds<0 || !double.IsFinite(data.seconds) ||
                data.sizes.Any(n=>n<0 || n>104) || data.sizes.Sum()!=data.cards.Length ||
                data.stock.Length>50 || data.stock.Length%10!=0 || data.cleared.Length%13!=0 ||
                data.cleared.Length>=104 || data.points>500+100*(data.cleared.Length/13) ||
                data.cards.Any(n=>n==0 || n< -104 || n>104)) return null;
            var ids=data.cards.Select(v=>Math.Abs(v)-1).Concat(data.stock).Concat(data.cleared);
            if (!ids.OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,104))) return null;
            int pos=0;
            foreach (int length in data.sizes)
            {
                bool open=false;
                for (int j=0;j<length;j++)
                {
                    bool up=data.cards[pos++]>0;
                    if (open && !up) return null;
                    open=up;
                }
                if (length>0 && !open) return null;
            }
            int suits=levelSets[Game.Spider][data.difficulty].initial;
            for (int i=0;i<data.cleared.Length;i++)
                if (Rank(data.cleared[i])!=13-i%13 ||
                    data.cleared[i]/13%suits!=data.cleared[i-i%13]/13%suits) return null;
            return data;
        }

        private void RestoreSpider(SpiderRound data)
        {
            int pos=0;
            for (int col=0;col<10;col++)
            {
                var pile=cardColumns[col];
                pile.Clear();
                for (int j=0;j<data.sizes[col];j++)
                {
                    int id=data.cards[pos++];
                    pile.Add(new PlayingCard(Math.Abs(id)-1,id>0));
                }
            }
            cardStock=new List<int>(data.stock);
            spiderCleared.Clear();
            spiderCleared.AddRange(data.cleared);
            score=data.points;
            cardSource=Pile.None;
        }

        private void DealSpider(int[] deck)
        {
            bool resume=spiderResume!=null;
            spiderPending=0;
            spiderCheckEnd=resume;
            freeTime=0;
            if (resume)
            {
                RestoreSpider(spiderResume);
                freeTime=spiderResume.seconds;
                spiderResume=null;
            }
            else
            {
                score=500;
                spiderCleared.Clear();
                int i=0;
                for (int row=0;row<6;row++)
                    for (int col=0;col<(row==5 ? 4 : 10);col++)
                        cardColumns[col].Add(new PlayingCard(deck[i++],row==(col<4 ? 5 : 4)));
                cardStock=deck.Skip(i).ToList();
            }
            BuildSpiderTable();
            RenderSpider(resume ? SpiderMotion.Still : SpiderMotion.Open);
            SaveSpiderRound();
            tick=()=>AdvanceSpider(Time.unscaledDeltaTime);
        }

        private bool CanSpiderDeal => cardStock.Count>=10 && cardColumns.All(c=>c.Count>0);

        private void DealSpiderRow()
        {
            if (ended || GameplayPaused || freeHolding || SpiderBusy || cardStock.Count==0) return;
            if (!CanSpiderDeal) { FreeMessage("Fill empty columns first"); return; }
            var before=CaptureSpider();
            foreach (var column in cardColumns)
            {
                column.Add(new PlayingCard(cardStock[^1],true));
                cardStock.RemoveAt(cardStock.Count-1);
            }
            CommitSpider(before,SpiderMotion.Deal);
        }

        private bool CanSpiderMove(int target) =>
            target>=0 && target<10 && cardSource==Pile.Column && target!=cardPile &&
            IsCardRun(cardColumns[cardPile],cardAt) && CanPutColumn(target);

        private int BestSpiderTarget(out int weight)
        {
            weight=0;
            int best=-1;
            for (int target=0;target<10;target++)
            {
                if (!CanSpiderMove(target)) continue;
                var pile=cardColumns[target];
                if (pile.Count==0 && cardAt==0) continue;
                int priority=1;
                if (pile.Count>0)
                {
                    priority=20;
                    if (SpiderSuit(pile[^1].Value)==SpiderSuit(FirstSelectedCard()))
                    {
                        priority=100;
                        for (int j=pile.Count-1;j>=0 && IsCardRun(pile,j);j--) priority++;
                    }
                }
                if (priority<=weight) continue;
                best=target;
                weight=priority;
            }
            return best;
        }

        private bool MoveSpider(int target)
        {
            if (!CanSpiderMove(target)) return false;
            var before=CaptureSpider();
            var moving=TakeSelection();
            foreach (int id in moving) cardColumns[target].Add(new PlayingCard(id,true));
            CommitSpider(before,SpiderMotion.Move);
            foreach (int id in moving) spiderViews[id].face.transform.SetAsLastSibling();
            return true;
        }

        private void CommitSpider(SpiderRound before,SpiderMotion motion)
        {
            cardSource=Pile.None;
            PlayGameSound("card");
            // First land the moved/dealt cards. Commit the entire result now, then
            // play the flight to the completed piles once the landing finishes.
            RenderSpider(motion);
            foreach (var column in cardColumns)
            {
                while (column.Count>=13 && IsCardRun(column,column.Count-13))
                {
                    int first=column.Count-13;
                    for (int i=first;i<column.Count;i++) spiderCleared.Add(column[i].Value);
                    column.RemoveRange(first,13);
                    RevealCard(column);
                    spiderPending++;
                }
            }
            if (spiderPending>0)
            {
                score+=100*spiderPending;
                undoHistory.Clear();
            }
            else
            {
                if (motion==SpiderMotion.Move) score--;
                RememberMove(()=> {
                    RestoreSpider(before);
                    PlayGameSound("card");
                    RenderSpider(SpiderMotion.Move);
                    SaveSpiderRound();
                });
            }
            undoButton.interactable=undoHistory.Count>0;
            if (spiderPending==0) freeScore.text=score.ToString();
            spiderCheckEnd=true;
            SaveSpiderRound();
        }

        private int FindSpiderHint()
        {
            int highest=0, source=-1, index=-1, dest=-1;
            for (int col=0;col<10;col++)
            {
                var cards=cardColumns[col];
                for (int row=cards.Count-1;row>=0 && IsCardRun(cards,row);row--)
                {
                    (cardSource,cardPile,cardAt)=(Pile.Column,col,row);
                    int target=BestSpiderTarget(out int weight);
                    if (target<0) continue;
                    if (row>0 && !cards[row-1].Up) weight+=50;
                    weight+=SelectionCount();
                    if (weight<=highest) continue;
                    highest=weight;
                    source=col;
                    index=row;
                    dest=target;
                }
            }
            (cardSource,cardPile,cardAt)=(source>=0 ? Pile.Column : Pile.None,source,index);
            return dest;
        }

        private void CheckSpiderEnd()
        {
            spiderCheckEnd=false;
            bool won=SpiderRuns==8;
            if (!won && (CanSpiderDeal || FindSpiderHint()>=0))
            {
                cardSource=Pile.None;
                return;
            }
            PlayerPrefs.DeleteKey(SpiderSaveKey);
            PlayerPrefs.Save();
            freeHint.gameObject.SetActive(false);
            undoButton.gameObject.SetActive(false);
            gamePauseButton.interactable=false;
            Finish(won ? "Victory" : "No moves left",won);
        }
    }
}
