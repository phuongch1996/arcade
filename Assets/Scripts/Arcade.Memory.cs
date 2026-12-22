using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int[] memoryDeck;
        private bool[] memoryMatched;
        private readonly List<int> keyPattern = new();
        private int firstCard, secondCard, pairsLeft, pairsBest;
        private RectTransform pairsRoot;
        private Text pairsClock;
        private PairTile[] pairTiles;
        private float pairTime, pairWait, pairIntro;
        private const float FlipDuration=.16f;
        private static readonly Color[] PairColors =
        {
            new Color32(215,66,119,255), new Color32(238,183,0,255),
            new Color32(0,159,181,255), new Color32(26,85,185,255)
        };
        private static readonly string[] ExtraFaces =
        {
            "Gem","Alien","DinoIdle","CactusLarge","DinoWingUp","House","Down","Jump",
            "People","Woman","Hoof","Hint","Home/Horse","Home/Balloon","Home/Arrows",
            "Home/Rhythm","Home/Game2048","Home/Klondike","Home/BubbleShooter","Home/Coreball",
            "Home/DotsAndBoxes","Home/Gomoku"
        };

        private sealed class PairTile
        {
            public RectTransform rect;
            public CanvasGroup group;
            public Image icon;
            public float flip;
            public bool up;
        }

        private void ShowPairOptions()
        {
            body.gameObject.SetActive(false);
            int choice=Mathf.Clamp(PlayerPrefs.GetInt("pairs.mode"),0,2);
            var panel=BeatBox(gameViewport,"Memory options",0,0,480,270,DotBackground).rectTransform;
            pairsRoot=panel;
            panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
            panel.anchoredPosition=Vector2.zero;
            BeatText(panel,"Memory Pairs",12,4,456,66,37);
            BeatRange(panel,"Difficulty",84,340,0,2,choice,n=>choice=n);
            var start=SetupAction(panel,178,68,32);
            HeadShadow(start);
            BeatClick(start,()=>{
                PlayerPrefs.SetInt("pairs.mode",choice);
                PlayerPrefs.Save();
                BeginLevel(Game.MemoryCard,choice,seedSource.Next());
            });
        }

        private void StartMemoryCards()
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            int n=level.columns;
            pairsLeft=n*level.rows/2;
            memoryDeck=Enumerable.Range(0,pairsLeft).SelectMany(id=>new[]{id,id}).ToArray();
            Shuffle(memoryDeck);
            memoryMatched=new bool[memoryDeck.Length];
            firstCard=secondCard=-1;
            pairTime=pairWait=0;
            pairIntro=1.1f;
            pairsBest=PlayerPrefs.GetInt(LevelScoreKey());
            pairsClock=BeatText(toolbarCenter,"00:00.000",5,0,285,72,39,TextAnchor.MiddleLeft);
            SetGameStatus("0","Best "+pairsBest);
            pairsRoot=Element("Pairs board",gameViewport);
            pairsRoot.anchorMin=pairsRoot.anchorMax=pairsRoot.pivot=Vector2.one*.5f;
            pairsRoot.sizeDelta=new Vector2(640,768);
            pairTiles=new PairTile[memoryDeck.Length];
            float w=640f/n,h=768f/level.rows;
            for(int i=0;i<memoryDeck.Length;i++)
            {
                int cell=i,id=memoryDeck[i];
                var face=BeatBox(pairsRoot,"Card "+i,i%n*w+1.6f,i/n*h+1.6f,w-3.2f,h-3.2f,PairColors[i%4]);
                face.pixelsPerUnitMultiplier=n*.21f;
                var icon=Art(face.transform,"Pocket/"+(id<28 ? "Pairs/"+id : ExtraFaces[id-28]));
                Stretch(icon.rectTransform);
                icon.rectTransform.offsetMin=Vector2.one*w*.056f;
                icon.rectTransform.offsetMax=-icon.rectTransform.offsetMin;
                icon.enabled=false;
                var group=face.gameObject.AddComponent<CanvasGroup>();
                group.alpha=0;
                group.blocksRaycasts=false;
                pairTiles[i]=new PairTile { rect=face.rectTransform,group=group,icon=icon };
                BeatClick(face,()=>FlipMemoryCard(cell), clickSound:false);
            }
            tick=()=>AdvancePairs(Time.unscaledDeltaTime);
        }

        private void FlipMemoryCard(int card)
        {
            if(ended || GameplayPaused || pairIntro>0 || secondCard>=0 || memoryMatched[card] || firstCard==card) return;
            pairTiles[card].up=true;
            PlayGameSound("card",.48f);
            if(firstCard<0) { firstCard=card; return; }
            secondCard=card;
            pairWait=0;
            score=Math.Max(0,score-1);
            if(memoryDeck[firstCard]==memoryDeck[card])
            {
                score+=100;
                memoryMatched[firstCard]=memoryMatched[card]=true;
                pairsLeft--;
            }
            status.text=score.ToString();
        }

        private void AdvancePairs(float dt)
        {
            if(pairIntro>0)
            {
                pairIntro=Mathf.Max(0,pairIntro-dt);
                for(int i=0;i<pairTiles.Length;i++)
                {
                    var tile=pairTiles[i];
                    float t=Mathf.SmoothStep(0,1,(1.1f-pairIntro-.76f*i/pairTiles.Length)/.32f);
                    tile.group.alpha=t;
                    tile.rect.localScale=Vector3.one*(.7f+.3f*t);
                    tile.group.blocksRaycasts=pairIntro<=0;
                }
                return;
            }
            if(pairsLeft>0)
            {
                pairTime+=dt;
                int ms=Mathf.RoundToInt(pairTime*1000);
                pairsClock.text=$"{ms/60000:00}:{ms/1000%60:00}.{ms%1000:000}";
            }
            if(firstCard<0) return;
            void Turn(int index)
            {
                var tile=pairTiles[index];
                tile.flip=Mathf.MoveTowards(tile.flip,tile.up ? 1 : 0,dt/FlipDuration);
                tile.icon.enabled=tile.flip>=.5f;
                tile.rect.localScale=new Vector3(Mathf.Max(.015f,Mathf.Abs(Mathf.Cos(Mathf.PI*tile.flip))),1,1);
            }
            Turn(firstCard);
            if(secondCard<0) return;
            Turn(secondCard);
            float previousWait = pairWait;
            pairWait+=dt;
            var a=pairTiles[firstCard];
            var b=pairTiles[secondCard];
            if(memoryMatched[firstCard])
            {
                a.group.blocksRaycasts=b.group.blocksRaycasts=false;
                if (previousWait < .18f && pairWait >= .18f) PlayGameSound("pop");
                float fade=Mathf.SmoothStep(0,1,(pairWait-.18f)/.28f);
                a.group.alpha=b.group.alpha=1-fade;
                if(fade<1) return;
                a.rect.gameObject.SetActive(false);
                b.rect.gameObject.SetActive(false);
            }
            else
            {
                if(pairWait<.57f) return;
                if (a.up) PlayGameSound("card", .48f);
                a.up=b.up=false;
                if(a.flip>0 || b.flip>0) return;
            }
            firstCard=secondCard=-1;
            if(pairsLeft!=0) return;
            // Approximate the time deduction observed after the last match.
            score=Mathf.Max(0,score-Mathf.RoundToInt(Mathf.Max(0,pairTime-60)*7));
            Finish("Victory",true);
        }

        private enum KeyPhase { LeadIn, Playing, Input, Miss }
        private KeyPhase keyPhase;
        private RectTransform keyRoot;
        private Image[] keyFaces;
        private PianoKey[] pianoKeys;
        private readonly List<Image> keyDots = new();
        private int keyPosition, creditedKeys;
        private float keyTimer;
        private static readonly string[] KeyNotes = { "c6", "d6", "e6", "f6", "g6", "a6", "b6", "c7" };
        private static readonly Color32[][] KeyPalette =
        {
            new Color32[] { new(241,72,136,255),new(255,205,10,255),new(0,191,206,255),new(25,107,205,255) },
            new Color32[] { new(241,72,136,255),new(255,140,38,255),new(219,204,10,255),
                new(53,186,143,255),new(15,153,196,255),new(20,92,193,255) },
            new Color32[] { new(241,72,136,255),new(255,128,78,255),new(255,186,5,255),new(180,199,30,255),
                new(67,184,122,255),new(0,177,194,255),new(15,137,193,255),new(20,92,193,255) }
        };

        private void ShowKeyOptions()
        {
            int choice=Mathf.Clamp(PlayerPrefs.GetInt("keys.mode"),0,2);
            BuildKeyBoard(choice,true);
            var panel=BeatBox(keyRoot,"Memory Keys options",20,144,480,270,DotBackground).rectTransform;
            BeatText(panel,"Memory Keys",12,5,456,62,37);
            BeatRange(panel,"Difficulty",84,340,0,2,choice,n=>choice=n);
            var start=SetupAction(panel,177,70,32);
            HeadShadow(start);
            BeatClick(start,()=>{
                PlayerPrefs.SetInt("keys.mode",choice);
                PlayerPrefs.Save();
                BeginLevel(Game.MemoryKey,choice,seedSource.Next());
            });
        }

        private void BuildKeyBoard(int difficulty,bool preview)
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            keyDots.Clear();
            keyRoot=Element("Key board",gameViewport);
            keyRoot.anchorMin=keyRoot.anchorMax=keyRoot.pivot=Vector2.one*.5f;
            keyRoot.sizeDelta=new Vector2(520,560);
            var palette=KeyPalette[difficulty];
            int rows=difficulty==0 ? 1 : 2, columns=palette.Length/rows;
            float width=536f/columns-16,height=536f/rows-16;
            keyFaces=new Image[palette.Length];
            pianoKeys=new PianoKey[palette.Length];
            for(int i=0;i<palette.Length;i++)
            {
                int index=i;
                Color tint=palette[i];
                if(preview) tint=Color.Lerp(tint,Color.black,.57f);
                var pad=BeatBox(keyRoot,"Key "+(i+1),i%columns*(width+16),20+i/columns*(height+16),width,height,
                    Color.Lerp(tint,Color.black,.2f));
                var face=BeatBox(pad.transform,"Face",0,0,width,height-PianoKey.Depth,tint);
                keyFaces[i]=face;
                if(preview) continue;
                pad.raycastTarget=true;
                var input=pad.gameObject.AddComponent<PianoKey>();
                input.Bind(face);
                input.onClick.AddListener(()=>RecallKey(index));
                pianoKeys[i]=input;
            }
        }

        private void StartMemoryKeys()
        {
            BuildKeyBoard(level.difficulty,false);
            keyPattern.Clear();
            SetGameStatus("0","Best "+PlayerPrefs.GetInt(LevelScoreKey()));
            NextKeySequence();
            ResetKeyDots();
            tick=()=>AdvanceKeys(Time.unscaledDeltaTime);
        }

        private void NextKeySequence()
        {
            int extra=keyPattern.Count==0 ? level.initial : 1;
            for(int i=0;i<extra;i++) keyPattern.Add(random.Next(level.count));
            creditedKeys=0;
            keyPhase=KeyPhase.LeadIn;
            keyTimer=1;
            keyPosition=0;
        }

        private void ResetKeyDots()
        {
            while(keyDots.Count<keyPattern.Count)
                keyDots.Add(Art(keyRoot,"UI/circle_96"));
            float step=Mathf.Min(20,520f/keyDots.Count);
            for(int i=0;i<keyDots.Count;i++)
            {
                BeatPlace(keyDots[i].rectTransform,i*step,556-step*.4f,step*.8f,step*.8f);
                keyDots[i].color=Color.white;
            }
        }

        private void PressKey(int key,bool wrong=false)
        {
            pianoKeys[key].Press(wrong);
            PlaySoundAsset("Memory/"+KeyNotes[key],.65f);
        }

        private void AdvanceKeys(float dt)
        {
            foreach(var keyButton in pianoKeys) keyButton.Advance(dt);
            if(keyPhase==KeyPhase.Input) return;
            keyTimer-=dt;
            if(keyTimer>0) return;
            if(keyPhase==KeyPhase.Miss)
            {
                Finish("Game over",revive:()=>{
                    gamePauseButton.interactable=true;
                    gameStatusPanel.gameObject.SetActive(true);
                    controls.gameObject.SetActive(false);
                    keyPosition=0;
                    keyTimer=1;
                    keyPhase=KeyPhase.LeadIn;
                    ResetKeyDots();
                });
                return;
            }
            if(keyPhase==KeyPhase.LeadIn)
            {
                ResetKeyDots();
                keyPhase=KeyPhase.Playing;
            }
            if(keyPosition==keyPattern.Count)
            {
                ResetKeyDots();
                keyPosition=0;
                keyPhase=KeyPhase.Input;
                return;
            }
            int key=keyPattern[keyPosition];
            keyDots[keyPosition++].color=keyFaces[key].color;
            PressKey(key);
            keyTimer=Mathf.Max(.25f,keyTimer+level.seconds);
        }

        private void RecallKey(int key)
        {
            if(ended || GameplayPaused || keyPhase!=KeyPhase.Input) return;
            bool wrong=keyPattern[keyPosition]!=key;
            PressKey(key,wrong);
            if(wrong)
            {
                keyPhase=KeyPhase.Miss;
                keyTimer=.36f;
                return;
            }
            keyDots[keyPosition++].color=keyFaces[key].color;
            // Replaying a sequence after a revive must not award the same notes twice.
            if(keyPosition>creditedKeys)
            {
                creditedKeys=keyPosition;
                status.text=(++score).ToString();
            }
            if(keyPosition==keyPattern.Count) NextKeySequence();
        }

        private bool quickHints;
        private RectTransform quickPanel;

        private void QuickToggle(RectTransform row,string title,float width,bool value,Action<bool> changed)
        {
            BeatText(row,title,0,0,width-146,68,30,TextAnchor.MiddleLeft);
            var toggle=BeatBox(row,title,width-138,0,138,68,BeatCyan);
            var mark=Art(toggle.transform,"UI/tick_48");
            BeatPlace(mark.rectTransform,12,13,42,42);
            var label=BeatText(toggle.transform,"",52,0,80,68,30);
            void Render()
            {
                toggle.color=value ? BeatCyan : new Color32(71,84,110,255);
                mark.enabled=value;
                BeatPlace(label.rectTransform,value?52:0,0,value?80:138,68);
                label.text=value?"On":"Off";
            }
            Render();
            BeatClick(toggle,()=>{
                value=!value;
                Render();
                changed(value);
            });
        }

        private void SetQuickHints(bool enabled)
        {
            quickHints=enabled;
            quickIdle=0;
            if(level!=null && quickExpected<=quickTiles.Length && quickTiles[quickExpected-1]!=null)
                quickTiles[quickExpected-1].localScale=Vector3.one;
            PlayerPrefs.SetInt("quick.hints",enabled?1:0);
            PlayerPrefs.Save();
        }

        private void ShowQuickOptions()
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            var setup=levelSets[Game.Quick100][3].Copy();
            int mode=Mathf.Clamp(PlayerPrefs.GetInt("quick.mode",1),0,2);
            bool timed=PlayerPrefs.GetInt("quick.challenge")==1;
            quickHints=PlayerPrefs.GetInt("quick.hints")==1;
            setup.goal=Mathf.Clamp(PlayerPrefs.GetInt("quick.count",setup.goal),10,400);
            setup.seconds=Mathf.Clamp(PlayerPrefs.GetInt("quick.limit",(int)setup.seconds),0,600);
            quickPanel=BeatBox(gameViewport,"Quick 100 options",0,0,500,530,DotBackground).rectTransform;
            quickPanel.anchorMin=quickPanel.anchorMax=quickPanel.pivot=Vector2.one*.5f;
            BeatText(quickPanel,"Quick 100",10,6,480,62,38);
            RectTransform RowAt(string name,int y)
            {
                var row=Element(name,quickPanel);
                BeatPlace(row,16,y,468,68);
                return row;
            }
            QuickToggle(RowAt("Hint option",82),"Hint",468,quickHints,SetQuickHints);
            var classic=Element("Classic",quickPanel);
            var challenge=Element("Timed",quickPanel);
            BeatPlace(classic,0,0,500,440);
            BeatPlace(challenge,0,0,500,530);
            void Range(RectTransform panel,string title,int top,int min,int max,int value,Action<int> change,Func<int,string> format)
            {
                var slider=BeatRange(panel,title,top,360,min,max,value,change,format:format);
                var fill=BeatBox(slider.transform,"Fill",0,0,0,68,new Color32(43,174,192,255)).rectTransform;
                fill.SetAsFirstSibling();
                void Fill(float _) => fill.sizeDelta=new Vector2(slider.normalizedValue*360,68);
                slider.onValueChanged.AddListener(Fill);
                Fill(value);
            }
            Range(classic,"Difficulty",254,0,2,mode,n=>mode=n,n=>BeatModes[n]);
            Range(challenge,"Bubbles",254,10,400,setup.goal,n=>setup.goal=n,n=>n.ToString());
            Range(challenge,"Time",340,0,600,(int)setup.seconds,n=>setup.seconds=n,n=>$"{n/60:00}:{n%60:00}");
            var footer=RowAt("Actions",350);
            var start=SetupAction(footer,0,68,32,shadow:true);
            void Mode(bool enabled)
            {
                timed=enabled;
                challenge.gameObject.SetActive(timed);
                classic.gameObject.SetActive(!timed);
                quickPanel.sizeDelta=new Vector2(500,timed?530:444);
                footer.anchoredPosition=new Vector2(16,timed?-436:-350);
            }
            Mode(timed);
            QuickToggle(RowAt("Challenge option",168),"Challenge",468,timed,Mode);
            BeatClick(start,()=>{
                PlayerPrefs.SetInt("quick.mode",mode);
                PlayerPrefs.SetInt("quick.challenge",timed?1:0);
                PlayerPrefs.SetInt("quick.count",setup.goal);
                PlayerPrefs.SetInt("quick.limit",(int)setup.seconds);
                PlayerPrefs.Save();
                if(timed) PlayConfiguredLevel(Game.Quick100,3,seedSource.Next(),setup);
                else BeginLevel(Game.Quick100,mode,seedSource.Next());
            });
        }

        private static readonly Color32[] NumberPalette =
        {
            new(232,101,158,255), new(255,205,18,255),
            new(43,174,192,255), new(26,109,174,255)
        };
        private const float QuickRadius=75, QuickStep=1f/60, QuickGrow=.07f;
        private RectTransform[] quickTiles;
        private RectTransform quickRoot,quickEffects;
        private int quickExpected,quickDealt,quickParticle;
        private float quickIntro,quickElapsed,quickLimit,quickIdle,quickFinish;
        private readonly QuickSpeck[] quickSpecks=new QuickSpeck[144];
        private struct QuickSpeck
        {
            public Image image;
            public Vector2 origin,velocity;
            public float age;
        }

        private void StartQuick100()
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            quickHints=PlayerPrefs.GetInt("quick.hints")==1;
            quickExpected=1;
            quickDealt=quickParticle=0;
            quickElapsed=quickIdle=quickFinish=0;
            quickLimit=level.seconds;
            quickTiles=new RectTransform[level.goal];
            Array.Clear(quickSpecks,0,quickSpecks.Length);
            quickRoot=Element("Number bubbles",gameViewport);
            Stretch(quickRoot);
            quickRoot.gameObject.AddComponent<RectMask2D>();
            quickEffects=Element("Pops",quickRoot);
            Stretch(quickEffects);
            int best=PlayerPrefs.GetInt(LevelScoreKey());
            SetGameStatus(FormatRunTime(0),level.challenge?"":"Best "+(best==0?"-":FormatRunTime(best)));
            status.fontStyle=FontStyle.Normal;
            gamePauseButton.interactable=false;
            quickIntro=(level.goal-1)*QuickStep+QuickGrow;
            tick=()=>AdvanceQuick(Time.unscaledDeltaTime);
        }

        // Deal in descending order. The next number always sits above every overlapping bubble.
        private void DealQuick(int index)
        {
            var rim=Art(quickRoot,"UI/circle_192");
            var rect=quickTiles[index]=rim.rectTransform;
            rect.name="Bubble "+(index+1);
            rect.sizeDelta=Vector2.one*(2*QuickRadius);
            Vector2 anchor=new((float)random.NextDouble(),(float)random.NextDouble());
            rect.anchorMin=rect.anchorMax=anchor;
            rect.anchoredPosition=(Vector2.one-2*anchor)*QuickRadius;
            var face=Art(rect,"UI/circle_192");
            face.color=NumberPalette[random.Next(NumberPalette.Length)];
            rim.color=Color.Lerp(face.color,Color.black,.19f);
            face.rectTransform.sizeDelta=Vector2.one*(2*QuickRadius-15);
            var label=Label(rect,(index+1).ToString(),index>=99?66:72,-1,Color.white);
            Stretch(label.rectTransform);
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
        }

        private void AdvanceQuick(float dt)
        {
            if(quickIntro>0)
            {
                quickIntro=Mathf.Max(0,quickIntro-dt);
                float dealTime=(level.goal-1)*QuickStep+QuickGrow-quickIntro;
                int first=Mathf.Max(0,quickDealt-Mathf.CeilToInt(QuickGrow/QuickStep));
                int before = quickDealt;
                while(quickDealt<level.goal && quickDealt*QuickStep<=dealTime)
                    DealQuick(level.goal-1-quickDealt++);
                if ((quickDealt + 4) / 5 > (before + 4) / 5) PlayGameSound("pop", .34f);
                for(int i=first;i<quickDealt;i++)
                {
                    float scale=Mathf.SmoothStep(0,1,(dealTime-i*QuickStep)/QuickGrow);
                    quickTiles[level.goal-1-i].localScale=Vector3.one*scale;
                }
                if(quickIntro>0) return;
                quickEffects.SetAsLastSibling();
                BindPlayInput(quickRoot,null,release:ReleaseQuick);
                gamePauseButton.interactable=true;
                dt=0;
            }
            AnimateQuickPops(dt);
            if(quickFinish>0)
            {
                quickFinish-=dt;
                if(quickFinish<=0) Finish("All bubbles popped",won:true);
                return;
            }
            quickElapsed=level.challenge ? Mathf.Min(quickLimit,quickElapsed+dt) : quickElapsed+dt;
            score=Mathf.Max(1,Mathf.RoundToInt(quickElapsed*1000));
            float clock=level.challenge?Mathf.Max(0,quickLimit-quickElapsed):quickElapsed;
            status.text=FormatRunTime(Mathf.RoundToInt(clock*1000));
            if(level.challenge && quickElapsed>=quickLimit)
            {
                Finish("Time up",revive:ResumeQuick);
                return;
            }
            if(!quickHints) return;
            quickIdle+=dt;
            if(quickIdle<5) return;
            float pulse=Mathf.Clamp01((quickIdle-5)/.85f);
            quickTiles[quickExpected-1].localScale=Vector3.one*(1+.24f*Mathf.Sin(pulse*Mathf.PI));
            if(pulse>=1) quickIdle-=5;
        }

        private void ResumeQuick()
        {
            controls.gameObject.SetActive(false);
            gamePauseButton.interactable=true;
            quickLimit=quickElapsed+Mathf.Max(1,level.seconds*.5f);
            AdvanceQuick(0);
        }

        private void ReleaseQuick(Vector2 screenPoint)
        {
            if(ended || GameplayPaused || quickIntro>0 || quickExpected>quickTiles.Length) return;
            var target=quickTiles[quickExpected-1];
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(target,screenPoint,canvas.worldCamera,out var p)
                && p.sqrMagnitude<=QuickRadius*QuickRadius) TapQuick(quickExpected-1);
        }

        private void TapQuick(int index)
        {
            if(ended || GameplayPaused || quickIntro>0 || index!=quickExpected-1 || index>=quickTiles.Length) return;
            var tile=quickTiles[index];
            PopQuick(tile.localPosition,tile.GetChild(0).GetComponent<Image>().color);
            PlayGameSound("pop",.5f);
            tile.gameObject.SetActive(false);
            quickIdle=0;
            quickExpected++;
            if(quickExpected<=level.goal) return;
            gamePauseButton.interactable=false;
            quickFinish=.42f;
        }

        private void PopQuick(Vector2 origin,Color color)
        {
            for(int i=0;i<24;i++)
            {
                ref var dot=ref quickSpecks[quickParticle++%quickSpecks.Length];
                if(!dot.image) dot.image=Art(quickEffects,"UI/circle_96");
                float angle=(i+(float)random.NextDouble())*Mathf.PI/12;
                dot.velocity=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(220+random.Next(230));
                dot.origin=origin;
                dot.age=0;
                dot.image.enabled=true;
                dot.image.color=color;
                dot.image.rectTransform.sizeDelta=Vector2.one*random.Next(12,27);
                dot.image.rectTransform.anchoredPosition=origin;
                dot.image.rectTransform.localScale=Vector3.one;
            }
        }

        private void AnimateQuickPops(float dt)
        {
            for(int i=0;i<quickSpecks.Length;i++)
            {
                ref var dot=ref quickSpecks[i];
                if(!dot.image || !dot.image.enabled) continue;
                dot.age+=dt;
                if(dot.age>=.65f) { dot.image.enabled=false; continue; }
                dot.image.rectTransform.anchoredPosition=dot.origin+dot.velocity*dot.age+Vector2.down*(230*dot.age*dot.age);
                dot.image.rectTransform.localScale=Vector3.one*(1-dot.age/.65f);
            }
        }
    }
}
