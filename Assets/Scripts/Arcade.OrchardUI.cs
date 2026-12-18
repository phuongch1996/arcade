using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private sealed class OrchardEffect
        {
            public Vector2 Position;
            public float Radius,Age;
            public OrchardGraphic Ring;
            public Text Points;
        }
        private readonly List<OrchardEffect> orchardEffects=new();

        private OrchardGraphic CreateOrchardArt(Transform parent,int kind,string name)
        {
            var rect=Element(name,parent);
            if(parent==actionField) rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);
            var art=rect.gameObject.AddComponent<OrchardGraphic>();
            art.SetFruit(kind);
            return art;
        }

        private void BuildOrchard(bool picker)
        {
            orchardEffects.Clear();
            orchardOptions=null;
            screenBackdrop.color=DotBackground;
            gameViewport.gameObject.SetActive(false);
            if(!picker) gameStatusPanel.gameObject.SetActive(false);
            foreach(var button in gameToolbar.GetComponentsInChildren<Button>())
                Size((RectTransform)button.transform,72,72);

            actionField=Element("Orchard",page);
            actionField.SetAsFirstSibling();
            actionField.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            actionField.anchorMin=actionField.anchorMax=actionField.pivot=new Vector2(.5f,1);
            actionField.sizeDelta=new Vector2(580,770);
            // Match the origin used by the physics calculations.
            void Bar(string name,Color tint,float x,float y,float w,float h)
            {
                var bar=Shape(name,tint,w,h,x,y);
                bar.anchorMin=bar.anchorMax=new Vector2(.5f,1);
                bar.anchoredPosition=new Vector2(x,y);
            }
            Bar("Left wall",DotBlue,-285,-385,10,770);
            Bar("Right wall",DotBlue,285,-385,10,770);
            Bar("Floor",DotBlue,0,-765,560,10);
            if(!picker)
            {
                fruitGuide=Shape("Drop guide",new Color(.875f,.875f,.875f,.55f),3,800,0,0);
                fruitGuide.anchorMin=fruitGuide.anchorMax=new Vector2(.5f,1);
                fruitGuide.pivot=new Vector2(.5f,0);
                fruitMarker=CreateOrchardArt(actionField,fruitNext,"Held fruit");
            }
            var warning=Element("Danger line",actionField);
            warning.anchorMin=warning.anchorMax=new Vector2(.5f,1);
            warning.anchoredPosition=Vector2.up*DangerLine;
            warning.sizeDelta=new Vector2(560,3);
            orchardLine=warning.gameObject.AddComponent<CanvasGroup>();
            orchardLine.alpha=.4f;
            for(int x=-271;x<280;x+=20)
            {
                var dash=Element("Dash",warning);
                dash.sizeDelta=new Vector2(10,3);
                dash.anchoredPosition=Vector2.right*x;
                var image=dash.gameObject.AddComponent<Image>();
                image.raycastTarget=false;
                image.color=DotRed;
            }

            orchardHud=Element("Orchard score and preview",page);
            orchardHud.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            orchardHud.anchorMin=orchardHud.anchorMax=orchardHud.pivot=new Vector2(.5f,1);
            orchardHud.anchoredPosition=Vector2.down*110;
            orchardHud.sizeDelta=new Vector2(720,150);
            orchardScore=BeatText(orchardHud,"0",180,40,360,68,54);
            orchardRecord=BeatText(orchardHud,"Best 0",180,110,360,38,24);
            var caption=BeatText(orchardHud,"Next",562,0,144,36,29);
            caption.color=orchardScore.color=orchardRecord.color=DinoInk;
            if(!picker)
            {
                fruitPreview=CreateOrchardArt(orchardHud,fruitQueued,"Next fruit");
                fruitPreview.rectTransform.anchoredPosition=new Vector2(275,5);
                fruitPreview.rectTransform.localScale=Vector3.one*.62f;
                RefreshOrchardScore();
            }
            FitOrchard();
        }

        private void FitOrchard()
        {
            if(actionField==null || actionField.parent!=page) return;
            float h=page.rect.height;
            float available=h-page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            float scale=Mathf.Min(1,Mathf.Min(page.rect.width/650,available/1150));
            scale=Mathf.Max(.1f,scale);
            float top=Mathf.Clamp(h*.5f-352*scale,372*scale,available-770*scale);
            actionField.anchoredPosition=Vector2.down*top;
            actionField.localScale=Vector3.one*scale;
            orchardHud.localScale=Vector3.one*scale;
            orchardHud.anchoredPosition=Vector2.down*Mathf.Max(100,110*scale);
            if(orchardOptions!=null)
            {
                orchardOptions.anchoredPosition=Vector2.down*Mathf.Min(h*.5f,available-105);
                orchardOptions.localScale=Vector3.one*Mathf.Min(1,page.rect.width/520);
            }
        }

        private void ShowOrchardOptions()
        {
            BuildOrchard(true);
            var saved=ReadOrchard();
            var shade=Element("Dim orchard",page);
            shade.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            Stretch(shade);
            shade.gameObject.AddComponent<Image>().color=new Color(0,0,0,.64f);
            orchardHud.SetSiblingIndex(1);
            shade.SetSiblingIndex(2);
            orchardOptions=BeatBox(page,"Orchard options",0,0,480,176,DotBackground).rectTransform;
            orchardOptions.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            orchardOptions.anchorMin=orchardOptions.anchorMax=new Vector2(.5f,1);
            orchardOptions.pivot=Vector2.one*.5f;
            BeatText(orchardOptions,"Orchard Drop",10,3,460,68,38);
            void Choice(string text,float x,OrchardRound round,bool enabled=true)
            {
                var image=BeatBox(orchardOptions,text,x,88,220,66,BeatCyan);
                var shadow=image.gameObject.AddComponent<Shadow>();
                shadow.effectColor=new Color32(10,98,148,255);
                shadow.effectDistance=Vector2.down*6;
                var label=BeatText(image.transform,text,0,0,220,66,32);
                var button=BeatClick(image,()=>
                {
                    orchardResume=round;
                    BeginLevel(Game.FruitMerge,0,seedSource.Next());
                });
                if(!enabled)
                {
                    button.interactable=false;
                    label.color=new Color(1,1,1,.4f);
                }
            }
            Choice("Continue",16,saved,saved!=null);
            Choice("Start",244,null);
            FitOrchard();
            FadeIn(orchardOptions);
        }

        private void RefreshOrchardScore()
        {
            orchardScore.text=score.ToString();
            orchardRecord.text="Best "+orchardBest;
        }

        private void SetFruitCursor(float x)
        {
            float radius=OrchardGraphic.Radii[fruitNext];
            fruitCursor=Mathf.Clamp(x,-OrchardHalf+radius,OrchardHalf-radius);
            fruitMarker.rectTransform.anchoredPosition=new Vector2(fruitCursor,FruitRelease);
            fruitGuide.anchoredPosition=new Vector2(fruitCursor,OrchardFloor);
            fruitGuide.sizeDelta=new Vector2(3,FruitRelease-radius-OrchardFloor);
        }

        private void RefreshOrchardAim()
        {
            fruitMarker.SetFruit(fruitNext);
            fruitPreview.SetFruit(fruitQueued);
            SetFruitCursor(fruitCursor);
        }

        private void DrawOrchard()
        {
            foreach(var fruit in fruits)
            {
                fruit.Rect.anchoredPosition=fruit.Position;
                fruit.Rect.localRotation=Quaternion.Euler(0,0,fruit.Angle*Mathf.Rad2Deg);
            }
            orchardLine.alpha=orchardBlink>0 ? .55f+.45f*Mathf.Abs(Mathf.Sin(6*orchardBlink)) : .4f;
        }

        private void OrchardBurst(Vector2 pos,float radius,int points)
        {
            var ring=Element("Merge ripple",actionField);
            ring.anchorMin=ring.anchorMax=new Vector2(.5f,1);
            ring.anchoredPosition=pos;
            ring.sizeDelta=Vector2.one*radius*2.5f;
            var effect=new OrchardEffect
            {
                Position=pos, Radius=radius, Ring=ring.gameObject.AddComponent<OrchardGraphic>()
            };
            effect.Ring.SetRing(radius*.5f,.7f);
            if(points>0)
            {
                effect.Points=Label(actionField,"+"+points,30,-1,DinoInk);
                var rect=effect.Points.rectTransform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);
                rect.sizeDelta=new Vector2(120,40);
                rect.anchoredPosition=pos+Vector2.up*24;
            }
            orchardEffects.Add(effect);
        }

        private void AdvanceOrchardEffects(float dt)
        {
            for(int i=orchardEffects.Count-1;i>=0;i--)
            {
                var e=orchardEffects[i];
                e.Age+=dt;
                float progress=Mathf.Clamp01(e.Age/.3f);
                if(e.Ring!=null)
                {
                    if(progress<1) e.Ring.SetRing(e.Radius*(.5f+.7f*progress),.7f*(1-progress));
                    else { Destroy(e.Ring.gameObject); e.Ring=null; }
                }
                if(e.Points!=null)
                {
                    float fade=Mathf.Clamp01(e.Age/.8f);
                    e.Points.rectTransform.anchoredPosition=e.Position+Vector2.up*(24+56*fade);
                    e.Points.color=new Color(.88f,.88f,.88f,1-fade);
                    if(fade>=1) { Destroy(e.Points.gameObject); e.Points=null; }
                }
                if(e.Ring==null && e.Points==null) orchardEffects.RemoveAt(i);
            }
        }
    }
}

