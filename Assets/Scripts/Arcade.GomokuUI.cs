using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private Image gomokuPlayer;
        private Image[] gomokuStones;
        private RectTransform gomokuPanel, gomokuHud, gomokuThinking, gomokuSpinner, gomokuStrike;
        private int gomokuDifficulty=1;
        private bool gomokuSecond;

        private RectTransform GomokuLayer(string name, float width, float height)
        {
            var rect=Element(name,page);
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            rect.sizeDelta=new Vector2(width,height);
            return rect;
        }

        private void BuildGomokuHud(bool picker)
        {
            gameViewport.gameObject.SetActive(false);
            if (!picker) gameStatusPanel.gameObject.SetActive(false);
            screenBackdrop.color=DotBackground;
            foreach (var button in gameToolbar.GetComponentsInChildren<Button>())
                Size((RectTransform)button.transform,72,72);
            gomokuHud=GomokuLayer("Gomoku turn",720,112);
            gomokuHud.anchorMin=gomokuHud.anchorMax=gomokuHud.pivot=new Vector2(.5f,1);
            gomokuHud.anchoredPosition=Vector2.down*120;
            BeatText(gomokuHud,"Current player",96,40,303,64,36,TextAnchor.MiddleRight).color=DinoInk;
            gomokuPlayer=Art(gomokuHud,"Pocket/Stone");
            BeatPlace(gomokuPlayer.rectTransform,416,40,64,64);
            gomokuPlayer.color=DotRed;
            var row=Row(gomokuHud,68);
            BeatPlace(row,540,0,150,68);
            var layout=row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth=false;
            layout.childAlignment=TextAnchor.MiddleRight;
            AddUndoRow(row:row);
            DotActionStyle(undoButton);
            var label=undoButton.GetComponentInChildren<Text>();
            label.resizeTextMaxSize=label.fontSize=30;
            label.rectTransform.offsetMin=new Vector2(56,8);
            ((RectTransform)undoButton.transform.Find("Button icon")).sizeDelta=Vector2.one*38;
            FitActionButton(label,68);
        }

        private void ShowGomokuOptions(LevelPreset[] presets)
        {
            BuildGomokuHud(true);
            var shade=GomokuLayer("Gomoku shade",0,0);
            Stretch(shade);
            shade.gameObject.AddComponent<Image>().color=new Color(0,0,0,.45f);
            shade.SetSiblingIndex(gameToolbar.GetSiblingIndex());
            gomokuHud.SetAsFirstSibling();
            gomokuPanel=GomokuLayer("Five in a Row",640,826);
            DotTile(gomokuPanel.gameObject.AddComponent<Image>(),DotBackground,.7f);
            BeatText(gomokuPanel,"Five in a Row",0,0,640,88,38);
            var blue=new Color32(20,87,139,255);
            var cpu=BeatBox(gomokuPanel,"CPU game",16,88,608,433,blue).rectTransform;
            var local=BeatBox(gomokuPanel,"Local game",16,537,608,273,blue).rectTransform;
            foreach (var panel in new[]{cpu,local})
            {
                panel.GetComponent<Image>().pixelsPerUnitMultiplier=.7f;
                bool solo=panel==cpu;
                BeatText(panel,solo?"Vs CPU":"Two players",0,0,608,76,38);
                BeatPlace(Art(panel,solo?"UI/bot_96":"UI/human_96").rectTransform,256,75,96,96);
                var start=SetupAction(panel,solo?344:184,66,34,solo?"Start CPU":"Start local");
                var shadow=start.gameObject.AddComponent<Shadow>();
                shadow.effectColor=new Color32(10,98,148,255);
                shadow.effectDistance=Vector2.down*6;
                BeatClick(start,()=>
                {
                    int index=solo?gomokuDifficulty:0;
                    var preset=presets[index].Copy();
                    preset.local=!solo;
                    preset.second=solo && gomokuSecond;
                    if (!solo) preset.record=".local";
                    PlayConfiguredLevel(Game.Gomoku,index,seedSource.Next(),preset);
                });
            }
            var slider=BeatRange(cpu,"Difficulty",184,468,0,2,gomokuDifficulty,n=>gomokuDifficulty=n);
            var fill=BeatBox(slider.transform,"Fill",0,0,0,68,BeatCyan).rectTransform;
            fill.SetAsFirstSibling();
            void Fill(float value) => fill.sizeDelta=new Vector2(value*234,68);
            slider.onValueChanged.AddListener(Fill);
            Fill(gomokuDifficulty);
            BeatText(cpu,"Color",16,264,180,64,30,TextAnchor.MiddleLeft);
            var redChoice=BeatBox(cpu,"Red",456,264,64,64,DotRed);
            var yellow=BeatBox(cpu,"Yellow",528,264,64,64,DotYellow);
            var check=Art(cpu,"UI/tick_48");
            void Pick(bool second)
            {
                gomokuSecond=second;
                BeatPlace(check.rectTransform,second?540:468,276,40,40);
            }
            BeatClick(redChoice,()=>Pick(false));
            BeatClick(yellow,()=>Pick(true));
            Pick(gomokuSecond);
            FitGomoku();
            FadeIn(gomokuPanel);
        }

        private void BuildGomokuBoard()
        {
            BuildGomokuHud(false);
            float size=gomokuSize*GomokuPitch;
            actionField=GomokuLayer("Five in a Row board",size,size);
            gomokuStones=new Image[board.Length];
            var link=new Color32(20,87,139,255);
            for (int i=0;i<board.Length;i++)
            {
                int x=i%gomokuSize,y=i/gomokuSize;
                var p=BoardPoint(gomokuSize,GomokuPitch,x,y);
                if (x+1<gomokuSize) DotTile(Shape("Across",link,24,8,p.x+24,p.y).GetComponent<Image>(),link,3);
                if (y+1<gomokuSize) DotTile(Shape("Down",link,8,24,p.x,p.y-24).GetComponent<Image>(),link,3);
                gomokuStones[i]=Shape("Intersection",DotBlue,24,24,p.x,p.y,"UI/circle_96").GetComponent<Image>();
            }
            gomokuStrike=Shape("Five in a row",BeatCyan,0,9,0,0);
            gomokuStrike.pivot=new Vector2(0,.5f);
            gomokuStrike.gameObject.SetActive(false);
            gomokuThinking=GomokuLayer("CPU thinking",300,140);
            gomokuSpinner=Element("Spinner",gomokuThinking);
            gomokuSpinner.anchoredPosition=Vector2.up*24;
            for (int i=0;i<8;i++)
            {
                var dot=Art(gomokuSpinner,"UI/circle_96");
                dot.rectTransform.anchoredPosition=Around(i*45,40);
                dot.rectTransform.sizeDelta=Vector2.one*(6+3*i);
                dot.color=DinoInk;
            }
            BeatText(gomokuThinking,"Thinking...",0,99,300,40,30).color=DinoInk;
            FitGomoku();
        }

        private void FitGomoku()
        {
            float h=page.rect.height;
            float bottom=page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            float scale=Mathf.Min(1,page.rect.width/720);
            gomokuHud.localScale=Vector3.one*scale;
            if (level==null)
            {
                float fit=Mathf.Min(scale,(h-bottom-248)/826);
                gomokuPanel.localScale=Vector3.one*fit;
                float middle=Mathf.Clamp(h*.5f,248+413*fit,h-bottom-413*fit);
                gomokuPanel.anchoredPosition=Vector2.down*(middle-h*.5f);
                return;
            }
            // Keep the board centered. Reserve a separate strip for the spinner
            // above the 11% bottom inset, even on shorter phones.
            float half=actionField.rect.width*.5f;
            float fitBoard=Mathf.Min(scale,Mathf.Min((h*.5f-242)/half,(h*.5f-bottom)/(half+154)));
            fitBoard=Mathf.Max(.1f,fitBoard);
            actionField.localScale=Vector3.one*fitBoard;
            gomokuThinking.localScale=Vector3.one*fitBoard;
            float free=h*.5f-bottom-half*fitBoard;
            gomokuThinking.anchoredPosition=Vector2.down*(half*fitBoard+Mathf.Min(free*.64f,free-72*fitBoard));
        }

        private void SetGomokuStone(int at,bool animate)
        {
            var stone=gomokuStones[at];
            int side=board[at];
            stone.sprite=LoadArt(side==0?"UI/circle_96":"Pocket/Stone");
            stone.color=side==1?DotRed:side==2?DotYellow:DotBlue;
            stone.rectTransform.sizeDelta=Vector2.one*(side==0?24:48);
            if (animate) PlayScaleFeedback(stone.rectTransform,.50f,.14f);
        }

        private void ShowGomokuStrike(int first,int last)
        {
            var a=gomokuStones[first].rectTransform.anchoredPosition;
            var delta=gomokuStones[last].rectTransform.anchoredPosition-a;
            gomokuStrike.anchoredPosition=a-delta.normalized*24;
            gomokuStrike.sizeDelta=new Vector2(delta.magnitude+48,9);
            gomokuStrike.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            gomokuStrike.localScale=new Vector3(0,1,1);
            gomokuStrike.gameObject.SetActive(true);
        }

        private void BuildGomokuResult()
        {
            undoButton.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            gameToolbar.SetAsLastSibling();
            Label(resultPanel,GomokuOutcome(),50,66,DinoInk);
            if (gomokuWinner==0) return;
            Size(Element("Winner space",resultPanel),-1,104);
            var stone=Art(resultPanel,"Pocket/Stone");
            Size(stone.rectTransform,-1,160);
            stone.color=gomokuWinner==1?DotRed:DotYellow;
        }
    }
}
