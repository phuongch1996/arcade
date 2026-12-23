using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const string FreeArt="Pocket/Cards/";
        private static readonly string[] FreeRanks={"A","2","3","4","5","6","7","8","9","10","J","Q","K"};
        private static readonly Color FreeGrey=new Color32(51,51,51,255);
        private int freeSkin;
        private Button freeHint;
        private Text freeClock,freeScore,freeNotice;
        private float freeNoticeUntil,freeTween,freeDuration,freeHintUntil;
        private bool freeHolding;
        private Vector2 freeDown;
        private readonly FreeCardView[] freeViews=new FreeCardView[52];
        private readonly float[] freeSteps=new float[8];

        private sealed class FreeCardView
        {
            public Image face,number,symbol,back;
            public bool faceUp,showingFace,flip;
            public Vector2 origin,target;
            public float scale;
        }

        private void ShowSolitaireOptions()
        {
            bool klondike=PlayingKlondike, spider=PlayingSpider;
            string title=spider ? "Spider Solitaire" : klondike ? "Klondike Solitaire" : "FreeCell";
            string pref=spider ? "spider" : klondike ? "klondike" : "freecell";
            body.gameObject.SetActive(false);
            screenBackdrop.color=spider ? Color.black : new Color32(14,14,14,255);
            StyleSolitaireToolbar();
            bool wide=PlayingFreeCell || spider;
            if (!wide)
            {
                var preview=Element(title+" preview",page);
                preview.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
                preview.anchorMin=preview.anchorMax=preview.pivot=new Vector2(.5f,1);
                preview.anchoredPosition=Vector2.down*115;
                preview.sizeDelta=new Vector2(720,437);
                preview.gameObject.AddComponent<CanvasGroup>().alpha=.25f;
                KlondikeSlots(preview);
                var hud=Element("Score preview",toolbarCenter);
                Stretch(hud);
                hud.gameObject.AddComponent<CanvasGroup>().alpha=.4f;
                BeatText(hud,"0",6,0,106,72,55,TextAnchor.MiddleLeft);
                BeatText(hud,"00:00",123,0,160,39,33,TextAnchor.MiddleLeft);
                BeatText(hud,"Best 0",123,39,200,33,24,TextAnchor.MiddleLeft);
                for (int i=0;i<2;i++)
                {
                    var sample=BeatBox(preview,"Support",552,5+i*88,136,66,BeatCyan);
                    BeatPlace(Art(sample.transform,"UI/ticket_48").rectTransform,8,16,34,34);
                    BeatText(sample.transform,i==0?"Undo":HintLabel,48,0,84,66,i==0?30:24);
                }
            }
            var panel=BeatBox(page,title+" options",0,0,wide?944:480,wide?428:768,DotBackground).rectTransform;
            panel.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
            panel.anchoredPosition=Vector2.zero;
            cardTable=panel;
            BeatText(panel,title,12,wide?16:4,456,64,38);
            var saved=PlayingFreeCell ? ReadFreeRound() : null;
            var spSaved=spider ? ReadSpiderRound() : null;
            var klSaved=klondike ? ReadKlondikeRound() : null;
            int choice=spSaved?.difficulty ?? saved?.difficulty ?? klSaved?.difficulty ?? Mathf.Clamp(PlayerPrefs.GetInt(pref+".mode"),0,2);
            var rangeParent=panel;
            if(wide)
            {
                rangeParent=Element("Mode",panel);
                BeatPlace(rangeParent,458,14,480,70);
            }
            var difficulty=BeatRange(rangeParent,"Difficulty",wide?0:88,340,0,2,choice,n=>choice=n);
            if (spider)
            {
                difficulty.GetComponent<Image>().color=SpiderBlue;
                var fill=BeatBox(difficulty.transform,"Difficulty fill",0,0,0,0,SpiderTeal).rectTransform;
                Stretch(fill);
                fill.SetAsFirstSibling();
                difficulty.fillRect=fill;
            }
            freeSkin=SelectedSkin(pref+".style",4);
            var names=new[]{"Fox","Bloom","Kitten","Crystal"};
            var checks=new Image[4];
            void SelectStyle(int selected)
            {
                freeSkin=selected;
                for(int i=0;i<4;i++)
                {
                    bool active=i==selected;
                    SetArt(checks[i],active ? "UI/checkbox_on_48" : "UI/checkbox_off_l_48",Color.white);
                    if(spider) checks[i].transform.parent.GetComponent<Image>().color=active ? new Color32(20,84,103,255) : FreeGrey;
                }
            }
            for (int i=0;i<4;i++)
            {
                int index=i;
                var tile=BeatBox(panel,names[i],16+(wide?i:i%2)*228,wide?100:170+i/2*228,220,220,FreeGrey);
                Image previewCard;
                if(spider)
                {
                    previewCard=SpiderImage(tile.transform,52+i);
                    BeatPlace(previewCard.rectTransform,56,6,108,162);
                }
                else
                {
                    previewCard=Art(tile.transform,FreeArt+"Back"+i);
                    BeatPlace(previewCard.rectTransform,20,7,180,160);
                }
                var strip=BeatBox(tile.transform,"Name",4,174,212,42,new Color(0,0,0,.38f));
                BeatText(strip.transform,names[i],5,0,196,42,25,TextAnchor.MiddleRight);
                checks[i]=Art(tile.transform,"UI/checkbox_off_l_48");
                BeatPlace(checks[i].rectTransform,164,10,46,46);
                SkinChoice(tile,previewCard,index,names[i],pref+".style",()=>SelectStyle(index));
            }
            SelectStyle(freeSkin);
            void StartRound(bool resume)
            {
                freeResume=resume ? saved : null;
                klResume=resume ? klSaved : null;
                spiderResume=resume ? spSaved : null;
                int mode=spiderResume?.difficulty ?? freeResume?.difficulty ?? klResume?.difficulty ?? choice;
                PlayerPrefs.SetInt(pref+".mode",mode);
                PlayerPrefs.SetInt(pref+".style",freeSkin);
                BeginLevel(current,mode,seedSource.Next());
            }
            Button ActionAt(string caption,Action action)
            {
                var face=SetupAction(panel,wide?340:680,68,32,caption,paired:true);
                if(spider) face.color=SpiderTeal;
                var shadow=face.gameObject.AddComponent<Shadow>();
                shadow.effectColor=new Color32(10,98,148,255);
                shadow.effectDistance=Vector2.down*5;
                return BeatClick(face,action);
            }
            var resumeButton=ActionAt("Continue",()=>StartRound(true));
            resumeButton.interactable=saved!=null || klSaved!=null || spSaved!=null;
            if(spider && !resumeButton.interactable)
                resumeButton.gameObject.AddComponent<CanvasGroup>().alpha=.54f;
            ActionAt("Start",()=>StartRound(false));
            FitFreeTable();
            FadeIn(panel);
        }

        private const float FreeTableWidth = 1120;
        private const float FreeTableTop = 108;
        private const float FreeColumnTop = 8;

        private void FitFreeTable()
        {
            if (cardTable==null || cardTable.parent!=page) return;
            float available=page.rect.height-page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            if (level==null)
            {
                if (PlayingFreeCell || PlayingSpider)
                {
                    float space=available-FreeTableTop;
                    float fit=Mathf.Min((page.rect.width-40)/cardTable.sizeDelta.x,(space-12)/cardTable.sizeDelta.y);
                    cardTable.localScale=Vector3.one*Mathf.Clamp(fit,.1f,1.25f);
                    cardTable.anchoredPosition=Vector2.up*((page.rect.height-available-FreeTableTop)*.5f);
                    return;
                }
                float factor=Mathf.Min(1,Mathf.Min(page.rect.width/500,(available-138)/768));
                cardTable.localScale=Vector3.one*Mathf.Max(.1f,factor);
                cardTable.anchoredPosition=Vector2.down*Mathf.Min(0,available-page.rect.height*.5f-394*factor);
                return;
            }
            float room=Mathf.Max(1,available-FreeTableTop);
            float scale=Mathf.Max(.1f,Mathf.Min((page.rect.width-32)/FreeTableWidth,room/390));
            cardTable.localScale=Vector3.one*scale;
            cardTable.anchoredPosition=Vector2.down*FreeTableTop;
            float height=room/scale;
            if (!Mathf.Approximately(cardTable.sizeDelta.y,height))
            {
                cardTable.sizeDelta=new Vector2(FreeTableWidth,height);
                if (!freeHolding && freeViews[0]?.face!=null && freeViews[0].face.transform.parent==cardTable)
                    RenderFreeCards(false);
            }
        }

        private static int FreeSlot(int suit) => suit switch { 3=>0, 2=>1, 0=>2, _=>3 };
        private static Vector2 FreePosition(int pile,int row=0,float step=36)
        {
            // The same coordinates drive drawing, selection and drop detection.
            if (pile<8) return new Vector2(205+90*pile,-FreeColumnTop-step*row);
            int slot=pile>=12 ? FreeSlot(pile-12) : pile-8;
            return new Vector2((pile>=12 ? 940 : 10)+90*(slot%2),-44-130*(slot/2));
        }

        private void FreePlaceholder(RectTransform parent,int slot)
        {
            var pos=FreePosition(slot);
            var frame=BeatBox(parent,"Slot "+slot,pos.x,-pos.y,80,120,new Color32(133,133,133,255));
            BeatBox(frame.transform,"Empty",1.4f,1.4f,77.2f,117.2f,DotBackground);
            if(slot>=12)
            {
                var ace=Art(frame.transform,FreeArt+"Suit0_"+(slot-12));
                ace.preserveAspect=false;
                Stretch(ace.rectTransform);
                ace.color=DinoInk;
            }
        }

        private void BuildFreeTable()
        {
            BuildSolitaireTable(UndoFreeMove,HintFreeMove);
            FitFreeTable();
            BeatText(cardTable,"Free cells",10,0,170,40,25);
            BeatText(cardTable,"Foundations",940,0,170,40,25);
            for(int slot=0;slot<16;slot++) FreePlaceholder(cardTable,slot);
            BuildSolitaireFaces(80,120);
        }

        private void BuildSolitaireTable(Action undo,Action hint)
        {
            gameStatusPanel.gameObject.SetActive(false);
            gameViewport.gameObject.SetActive(false);
            screenBackdrop.color=PlayingSpider ? Color.black : DotBackground;
            StyleSolitaireToolbar();
            cardTable=Element(PlayingSpider ? "Spider table" : PlayingKlondike ? "Klondike table" : "FreeCell table",page);
            cardTable.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            cardTable.anchorMin=cardTable.anchorMax=cardTable.pivot=new Vector2(.5f,1);
            cardTable.anchoredPosition=Vector2.down*115;
            freeScore=BeatText(toolbarCenter,"",6,0,106,72,55,TextAnchor.MiddleLeft);
            freeClock=BeatText(toolbarCenter,"",123,0,160,39,33,TextAnchor.MiddleLeft);
            BeatText(toolbarCenter,"Best "+PlayerPrefs.GetInt(LevelScoreKey()),123,39,200,33,24,TextAnchor.MiddleLeft);
            freeHolding=false;
            freeTween=freeNoticeUntil=freeHintUntil=0;
            Button Support(string caption,int top,Action action)
            {
                var btn=Button(cardTable,caption,action,SkyTheme,30,icon:"UI/ticket_48");
                if (PlayingFreeCell) BeatPlace((RectTransform)btn.transform,caption=="Undo" ? 10 : 940,312,170,66);
                else if (PlayingSpider) BeatPlace((RectTransform)btn.transform,5,caption=="Undo" ? 190 : 268,130,62);
                else BeatPlace((RectTransform)btn.transform,552,top,136,66);
                DotActionStyle(btn);
                var icon=(RectTransform)btn.transform.Find("Button icon");
                icon.sizeDelta=Vector2.one*34;
                icon.anchoredPosition=new Vector2(7,0);
                return btn;
            }
            undoButton=Support("Undo",5,undo);
            freeHint=Support(HintLabel,93,hint);
            freeNotice=PlayingFreeCell || PlayingSpider ? BeatText(toolbarCenter,"",335,0,430,72,25) :
                BeatText(cardTable,"",12,36,515,90,26,TextAnchor.MiddleLeft);
            freeNotice.raycastTarget=false;
        }

        private void BuildSolitaireFaces(float width,float height)
        {
            for(int value=0;value<52;value++) freeViews[value]=MakeCardFace(value,width,height);
        }

        private FreeCardView MakeCardFace(int value,float width,float height)
        {
            int rank=Rank(value), suit=Suit(value);
            var face=BeatBox(cardTable,CardName(value),0,0,width,height,FreeGrey);
            face.pixelsPerUnitMultiplier=2.8f;
            var symbol=Art(face.transform,FreeArt+"Suit"+freeSkin+"_"+suit);
            var label=Art(face.transform,FreeArt+"Rank"+rank);
            symbol.preserveAspect=label.preserveAspect=false;
            Stretch(symbol.rectTransform);
            Stretch(label.rectTransform);
            return new FreeCardView{face=face,number=label,symbol=symbol};
        }

        private void ShowCardSide(FreeCardView view,bool front)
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

        private Vector2 TablePoint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(cardTable,screen,canvas.worldCamera,out var p);
            return p-Vector2.right*cardTable.rect.xMin;
        }

        private void RenderFreeCards(bool animate,float duration=.18f)
        {
            freeScore.text=score.ToString();
            UpdateFreeClock();
            freeHintUntil=0;
            undoButton.interactable=undoHistory.Count>0;
            foreach(var view in freeViews) view.face.gameObject.SetActive(false);
            void Place(int value,Vector2 pos,bool enabled)
            {
                var view=freeViews[value];
                var rect=view.face.rectTransform;
                view.face.gameObject.SetActive(true);
                rect.SetAsLastSibling();
                view.face.color=enabled ? FreeGrey : new Color32(37,37,37,255);
                view.number.color=enabled ? DinoInk : new Color32(168,168,168,255);
                Color tint=RedSuit(value) ? new Color32(255,64,52,255) : PocketColors[0];
                view.symbol.color=enabled ? tint : Color.Lerp(tint,DotBackground,.3f);
                view.origin=rect.anchoredPosition;
                view.scale=rect.localScale.x;
                view.target=pos;
                if (!animate) { rect.anchoredPosition=pos; rect.localScale=Vector3.one; }
            }
            for(int i=0;i<4;i++)
            {
                if (freeCells[i]>=0) Place(freeCells[i],FreePosition(i+8),true);
                if (cardFoundations[i]>0) Place(i*13+cardFoundations[i]-1,FreePosition(12+i),true);
            }
            for(int col=0;col<8;col++)
            {
                var cards=cardColumns[col];
                float step=Mathf.Min(44,(cardTable.rect.height-FreeColumnTop-126)/Mathf.Max(1,cards.Count-1));
                freeSteps[col]=step;
                for(int i=0;i<cards.Count;i++)
                    Place(cards[i].Value,FreePosition(col,i,step),IsCardRun(cards,i));
            }
            freeTween=animate ? duration : 0;
            freeDuration=duration;
        }

        private void UpdateFreeClock()
        {
            int t=(int)freeTime;
            freeClock.text=$"{t/60:00}:{t%60:00}";
        }

        private void UndoFreeMove()
        {
            if (ended || freeHolding || freeTween>0 || freeCollecting || freeCheckEnd || undoHistory.Count==0 ||
                !SpendSupportTicket(false)) return;
            var undo=undoHistory[^1];
            undoHistory.RemoveAt(undoHistory.Count-1);
            undo();
        }

        private void HintFreeMove()
        {
            if (ended || GameplayPaused || freeHolding || freeTween>0 || freeCollecting || freeCheckEnd || freeHintUntil>gameplayTime) return;
            if (!FindFreeHint()) { FreeMessage("No available move"); return; }
            if (SpendHintTicket())
            {
                RenderFreeCards(false);
                ForFreeSelection(view=>view.face.color=BeatBlue);
                freeHintUntil=gameplayTime+2;
            }
            cardSource=Pile.None;
        }

        private void FreeMessage(string message)
        {
            freeNotice.text=message;
            freeNoticeUntil=gameplayTime+1.6f;
        }

        private void ForFreeSelection(Action<FreeCardView> action)
        {
            if (cardSource==Pile.Waste) action(freeViews[cardWaste[^1]]);
            else if (cardSource==Pile.Cell) action(freeViews[freeCells[cardPile]]);
            else if (cardSource==Pile.Column)
                for (int i=cardAt;i<cardColumns[cardPile].Count;i++) action(freeViews[cardColumns[cardPile][i].Value]);
        }

        private void StartFreeDrag(Vector2 point)
        {
            for(int col=0;col<12;col++)
            {
                int n=col>=8 ? 1 : cardColumns[col].Count;
                for(int i=n-1;i>=0;i--)
                {
                    Vector2 d=point-FreePosition(col,i,col<8 ? freeSteps[col] : 0);
                    if (d.x<0 || d.x>80 || d.y>0 || d.y< -120) continue;
                    if (!SelectFreeCard(col,i)) return;
                    if (freeHintUntil>0) RenderFreeCards(false);
                    freeHolding=true;
                    freeDown=point;
                    ForFreeSelection(v=>
                    {
                        v.face.rectTransform.SetAsLastSibling();
                        v.face.color=FreeGrey;
                    });
                    PlayGameSound("click",.4f);
                    return;
                }
            }
        }

        private int FreeDropTarget(Vector2 pos)
        {
            float maxArea=0;
            int best=-1;
            for(int pile=0;pile<16;pile++)
            {
                if (pile<8 && cardSource==Pile.Column && cardPile==pile) continue;
                var at=FreePosition(pile);
                float length=pile<8 ? Mathf.Max(0,cardColumns[pile].Count-1)*freeSteps[pile] : 0;
                float width=80-Mathf.Abs(pos.x-at.x);
                float height=Mathf.Min(pos.y,at.y)-Mathf.Max(pos.y-120,at.y-length-120);
                if(width<=0 || height<=0 || width*height<=maxArea) continue;
                maxArea=width*height;
                best=pile;
            }
            return best;
        }

        private void ReleaseFreeDrag(Vector2 point)
        {
            freeHolding=false;
            Vector2 delta=point-freeDown;
            int target=delta.sqrMagnitude<=64 ? BestFreeTarget(out _) :
                FreeDropTarget(freeViews[FirstSelectedCard()].target+delta);
            if (MoveFreeCards(target)) return;
            if (target>=0 && target<8 && SelectionCount()>FreeCapacity(target))
                FreeMessage("Move up to "+FreeCapacity(target)+" cards");
            cardSource=Pile.None;
            RenderFreeCards(true,.14f);
        }

        private void TickFreeCell()
        {
            AdvanceFreeTime(Time.unscaledDeltaTime);
            if (ended || freeTween>0 || freeCollecting || freeCheckEnd) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(cardTable,Input.mousePosition,canvas.worldCamera,out var p)) return;
            p.x-=cardTable.rect.xMin;
            if (Input.GetMouseButtonDown(0)) StartFreeDrag(p);
            if (!freeHolding) return;
            if (Input.GetMouseButtonUp(0)) { ReleaseFreeDrag(p); return; }
            if (!Input.GetMouseButton(0)) { freeHolding=false; cardSource=Pile.None; RenderFreeCards(true); return; }
            DragFreeCards(p,Time.unscaledDeltaTime);
        }

        private void DragFreeCards(Vector2 p,float dt)
        {
            ForFreeSelection(view=>
            {
                var rect=view.face.rectTransform;
                rect.anchoredPosition=view.target+p-freeDown;
                rect.localScale=Vector3.one*Mathf.MoveTowards(rect.localScale.x,1.25f,dt*2.5f);
            });
        }

        private void AdvanceFreeTime(float dt)
        {
            int prev=(int)freeTime;
            freeTime+=dt;
            if ((int)freeTime!=prev)
            {
                UpdateFreeClock();
                if ((int)freeTime%15==0 && !freeCollecting && !freeCheckEnd) SaveFreeRound();
            }
            if (freeNoticeUntil>0 && gameplayTime>=freeNoticeUntil) { freeNotice.text=""; freeNoticeUntil=0; }
            if (freeHintUntil>0 && gameplayTime>=freeHintUntil && !freeHolding) RenderFreeCards(false);
            if (freeTween>0)
            {
                freeTween=Mathf.Max(0,freeTween-dt);
                float t=1-Mathf.Pow(freeTween/freeDuration,3);
                foreach(var view in freeViews)
                {
                    if (!view.face.gameObject.activeSelf) continue;
                    if (view.origin==view.target && view.scale==1) continue;
                    var rect=view.face.rectTransform;
                    rect.anchoredPosition=Vector2.Lerp(view.origin,view.target,t);
                    rect.localScale=Vector3.one*Mathf.Lerp(view.scale,1,t);
                }
            }
            if (freeTween<=0 && freeCollecting) AdvanceFreeCollection();
            else if (freeTween<=0 && freeCheckEnd) CheckFreeResult();
        }
    }
}

