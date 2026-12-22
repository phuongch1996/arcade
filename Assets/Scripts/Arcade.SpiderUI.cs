using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const float SpiderTop=370, SpiderWidth=64, SpiderHeight=96;
        private static readonly Color32[] SpiderColors={
            new(23,201,225,255),new(67,133,255,255),new(255,205,21,255),new(247,91,155,255)
        };
        private enum SpiderMotion { Still, Open, Move, Deal, Collect }
        private SpiderMotion spiderMotion;
        private readonly FreeCardView[] spiderViews=new FreeCardView[104];
        private readonly float[] spiderDelay=new float[104];
        private readonly float[,] spiderOffsets=new float[10,104];
        private readonly Image[] spiderSlots=new Image[10], spiderSparks=new Image[24];
        private bool spiderStockPressed;
        private int spiderFinger;
        private float spiderAnimation;
        private Vector2 spiderBurst;
        private bool SpiderBusy => spiderPending>0 || (freeTween>0 && spiderMotion!=SpiderMotion.Move);

        private static readonly Color32 SpiderTeal=new(38,172,193,255);
        private static readonly Color32 SpiderBlue=new(24,109,173,255);
        private readonly Sprite[] spiderDeck=new Sprite[56];
        private int spiderHover=-1;
        private RectTransform spiderPreview;

        // Tools/PocketArt/SpiderCards.cs draws the deck from the top left.
        private Sprite SpiderSprite(int frame)
        {
            if(spiderDeck[frame]) return spiderDeck[frame];
            var texture=LoadArt(FreeArt+"Spider").texture;
            int w=texture.width/8, h=texture.height/7;
            var crop=new Rect(frame%8*w,(6-frame/8)*h,w,h);
            return spiderDeck[frame]=Sprite.Create(texture,crop,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        private Image SpiderImage(Transform parent,int frame)
        {
            var image=Element("Card art",parent).gameObject.AddComponent<Image>();
            image.sprite=SpiderSprite(frame);
            image.raycastTarget=false;
            Stretch(image.rectTransform);
            return image;
        }

        private void ShowSpiderSide(int id,bool up)
        {
            var view=spiderViews[id];
            view.symbol.sprite=SpiderSprite(up ? SpiderSuit(id)*13+Rank(id)-1 : 52+freeSkin);
            view.showingFace=up;
        }

        private void StyleSolitaireToolbar()
        {
            foreach (var button in gameToolbar.GetComponentsInChildren<Button>())
                Size((RectTransform)button.transform, 72, 72);
        }

        private void SpiderStats(RectTransform parent,bool preview)
        {
            if(preview) spiderPreview=parent;
            freeScore=BeatText(parent,preview ? "0" : score.ToString(),182,38,356,66,54);
            freeClock=BeatText(parent,"00:00",212,105,296,40,33);
            BeatText(parent,"Best "+(preview ? 0 : PlayerPrefs.GetInt(LevelScoreKey())),190,153,340,36,25);
        }

        private void FitSpider()
        {
            if (!cardTable || cardTable.parent!=page) return;
            float space=page.rect.height-page.GetComponent<VerticalLayoutGroup>().padding.bottom-115;
            if(level==null)
            {
                // Keep the score preview above the selector, even on short displays.
                float factor=Mathf.Max(.1f,Mathf.Min(1,Mathf.Min(page.rect.width/720,space/(218+cardTable.sizeDelta.y))));
                spiderPreview.localScale=cardTable.localScale=Vector3.one*factor;
                float halfHeight=cardTable.sizeDelta.y*factor*.5f;
                float center=Mathf.Clamp(page.rect.height*.5f,115+206*factor+halfHeight,115+space-halfHeight-12*factor);
                cardTable.anchoredPosition=Vector2.up*(page.rect.height*.5f-center);
                return;
            }
            float scale=Mathf.Max(.1f,Mathf.Min(page.rect.width/720,space/780));
            cardTable.localScale=Vector3.one*scale;
            float height=space/scale;
            if (Mathf.Approximately(cardTable.sizeDelta.y,height)) return;
            cardTable.sizeDelta=new Vector2(720,height);
            if (spiderViews[0]?.face && spiderViews[0].face.transform.parent==cardTable)
            {
                spiderStockPressed=freeHolding=false;
                cardSource=Pile.None;
                spiderPending=0;
                RenderSpider(SpiderMotion.Still);
            }
        }

        private void BuildSpiderTable()
        {
            BuildSolitaireTable(UndoSpider,HintSpider);
            FitSpider();
            spiderStockPressed=false;
            spiderHover=-1;
            for (int col=0;col<10;col++)
            {
                var empty=BeatBox(cardTable,"Empty column",4+72*col,SpiderTop,64,96,FreeGrey);
                BeatBox(empty.transform,"Inset",2,2,60,92,Color.black);
                spiderSlots[col]=empty;
            }
            for (int id=0;id<104;id++)
            {
                int value=SpiderSuit(id)*13+Rank(id)-1;
                var face=BeatBox(cardTable,CardName(value),0,0,SpiderWidth,SpiderHeight,FreeGrey);
                face.pixelsPerUnitMultiplier=2.8f;
                face.rectTransform.pivot=Vector2.one*.5f;
                var art=SpiderImage(face.transform,52+freeSkin);
                art.rectTransform.pivot=new Vector2(.5f,1);
                spiderViews[id]=new FreeCardView { face=face, symbol=art };
            }
            for (int i=0;i<spiderSparks.Length;i++)
            {
                var spark=BeatBox(cardTable,"Spark",0,0,9,9,SpiderColors[i%4]);
                spark.enabled=false;
                spiderSparks[i]=spark;
            }
            BindPlayInput(cardTable,PressSpider,DragSpider,ReleaseSpider);
        }

        private Vector2 SpiderPosition(int col,int row) => new(36+72*col,-SpiderTop-48-spiderOffsets[col,row]);

        private int LayoutSpiderColumn(int col)
        {
            var cards=cardColumns[col];
            spiderOffsets[col,0]=0;
            if (cards.Count<2) return 0;
            float available=cardTable.rect.height-SpiderTop-SpiderHeight-4;
            // Hide the backs first, then compress blocked faces. The visible
            // same-suit run keeps its corner indices and matching touch targets.
            int first=cards.Count-1;
            while (first>0 && IsCardRun(cards,first-1)) first--;
            int hidden=0;
            while(hidden<first && !cards[hidden].Up) hidden++;
            int blocked=first-hidden, playable=cards.Count-1-first;
            float open=Mathf.Clamp((available-4*first)/Mathf.Max(1,playable),18,24);
            float rest=available-open*playable;
            float back=hidden==0 ? 0 : Mathf.Clamp((rest-24*blocked)/hidden,4,24);
            float face=blocked==0 ? 0 : Mathf.Min(24,(rest-back*hidden)/blocked);
            for (int i=1;i<cards.Count;i++)
                spiderOffsets[col,i]=spiderOffsets[col,i-1]+(i<=hidden ? back : i<=first ? face : open);
            return first;
        }

        private Vector2 SpiderStock => new(36,-148);
        private static Vector2 SpiderHome(int run) => new(36+72*run,-253);

        private void RenderSpider(SpiderMotion motion)
        {
            spiderHover=-1;
            spiderMotion=motion;
            freeDuration=motion switch {
                SpiderMotion.Still=>0, SpiderMotion.Move=>.19f, SpiderMotion.Collect=>.3f, _=>.24f
            };
            freeTween=freeDuration;
            spiderAnimation=0;
            freeHintUntil=0;
            freeScore.text=score.ToString();
            UpdateFreeClock();
            undoButton.interactable=undoHistory.Count>0;
            foreach (var spark in spiderSparks) spark.enabled=false;
            void Place(int id,Vector2 point,bool up,float delay=0,bool visible=true,float blockedGap=0)
            {
                var view=spiderViews[id];
                var rect=view.face.rectTransform;
                view.target=point;
                view.origin=motion==SpiderMotion.Open ? SpiderStock : rect.anchoredPosition;
                view.scale=rect.localScale.y;
                view.faceUp=up;
                view.flip=visible && freeDuration>0 && view.showingFace!=up;
                view.face.gameObject.SetActive(visible);
                view.face.color=FreeGrey;
                view.symbol.color=blockedGap>0 ? new Color32(174,174,174,255) : Color.white;
                // Fit a full rank in the exposed strip instead of cropping its lower half.
                float indexScale=blockedGap>0 ? Mathf.Min(1,blockedGap/23) : 1;
                view.symbol.rectTransform.localScale=new Vector3(1,indexScale,1);
                if (!visible || freeDuration==0)
                {
                    view.origin=rect.anchoredPosition=point;
                    view.scale=1;
                    rect.localScale=Vector3.one;
                }
                if (!visible) { view.showingFace=up; return; }
                rect.SetAsLastSibling();
                ShowSpiderSide(id,view.flip ? view.showingFace : up);
                spiderDelay[id]=delay;
                freeTween=Mathf.Max(freeTween,delay+freeDuration);
            }
            for (int i=0;i<cardStock.Count;i++)
            {
                int row=(cardStock.Count-1-i)/10;
                Place(cardStock[i],SpiderStock+Vector2.up*(row*12),false,0,i%10==9);
            }
            for (int col=0;col<10;col++)
            {
                var cards=cardColumns[col];
                spiderSlots[col].gameObject.SetActive(cards.Count==0);
                spiderSlots[col].color=FreeGrey;
                int first=LayoutSpiderColumn(col);
                for (int i=0;i<cards.Count;i++)
                {
                    float delay=motion==SpiderMotion.Open ? (i*10+col)*.008f :
                        motion==SpiderMotion.Deal && i==cards.Count-1 ? col*.061f : 0;
                    float gap=cards[i].Up && i<first ? spiderOffsets[col,i+1]-spiderOffsets[col,i] : 0;
                    Place(cards[i].Value,SpiderPosition(col,i),cards[i].Up,delay,blockedGap:gap);
                }
            }
            for (int i=0;i<spiderCleared.Count;i++)
            {
                bool flying=motion==SpiderMotion.Collect && i>=(SpiderRuns-spiderPending)*13;
                int id=spiderCleared[i];
                Place(id,SpiderHome(i/13),true,flying ? (12-i%13)*.034f : 0,flying || i%13==0);
                if (flying && i%13==6) spiderBurst=spiderViews[id].origin;
            }
            if (motion==SpiderMotion.Collect)
            {
                foreach (var spark in spiderSparks) spark.transform.SetAsLastSibling();
                PlayGameSound("won",.48f);
            }
            if (freeTween>0) AnimateSpider(0);
        }

        private void AnimateSpider(float dt)
        {
            spiderAnimation+=dt;
            freeTween=Mathf.Max(0,freeTween-dt);
            for (int id=0;id<104;id++)
            {
                var v=spiderViews[id];
                if (!v.face.gameObject.activeSelf) continue;
                var rect=v.face.rectTransform;
                float t=freeTween==0 ? 1 : Mathf.Clamp01((spiderAnimation-spiderDelay[id])/freeDuration);
                float ease=1-Mathf.Pow(1-t,3);
                rect.anchoredPosition=Vector2.Lerp(v.origin,v.target,ease);
                float scale=Mathf.Lerp(v.scale,1,ease);
                if (v.flip && t>=.5f && v.showingFace!=v.faceUp) ShowSpiderSide(id,v.faceUp);
                float width=v.flip ? 1-Mathf.Pow(1-Mathf.Abs(2*t-1),3) : 1;
                rect.localScale=new Vector3(scale*width,scale,1);
            }
            if (spiderMotion==SpiderMotion.Collect)
            {
                float t=Mathf.Clamp01(spiderAnimation/.63f);
                for (int i=0;i<spiderSparks.Length;i++)
                {
                    var spark=spiderSparks[i];
                    spark.enabled=t<1;
                    float a=i*2.4f;
                    var speed=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(100+30*(i%5));
                    spark.rectTransform.anchoredPosition=spiderBurst+speed*t+Vector2.down*(125*t*t);
                    spark.rectTransform.localScale=Vector3.one*(1-t);
                    spark.rectTransform.localEulerAngles=Vector3.forward*(a*30+270*t);
                }
            }
            if (freeTween>0) return;
            if (spiderPending>0)
            {
                RenderSpider(SpiderMotion.Collect);
                spiderPending=0;
            }
            else if (spiderMotion==SpiderMotion.Collect)
            {
                PlayGameSound("card", .45f);
                RenderSpider(SpiderMotion.Still);
            }
        }

        private void UndoSpider()
        {
            if (ended || GameplayPaused || freeHolding || spiderStockPressed || SpiderBusy ||
                undoHistory.Count==0 || !SpendSupportTicket(false)) return;
            var restore=undoHistory[^1];
            undoHistory.RemoveAt(undoHistory.Count-1);
            restore();
        }

        private void HintSpider()
        {
            if (ended || GameplayPaused || freeHolding || spiderStockPressed || SpiderBusy) return;
            int target=FindSpiderHint();
            if (target<0 && !CanSpiderDeal) { FreeMessage("No available move"); return; }
            if (SpendSupportTicket(false))
            {
                RenderSpider(SpiderMotion.Still);
                if (target<0)
                {
                    spiderViews[cardStock[^1]].face.color=DotYellow;
                    FreeMessage("Deal a row");
                }
                else
                {
                    for (int i=cardAt;i<cardColumns[cardPile].Count;i++)
                        spiderViews[cardColumns[cardPile][i].Value].face.color=BeatBlue;
                    var dest=cardColumns[target];
                    if (dest.Count==0) spiderSlots[target].color=DotYellow;
                    else spiderViews[dest[^1].Value].face.color=BeatCyan;
                }
                freeHintUntil=gameplayTime+2;
            }
            cardSource=Pile.None;
        }

        private bool OnSpiderStock(Vector2 p) => cardStock.Count>0 && p.x>=0 && p.x<=72 &&
            p.y>=SpiderStock.y-48 && p.y<=SpiderStock.y+48+(cardStock.Count/10-1)*12;

        private void PressSpider(Vector2 screen)
        {
            if (ended || GameplayPaused || freeHolding || spiderStockPressed || SpiderBusy) return;
            if (freeTween>0) AnimateSpider(freeTween);
            if (spiderCheckEnd) { CheckSpiderEnd(); if (ended) return; }
            if (freeHintUntil>0) RenderSpider(SpiderMotion.Still);
            Vector2 p=TablePoint(screen);
            spiderFinger=playInput.PointerId;
            if (OnSpiderStock(p)) { spiderStockPressed=true; return; }
            int col=Mathf.FloorToInt(p.x/72);
            if (col<0 || col>=10 || p.y> -SpiderTop) return;
            var cards=cardColumns[col];
            if (cards.Count==0 || p.y<SpiderPosition(col,cards.Count-1).y-48) return;
            int row=cards.Count-1;
            while (row>0 && -p.y<SpiderTop+spiderOffsets[col,row]) row--;
            if (!IsCardRun(cards,row)) return;
            (cardSource,cardPile,cardAt)=(Pile.Column,col,row);
            freeDown=p;
            freeHolding=true;
            for (int i=row;i<cards.Count;i++) spiderViews[cards[i].Value].face.transform.SetAsLastSibling();
            PlayGameSound("click",.4f);
        }

        private void DragSpider(Vector2 screen)
        {
            if (!freeHolding || playInput.PointerId!=spiderFinger) return;
            Vector2 delta=TablePoint(screen)-freeDown;
            var cards=cardColumns[cardPile];
            for (int i=cardAt;i<cards.Count;i++)
            {
                var v=spiderViews[cards[i].Value];
                v.face.rectTransform.anchoredPosition=v.target+delta;
            }
            int target=delta.sqrMagnitude>100 ? SpiderDrop(spiderViews[FirstSelectedCard()].target+delta) : -1;
            if(target==spiderHover) return;
            if(spiderHover>=0) SpiderDestination(spiderHover).color=FreeGrey;
            spiderHover=target;
            if(target>=0) SpiderDestination(target).color=SpiderBlue;
        }

        private Image SpiderDestination(int col)
        {
            var dest=cardColumns[col];
            return dest.Count==0 ? spiderSlots[col] : spiderViews[dest[^1].Value].face;
        }

        private int SpiderDrop(Vector2 center)
        {
            float best=0;
            int target=-1;
            for (int i=0;i<10;i++)
            {
                if (!CanSpiderMove(i)) continue;
                Vector2 d=center-SpiderPosition(i,Mathf.Max(0,cardColumns[i].Count-1));
                float area=Mathf.Max(0,SpiderWidth-Mathf.Abs(d.x))*Mathf.Max(0,SpiderHeight-Mathf.Abs(d.y));
                if (area>best) { best=area; target=i; }
            }
            return target;
        }

        private void ReleaseSpider(Vector2 screen)
        {
            if (playInput.PointerId!=spiderFinger) return;
            if (spiderStockPressed)
            {
                spiderStockPressed=false;
                if (OnSpiderStock(TablePoint(screen))) DrawStock();
                return;
            }
            if (!freeHolding) return;
            DragSpider(screen);
            freeHolding=false;
            var delta=TablePoint(screen)-freeDown;
            int target=delta.sqrMagnitude<=100 ? BestSpiderTarget(out _) : spiderHover;
            if (!MoveSpider(target)) CancelSpiderDrag();
        }

        private void CancelSpiderDrag()
        {
            freeHolding=spiderStockPressed=false;
            cardSource=Pile.None;
            RenderSpider(SpiderMotion.Move);
        }

        private void AdvanceSpider(float dt)
        {
            if (ended || GameplayPaused) return;
            int before=(int)freeTime;
            freeTime+=dt;
            if (before!=(int)freeTime)
            {
                UpdateFreeClock();
                if (before/5!=(int)freeTime/5) SaveSpiderRound();
            }
            if (freeNoticeUntil>0 && gameplayTime>=freeNoticeUntil) { freeNotice.text=""; freeNoticeUntil=0; }
            if (freeHintUntil>0 && gameplayTime>=freeHintUntil && !freeHolding) RenderSpider(SpiderMotion.Still);
            if ((freeHolding || spiderStockPressed) && !playInput.IsHeld(spiderFinger)) CancelSpiderDrag();
            if (freeHolding)
            {
                var pile=cardColumns[cardPile];
                for (int i=cardAt;i<pile.Count;i++)
                {
                    var r=spiderViews[pile[i].Value].face.rectTransform;
                    r.localScale=Vector3.one*Mathf.MoveTowards(r.localScale.y,1.25f,dt*1.5f);
                }
            }
            if (freeTween>0) AnimateSpider(dt);
            if (spiderCheckEnd && freeTween<=0 && !freeHolding) CheckSpiderEnd();
        }
    }
}
