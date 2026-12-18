using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static readonly Vector2 KlStock = new(4,-138);
        private static readonly Vector2 KlWaste = new(106,-138);
        private const float KlTop = 454;
        private bool klStockPressed;
        private Vector2 klPointer;
        private Image klRecycle;

        private static Vector2 KlHome(int suit) => new(4+102*FreeSlot(suit),-296);
        private Vector2 KlColumn(int col, int row) => new(4+102*col,-KlTop-row*freeSteps[col]);
        private Vector2 KlWasteTop => KlWaste + Vector2.right*(48*Mathf.Clamp(cardWaste.Count-1,0,2));

        private void KlondikeSlots(RectTransform parent)
        {
            Image Slot(string name,Vector2 at)
            {
                var frame=BeatBox(parent,name,at.x,-at.y,100,150,new Color32(133,133,133,255));
                BeatBox(frame.transform,"Empty",1.5f,1.5f,97,147,DotBackground);
                return frame;
            }
            var stock=Slot("Stock",KlStock);
            klRecycle=Art(stock.transform,"UI/redo_48");
            klRecycle.rectTransform.sizeDelta=Vector2.one*46;
            Slot("Waste",KlWaste);
            for(int i=0;i<4;i++)
            {
                var home=Slot("Foundation",KlHome(i));
                var icon=Art(home.transform,FreeArt+"Suit0_"+i);
                icon.preserveAspect=false;
                Stretch(icon.rectTransform);
                icon.color=DinoInk;
            }
        }

        private void FitKlondike()
        {
            if (level==null) { FitFreeTable(); return; }
            if (cardTable==null || cardTable.parent!=page) return;
            float space=page.rect.height-page.GetComponent<VerticalLayoutGroup>().padding.bottom-115;
            float scale=Mathf.Max(.1f,Mathf.Min(page.rect.width/720,space/920));
            cardTable.localScale=Vector3.one*scale;
            float h=space/scale;
            if (Mathf.Approximately(cardTable.sizeDelta.y,h)) return;
            cardTable.sizeDelta=new Vector2(720,h);
            if (freeViews[0]?.face!=null && freeViews[0].face.transform.parent==cardTable)
            {
                klStockPressed=freeHolding=false;
                cardSource=Pile.None;
                RenderKlondike(0);
            }
        }

        private void BuildKlondikeTable()
        {
            BuildSolitaireTable(UndoKlondike,HintKlondike);
            FitKlondike();
            KlondikeSlots(cardTable);
            BuildSolitaireFaces(100,150);
            klStockPressed=false;
            // A centered pivot keeps the card in place as it turns edge-on or grows under the finger.
            foreach (var view in freeViews) view.face.rectTransform.pivot=Vector2.one*.5f;
            BindPlayInput(cardTable,PressKlondike,DragKlondike,ReleaseKlondike);
        }

        private void ShowKlondikeSide(FreeCardView view,bool front)
        {
            if (!front && view.back==null)
            {
                view.back=Art(view.face.transform,FreeArt+"Back"+freeSkin);
                view.back.preserveAspect=false;
                Stretch(view.back.rectTransform);
            }
            if (view.back!=null) view.back.enabled=!front;
            view.number.enabled=view.symbol.enabled=front;
            view.showingFace=front;
        }

        private void RenderKlondike(float duration)
        {
            freeScore.text=score.ToString();
            UpdateFreeClock();
            freeHintUntil=0;
            undoButton.interactable=undoHistory.Count!=0;
            klRecycle.color=Color.white;
            void Place(int value,Vector2 top,bool up,bool visible=true,bool dim=false)
            {
                var v=freeViews[value];
                var r=v.face.rectTransform;
                bool wasVisible=v.face.gameObject.activeSelf;
                v.origin=r.anchoredPosition;
                v.target=top+new Vector2(50,-75);
                v.scale=r.localScale.y;
                v.faceUp=up;
                v.flip=duration>0 && visible && v.showingFace!=up;
                v.face.gameObject.SetActive(visible);
                if (!visible || duration<=0 || (!wasVisible && !v.flip))
                {
                    v.origin=r.anchoredPosition=v.target;
                    v.scale=1;
                    r.localScale=Vector3.one;
                }
                if (!visible) { v.showingFace=up; return; }
                r.SetAsLastSibling();
                v.face.color=dim ? new Color32(37,37,37,255) : FreeGrey;
                v.number.color=DinoInk;
                v.symbol.color=RedSuit(value) ? new Color32(255,64,52,255) : PocketColors[0];
                ShowKlondikeSide(v,v.flip ? v.showingFace : up);
                if (v.back!=null) v.back.color=dim ? new Color32(180,180,200,255) : Color.white;
            }
            for(int i=0;i<cardStock.Count;i++)
                Place(cardStock[i],KlStock,false,i==cardStock.Count-1);
            for(int i=0;i<cardWaste.Count;i++)
                Place(cardWaste[i],KlWaste+Vector2.right*(48*Mathf.Max(0,i-Mathf.Max(0,cardWaste.Count-3))),true,i>=cardWaste.Count-3);
            for(int s=0;s<4;s++)
                for(int i=0;i<cardFoundations[s];i++)
                    Place(s*13+i,KlHome(s),true,i==cardFoundations[s]-1);
            for(int col=0;col<7;col++)
            {
                var cards=cardColumns[col];
                freeSteps[col]=Mathf.Min(48,(cardTable.rect.height-KlTop-151)/Mathf.Max(1,cards.Count-1));
                for(int i=0;i<cards.Count;i++)
                    Place(cards[i].Value,KlColumn(col,i),cards[i].Up,true,!cards[i].Up);
            }
            freeTween=freeDuration=duration;
        }

        private void AnimateKlondike(float dt)
        {
            freeTween=Mathf.Max(0,freeTween-dt);
            float t=1-freeTween/freeDuration;
            float ease=1-Mathf.Pow(1-t,3);
            for(int value=0;value<52;value++)
            {
                var v=freeViews[value];
                if (!v.face.gameObject.activeSelf) continue;
                var r=v.face.rectTransform;
                r.anchoredPosition=Vector2.Lerp(v.origin,v.target,ease);
                float size=Mathf.Lerp(v.scale,1,ease);
                float w=1;
                if (v.flip)
                {
                    if (t>=.5f && v.showingFace!=v.faceUp) ShowKlondikeSide(v,v.faceUp);
                    w=1-Mathf.Pow(1-Mathf.Abs(2*t-1),3);
                }
                r.localScale=new Vector3(size*w,size,1);
            }
        }

        private void UndoKlondike()
        {
            if (ended || GameplayPaused || freeHolding || undoHistory.Count==0 || !SpendSupportTicket(false)) return;
            var undo=undoHistory[^1];
            undoHistory.RemoveAt(undoHistory.Count-1);
            undo();
        }

        private void HintKlondike()
        {
            if (ended || GameplayPaused || freeHolding) return;
            if (!FindKlondikeHint()) { FreeMessage("No available move"); return; }
            if (SpendSupportTicket(false))
            {
                RenderKlondike(0);
                if (cardSource!=Pile.None) ForFreeSelection(v=>v.face.color=BeatBlue);
                else if (cardStock.Count>0) freeViews[cardStock[^1]].face.color=DotYellow;
                else klRecycle.color=DotYellow;
                freeHintUntil=gameplayTime+2;
            }
            cardSource=Pile.None;
        }

        private Vector2 KlLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(cardTable,screen,canvas.worldCamera,out var p);
            return p+Vector2.right*360;
        }

        private static bool OnKlCard(Vector2 p,Vector2 top) =>
            p.x>=top.x && p.x<=top.x+100 && p.y<=top.y && p.y>=top.y-150;

        private void PressKlondike(Vector2 screen)
        {
            if (freeHolding || klStockPressed || ended || GameplayPaused) return;
            if (klCheckEnd) { CheckKlondikeEnd(); if (ended) return; }
            var p=KlLocal(screen);
            if (freeHintUntil>0) RenderKlondike(0);
            if (OnKlCard(p,KlStock)) { klStockPressed=true; return; }
            if (cardWaste.Count>0 && OnKlCard(p,KlWasteTop)) cardSource=Pile.Waste;
            else
            {
                int col=Mathf.FloorToInt((p.x-4)/102);
                if (col<0 || col>=7) return;
                var column=cardColumns[col];
                int i=column.Count-1;
                while (i>=0 && !OnKlCard(p,KlColumn(col,i))) i--;
                if (i<0 || !IsCardRun(column,i)) return;
                (cardSource,cardPile,cardAt)=(Pile.Column,col,i);
            }
            if (freeTween>0) AnimateKlondike(freeTween);
            freeHolding=true;
            freeDown=klPointer=p;
            ForFreeSelection(v=>v.face.transform.SetAsLastSibling());
            PlayGameSound("click",.4f);
        }

        private void DragKlondike(Vector2 screen)
        {
            if (!freeHolding) return;
            klPointer=KlLocal(screen);
            ForFreeSelection(v=>v.face.rectTransform.anchoredPosition=v.target+klPointer-freeDown);
        }

        private int KlondikeDrop(Vector2 center)
        {
            float best=0;
            int target=-1;
            for (int i=0;i<11;i++)
            {
                int row=i<7 ? cardColumns[i].Count-1 : 0;
                if (cardSource==Pile.Column && i==cardPile) row=cardAt-1;
                var top=i<7 ? KlColumn(i,Mathf.Max(0,row)) : KlHome(i-7);
                Vector2 d=center-top-new Vector2(50,-75);
                float area=Mathf.Max(0,100-Mathf.Abs(d.x))*Mathf.Max(0,150-Mathf.Abs(d.y));
                if (area<=best) continue;
                best=area;
                target=i;
            }
            return target;
        }

        private void ReleaseKlondike(Vector2 screen)
        {
            if (klStockPressed)
            {
                klStockPressed=false;
                if (OnKlCard(KlLocal(screen),KlStock)) DrawStock();
                return;
            }
            if (!freeHolding) return;
            DragKlondike(screen);
            freeHolding=false;
            var delta=klPointer-freeDown;
            int target=delta.sqrMagnitude<=64 ? BestKlondikeTarget(out _) :
                KlondikeDrop(freeViews[FirstSelectedCard()].target+delta);
            if (!MoveKlondike(target)) CancelKlondikeDrag();
        }

        private void CancelKlondikeDrag()
        {
            klStockPressed=freeHolding=false;
            cardSource=Pile.None;
            RenderKlondike(.16f);
        }

        private void TickKlondike() => AdvanceKlondike(Time.unscaledDeltaTime);

        private void AdvanceKlondike(float dt)
        {
            if (ended || GameplayPaused) return;
            int before=(int)freeTime;
            freeTime+=dt;
            if (before!=(int)freeTime)
            {
                UpdateFreeClock();
                if (before/5!=(int)freeTime/5) SaveKlondikeRound();
            }
            if (freeNoticeUntil>0 && gameplayTime>=freeNoticeUntil) { freeNotice.text=""; freeNoticeUntil=0; }
            if (freeHintUntil>0 && gameplayTime>=freeHintUntil) RenderKlondike(0);
            if ((freeHolding || klStockPressed) && !playInput.Holding) CancelKlondikeDrag();
            if (freeHolding)
                ForFreeSelection(v=>{
                    var r=v.face.rectTransform;
                    r.localScale=Vector3.one*Mathf.MoveTowards(r.localScale.y,1.25f,dt*1.25f);
                });
            if (freeTween>0) AnimateKlondike(dt);
            if (klCheckEnd && freeTween<=0 && !freeHolding) CheckKlondikeEnd();
        }
    }
}
