using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int mineWidth, mineHeight, mineCount, safeOpened, flagCount, mineHit;
        private bool[] mined, opened, flagged;
        private bool minesPlaced;
        private RectTransform mineRoot;
        private Image[] mineTiles;
        private Text mineClock, mineFlags;
        private float mineDelay, minePopAt;
        private int minePops;
        private static readonly Color32 MineHidden = new(43,174,192,255);
        private static readonly Color32[] MineClues =
        {
            new(24,108,170,255), new(94,142,125,255), new(179,169,69,255),
            new(255,202,16,255), new(250,133,43,255), new(231,76,112,255),
            new(180,80,201,255), new(114,78,202,255), new(68,60,151,255)
        };
        private RectTransform puzzleBoard;
        private int puzzleMoves;

        private void MineSurface(float width,float height)
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            mineRoot=Element("Minesweeper",gameViewport);
            mineRoot.anchorMin=mineRoot.anchorMax=mineRoot.pivot=Vector2.one*.5f;
            mineRoot.sizeDelta=new Vector2(width,height);
        }

        private void ShowMineOptions()
        {
            MineSurface(510,520);
            var setup=levelSets[Game.Minesweeper][3].Copy();
            bool challenge=PlayerPrefs.GetInt("mines.challenge")==1;
            int mode=Mathf.Clamp(PlayerPrefs.GetInt("mines.mode",1),0,2);
            setup.rows=Mathf.Clamp(PlayerPrefs.GetInt("mines.rows",setup.rows),1,26);
            int Limit() => Mathf.RoundToInt(setup.rows*setup.columns*.3f);
            setup.count=Mathf.Clamp(PlayerPrefs.GetInt("mines.count",setup.count),1,Limit());
            setup.seconds=Mathf.Clamp(PlayerPrefs.GetInt("mines.time",(int)setup.seconds),1,1800);
            var panel=BeatBox(mineRoot,"Mine options",0,0,510,520,DotBackground).rectTransform;
            BeatText(panel,"Minesweeper",10,6,490,60,38);
            BeatText(panel,"Challenge",18,81,250,68,30,TextAnchor.MiddleLeft);
            var toggle=BeatBox(panel,"Challenge",342,81,150,68,BeatCyan);
            var state=BeatText(toggle.transform,"",0,0,150,68,30);
            var normal=Element("Classic",panel);
            var timed=Element("Timed",panel);
            BeatPlace(normal,0,0,510,340);
            BeatPlace(timed,0,0,510,520);
            BeatRange(normal,"Difficulty",172,368,0,2,mode,n=>mode=n);
            Slider bombs=null;
            BeatRange(timed,"Rows",172,368,1,26,setup.rows,n=>{
                setup.rows=n;
                bombs.maxValue=Limit();
            },true);
            bombs=BeatRange(timed,"Mines",258,368,1,Limit(),setup.count,n=>setup.count=n,true);
            BeatRange(timed,"Time",344,368,1,1800,(int)setup.seconds,n=>setup.seconds=n,true,
                n=>$"{n/60:00}:{n%60:00}");
            var footer=Element("Actions",panel);
            BeatPlace(footer,0,0,510,74);
            var start=SetupAction(footer,0,66,32,shadow:true);
            void ShowMode()
            {
                normal.gameObject.SetActive(!challenge);
                timed.gameObject.SetActive(challenge);
                state.text=challenge ? "On" : "Off";
                toggle.color=challenge ? BeatCyan : new Color32(73,86,110,255);
                BeatPlace(panel,0,challenge ? 0 : 86,510,challenge ? 520 : 348);
                footer.anchoredPosition=Vector2.down*(challenge ? 434 : 262);
            }
            ShowMode();
            BeatClick(toggle,()=>{ challenge=!challenge; ShowMode(); });
            BeatClick(start,()=>{
                PlayerPrefs.SetInt("mines.mode",mode);
                PlayerPrefs.SetInt("mines.challenge",challenge ? 1 : 0);
                PlayerPrefs.SetInt("mines.rows",setup.rows);
                PlayerPrefs.SetInt("mines.count",setup.count);
                PlayerPrefs.SetInt("mines.time",(int)setup.seconds);
                PlayerPrefs.Save();
                if(!challenge) BeginLevel(Game.Minesweeper,mode,seedSource.Next());
                else PlayConfiguredLevel(Game.Minesweeper,3,seedSource.Next(),setup);
            });
        }

        private void StartMines()
        {
            mineWidth=level.columns;
            mineHeight=level.rows;
            mineCount=level.count;
            timeLeft=level.seconds;
            int mineBest=PlayerPrefs.GetInt(LevelScoreKey());
            int cells=mineWidth*mineHeight;
            mined=new bool[cells];
            opened=new bool[cells];
            flagged=new bool[cells];
            safeOpened=flagCount=0;
            minesPlaced=false;
            mineHit=-1;
            mineDelay=0;
            minePops=0;
            MineSurface(mineWidth*52,mineHeight*52);
            gameStatusPanel.gameObject.SetActive(false);
            var hud=Element("Mine clock",toolbarCenter);
            hud.anchorMin=hud.anchorMax=hud.pivot=Vector2.one*.5f;
            hud.sizeDelta=new Vector2(312,70);
            BeatPlace(Art(hud,"Pieces/Flag").rectTransform,0,13,43,43);
            mineFlags=BeatText(hud,mineCount.ToString(),43,0,64,70,33,TextAnchor.MiddleLeft);
            mineClock=BeatText(hud,"",108,0,204,43,36);
            BeatText(hud,level.challenge ? "Time left" : "Best "+(mineBest==0 ? "-" : FormatRunTime(mineBest)),108,42,204,28,22);
            mineTiles=new Image[cells];
            for(int i=0;i<cells;i++)
            {
                int cell=i;
                var tile=mineTiles[i]=BeatBox(mineRoot,"Cell "+i,i%mineWidth*52+2,i/mineWidth*52+2,48,48,MineHidden);
                BeatClick(tile,()=>TapMine(cell), clickSound:false).transition=Selectable.Transition.None;
                tile.gameObject.AddComponent<ArcadeSwipe>().Move=(_,x,y)=>{ if(y==1) ToggleMineFlag(cell); };
            }
            UpdateMineClock();
            tick=()=>AdvanceMines(Time.unscaledDeltaTime);
        }

        private void UpdateMineClock()
        {
            mineClock.text=FormatRunTime(level.challenge ? Mathf.Max(0,Mathf.CeilToInt(timeLeft*1000)) : score);
        }

        private void AdvanceMines(float dt)
        {
            if (minePops > 0 && gameplayTime >= minePopAt)
            {
                PlayGameSound("pop", .42f);
                minePops--;
                minePopAt = gameplayTime + .08f;
            }
            if(mineDelay>0)
            {
                mineDelay-=dt;
                if(mineDelay<=0) Finish("Mine hit",revive:ResumeMines);
                return;
            }
            score=Mathf.RoundToInt(gameplayTime*1000);
            if(level.challenge) timeLeft=Mathf.Max(0,timeLeft-dt);
            UpdateMineClock();
            if(level.challenge && timeLeft<=0) Finish("Time up",revive:ResumeMines);
        }

        private void ResumeMines()
        {
            gamePauseButton.interactable=true;
            controls.gameObject.SetActive(false);
            if(level.challenge) timeLeft+=level.seconds*.5f;
            if(mineHit>=0)
            {
                int hit=mineHit;
                mineHit=-1;
                if(flagCount==mineCount) ToggleMineFlag(Enumerable.Range(0,mined.Length).First(i=>flagged[i]&&!mined[i]));
                ToggleMineFlag(hit);
            }
            UpdateMineClock();
        }

        private int NearbyMines(int at) => Adjacent(at,mineWidth,mineHeight,true).Count(i=>mined[i]);

        private void ToggleMineFlag(int cell)
        {
            if(ended || GameplayPaused || mineHit>=0 || opened[cell] || (!flagged[cell] && flagCount>=mineCount)) return;
            flagged[cell]=!flagged[cell];
            PlayGameSound(flagged[cell] ? "slide_up" : "slide_down");
            flagCount+=flagged[cell] ? 1 : -1;
            mineFlags.text=(mineCount-flagCount).ToString();
            var tile=mineTiles[cell];
            for(int i=tile.transform.childCount-1;i>=0;i--)
            {
                var old=tile.transform.GetChild(i).gameObject;
                if(!old.activeSelf) continue;
                old.SetActive(false);
                Destroy(old);
            }
            if(flagged[cell]) BeatPlace(Art(tile.transform,"Pieces/Flag").rectTransform,6,6,36,36);
            tile.color=MineHidden;
        }

        private void TapMine(int cell)
        {
            if(ended || GameplayPaused || mineHit>=0 || opened[cell] || flagged[cell]) return;
            if(!minesPlaced)
            {
                var safe=new HashSet<int>(Adjacent(cell,mineWidth,mineHeight,true)){cell};
                foreach(int at in Order(mined.Length).Where(i=>!safe.Contains(i)).Take(mineCount)) mined[at]=true;
                minesPlaced=true;
            }
            score=Mathf.Max(1,Mathf.RoundToInt(gameplayTime*1000));
            UpdateMineClock();
            PlayGameSound("pop", .55f);
            if(mined[cell])
            {
                minePops=0;
                mineHit=cell;
                mineDelay=.45f;
                var tile=mineTiles[cell];
                tile.color=new Color32(231,76,137,255);
                BeatPlace(Art(tile.transform,"Pieces/Mine").rectTransform,4,4,40,40);
                return;
            }
            // The board opens immediately. Space the sound every second flood wave.
            int wave = 0, leftInWave = 0;
            var open=new Queue<int>();
            open.Enqueue(cell);
            while(open.Count>0)
            {
                if (leftInWave == 0)
                {
                    leftInWave = open.Count;
                    wave++;
                }
                leftInWave--;
                int at=open.Dequeue();
                if(opened[at] || flagged[at] || mined[at]) continue;
                opened[at]=true;
                safeOpened++;
                int count=NearbyMines(at);
                var tile=mineTiles[at];
                tile.color=MineClues[count];
                if(count==0)
                    foreach(int next in Adjacent(at,mineWidth,mineHeight,true)) open.Enqueue(next);
                else BeatText(tile.transform,count.ToString(),0,0,48,48,33);
            }
            if (wave > 1)
            {
                minePops = wave / 2;
                minePopAt = gameplayTime + .04f;
            }
            if(safeOpened==mined.Length-mineCount) Finish("Minefield cleared",won:true);
        }

        private static readonly string[] SlidePatterns = { "", "eternal_light", "heartbreak_energy", "love_and_liberation_anthem" };
        private static readonly Color SlideBlue = new Color32(43,174,192,255);
        private RectTransform[] slideFaces;
        private Vector2[] slideOrigins;
        private float slideProgress, slideFinishAt;
        private int slideBest, slideMeasure;
        private bool slideSolved;
        private SlideSave slideLoad;

        [Serializable]
        private sealed class SlideSave
        {
            public int[] tiles;
            public int moves;
            public float seconds;
        }

        private static string SlideKey(LevelPreset preset) =>
            $"numberSlide.{preset.columns}.{preset.challenge}.{preset.content}";

        private void SaveSlide()
        {
            if (!inGame || current != Game.Klotski || level == null || ended || slideSolved) return;
            var data = new SlideSave { tiles = board, moves = puzzleMoves, seconds = gameplayTime };
            PlayerPrefs.SetString(SlideKey(level),JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private static SlideSave ReadSlide(LevelPreset preset)
        {
            string json = PlayerPrefs.GetString(SlideKey(preset));
            if (string.IsNullOrEmpty(json)) return null;
            SlideSave data;
            try { data = JsonUtility.FromJson<SlideSave>(json); }
            catch (ArgumentException) { return null; }
            int count = preset.columns * preset.rows;
            return data?.tiles?.Length == count && data.moves >= 0 && data.seconds >= 0 &&
                data.tiles.OrderBy(v=>v).SequenceEqual(Enumerable.Range(0,count)) ? data : null;
        }

        private void ShowSlideOptions()
        {
            body.gameObject.SetActive(false);
            var panel = BeatBox(gameViewport,"Number Slide settings",0,0,480,790,DotBackground).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one*.5f;
            panel.anchoredPosition = Vector2.zero;
            slideRoot=panel;
            BeatText(panel,"Number Slide",0,5,480,62,38);
            var setup = levelSets[current][0].Copy();
            setup.columns = setup.rows = Mathf.Clamp(PlayerPrefs.GetInt("slide.size",3),3,9);
            setup.challenge = PlayerPrefs.GetInt("slide.challenge")==1;
            setup.content = SelectedSkin("slide.pattern",SlidePatterns.Length);
            var checks = new Image[SlidePatterns.Length];
            var toggle = BeatBox(panel,"Challenge",306,161,158,66,BeatCyan);
            var mark = Art(toggle.transform,"UI/checkbox_off_l_48");
            BeatPlace(mark.rectTransform,10,15,36,36);
            BeatText(toggle.transform,"On",48,0,100,66,29);
            BeatText(panel,"Challenge",16,158,280,70,29,TextAnchor.MiddleLeft);
            BeatText(panel,"Pattern",16,230,448,52,30,TextAnchor.MiddleLeft);
            var resume = SetupAction(panel,704,66,31,"Continue",paired:true);
            var start = SetupAction(panel,704,66,31,paired:true);
            SlideSave saved = null;
            void Play(bool load)
            {
                PlayerPrefs.SetInt("slide.size",setup.columns);
                PlayerPrefs.SetInt("slide.challenge",setup.challenge ? 1 : 0);
                PlayerPrefs.SetInt("slide.pattern",setup.content);
                slideLoad = load ? saved : null;
                PlayConfiguredLevel(Game.Klotski,setup.challenge ? 1 : 0,seedSource.Next(),setup);
            }
            var load = BeatClick(resume,()=>Play(true));
            BeatClick(start,()=>Play(false));
            void Refresh()
            {
                saved = ReadSlide(setup);
                load.interactable = saved != null;
                toggle.GetComponentInChildren<Text>().text=setup.challenge ? "On" : "Off";
                SetArt(mark,setup.challenge ? "UI/checkbox_on_48" : "UI/checkbox_off_l_48",Color.white);
                for (int i=0;i<checks.Length;i++)
                    SetArt(checks[i],i==setup.content ? "UI/checkbox_on_48" : "UI/checkbox_off_l_48",Color.white);
            }
            BeatRange(panel,"Size",80,340,3,9,setup.columns,n=>{setup.columns=setup.rows=n; Refresh();},numeric:true);
            BeatClick(toggle,()=>{setup.challenge=!setup.challenge; Refresh();});
            for (int i=0;i<checks.Length;i++)
            {
                int option=i;
                var item=BeatBox(panel,"Pattern "+i,34+i%2*212,286+i/2*204,199,195,FreeGrey);
                if (i==0)
                {
                    for(int k=0;k<3;k++)
                    {
                        var tile=BeatBox(item.transform,"Sample",25+k%2*74,25+k/2*74,70,70,SlideBlue);
                        BeatText(tile.transform,(k+1).ToString(),0,0,70,70,35);
                    }
                }
                Image preview=null;
                if (i>0)
                {
                    preview=Art(item.transform,"Beat/"+SlidePatterns[i]);
                    Stretch(preview.rectTransform);
                }
                var badge=BeatBox(item.transform,"Check",151,6,42,42,new Color(0,0,0,.55f));
                checks[i]=Art(badge.transform,"UI/checkbox_off_l_48");
                BeatPlace(checks[i].rectTransform,4,4,34,34);
                SkinChoice(item,preview,option,"Pattern "+option,"slide.pattern",()=>{setup.content=option; Refresh();});
            }
            Refresh();
            FadeIn(panel);
        }

        private void ShuffleSlide(int n)
        {
            board=Enumerable.Range(0,n*n).ToArray();
            // Correct parity by swapping two numbered tiles, leaving the blank in place.
            do
            {
                for(int i=board.Length-1;i>0;i--)
                {
                    int j=random.Next(i+1);
                    (board[i],board[j])=(board[j],board[i]);
                }
                int parity=n%2==0 ? (Array.IndexOf(board,0)/n+1)%2 : 0;
                for(int i=0;i<board.Length;i++)
                    for(int j=0;j<i;j++)
                        if(board[i]!=0 && board[j]>board[i]) parity^=1;
                if(parity!=0)
                {
                    int a=Array.IndexOf(board,1), b=Array.IndexOf(board,2);
                    (board[a],board[b])=(board[b],board[a]);
                }
            } while (SlideComplete());
        }

        private bool SlideComplete()
        {
            for(int i=0;i<board.Length-1;i++) if(board[i]!=i+1) return false;
            return true;
        }

        private const float SlideSpan=576;
        private RectTransform slideRoot;

        private void FitSlide()
        {
            if(slideRoot==null) return;
            var area=gameViewport.rect.size;
            float scale=Mathf.Min(1,Mathf.Min(area.x/slideRoot.sizeDelta.x,area.y/slideRoot.sizeDelta.y));
            if(area.x<=0 || area.y<=0) return;
            slideRoot.localScale=Vector3.one*scale;
            float dy=gameViewport.InverseTransformPoint(page.TransformPoint(page.rect.center)).y;
            slideRoot.anchoredPosition=Vector2.up*Mathf.Clamp(dy,
                -Mathf.Max(0,area.y-slideRoot.sizeDelta.y*scale)*.5f,Mathf.Max(0,area.y-slideRoot.sizeDelta.y*scale)*.5f);
        }

        private Vector2 SlidePos(int index)
        {
            int n=level.columns;
            return new Vector2(index%n,-(index/n))*(SlideSpan/n);
        }

        private void StartKlotski()
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            gameStatusPanel.gameObject.SetActive(false);
            status=BeatText(toolbarCenter,"",5,0,286,45,39,TextAnchor.MiddleLeft);
            statusDetail=BeatText(toolbarCenter,"",6,43,300,30,23,TextAnchor.MiddleLeft);
            int n=level.columns;
            slideSolved=false;
            slideProgress=1;
            slideMeasure=-1;
            slideBest=PlayerPrefs.GetInt(LevelScoreKey());
            puzzleMoves=slideLoad?.moves ?? 0;
            gameplayTime=slideLoad?.seconds ?? 0;
            if(slideLoad==null) ShuffleSlide(n);
            else board=slideLoad.tiles;
            slideLoad=null;
            slideRoot=Element("Number Slide",gameViewport);
            slideRoot.anchorMin=slideRoot.anchorMax=slideRoot.pivot=Vector2.one*.5f;
            slideRoot.sizeDelta=Vector2.one*SlideSpan;
            slideFaces=new RectTransform[board.Length];
            slideOrigins=new Vector2[board.Length];
            float stride=SlideSpan/n, side=stride*.96f;
            Texture picture=level.content==0 ? null : LoadArt("Beat/"+SlidePatterns[level.content]).texture;
            if(picture!=null)
            {
                var reference=Element("Target",toolbarCenter);
                BeatPlace(reference,268,0,70,70);
                reference.gameObject.AddComponent<RawImage>().texture=picture;
            }
            for(int i=0;i<board.Length;i++)
            {
                int value=board[i];
                if(value==0) continue;
                var pos=SlidePos(i);
                var face=BeatBox(slideRoot,"Tile "+value,pos.x,-pos.y,side,side,SlideBlue);
                slideFaces[value]=face.rectTransform;
                face.rectTransform.anchoredPosition+=new Vector2(1,-1)*stride*.02f;
                face.pixelsPerUnitMultiplier=.46f*n/3;
                if(picture==null)
                {
                    if(!level.challenge)
                    {
                        var icon=Art(face.transform,"Pieces/Slide"+((value-1)%6));
                        Stretch(icon.rectTransform);
                        icon.color=new Color(1,1,1,.17f);
                    }
                    BeatText(face.transform,value.ToString(),0,0,side,side,Mathf.RoundToInt(side*.40f));
                }
                else
                {
                    var piece=Element("Fragment",face.transform);
                    Stretch(piece);
                    var raw=piece.gameObject.AddComponent<RawImage>();
                    raw.texture=picture;
                    raw.uvRect=new Rect((value-1)%n/(float)n,1-((value-1)/n+1)/(float)n,1f/n,1f/n);
                }
            }
            // Hit areas stay fixed while tile faces move. A second tap can redirect the animation.
            for(int i=0;i<board.Length;i++)
            {
                int cell=i;
                var pos=SlidePos(i);
                var hit=BeatBox(slideRoot,"Cell "+i,pos.x,-pos.y,stride,stride,Color.clear);
                hit.sprite=null;
                BeatClick(hit,()=>SlideNumber(cell), clickSound:false);
            }
            slideRoot.gameObject.AddComponent<ArcadeSwipe>().Move=(pointer,dx,dy)=>{
                if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(slideRoot,pointer.pressPosition,pointer.pressEventCamera,out var p)) return;
                int col=Mathf.FloorToInt((p.x+SlideSpan/2)/stride), row=Mathf.FloorToInt((SlideSpan/2-p.y)/stride);
                int hole=Array.IndexOf(board,0);
                if((hole%n-col)*dx+(hole/n-row)*dy>0) SlideNumber(row*n+col);
            };
            tick=TickSlide;
            UpdateSlideStatus();
            SaveSlide();
        }

        private void SlideNumber(int cell)
        {
            if(ended || slideSolved || GameplayPaused || cell<0 || cell>=board.Length || board[cell]==0) return;
            int hole=Array.IndexOf(board,0), n=level.columns;
            if(hole/n!=cell/n && hole%n!=cell%n) return;
            PlayGameSound("click", .35f);
            int step=Math.Sign(cell-hole)*(hole/n==cell/n ? 1 : n);
            for(int i=1;i<slideFaces.Length;i++) slideOrigins[i]=slideFaces[i].anchoredPosition;
            for(int i=hole;i!=cell;i+=step) board[i]=board[i+step];
            board[cell]=0;
            puzzleMoves++;
            slideProgress=0;
            UpdateSlideStatus();
            slideSolved=SlideComplete();
            if(slideSolved) slideFinishAt=gameplayTime+.42f;
        }

        private void TickSlide()
        {
            if(!slideSolved)
            {
                ReadDirections((x,y)=>{
                    int cell=Neighbor(Array.IndexOf(board,0),level.columns,level.rows,-x,-y);
                    if(cell>=0) SlideNumber(cell);
                });
                UpdateSlideStatus();
            }
            if(slideProgress<1)
            {
                slideProgress=Mathf.Min(1,slideProgress+Time.unscaledDeltaTime/.13f);
                float t=Mathf.SmoothStep(0,1,slideProgress);
                var inset=new Vector2(1,-1)*(.02f*SlideSpan/level.columns);
                for(int i=0;i<board.Length;i++)
                {
                    int value=board[i];
                    if(value!=0) slideFaces[value].anchoredPosition=Vector2.Lerp(slideOrigins[value],SlidePos(i)+inset,t);
                }
            }
            if(slideSolved && gameplayTime>=slideFinishAt && slideProgress>=1)
            {
                PlayerPrefs.DeleteKey(SlideKey(level));
                score=level.challenge ? puzzleMoves : Mathf.Max(1,slideMeasure);
                Finish("Solved · "+SlideMetric(score),true);
                PlayerPrefs.Save();
            }
        }

        private string SlideMetric(int value) => level.challenge ? value+" moves" :
            $"{value/60000:00}:{value/1000%60:00}.{value%1000:000}";

        private void UpdateSlideStatus()
        {
            if(level.challenge && status.text.Length>0 && slideMeasure==puzzleMoves) return;
            slideMeasure=level.challenge ? puzzleMoves : Mathf.RoundToInt(gameplayTime*1000);
            SetGameStatus(level.challenge ? puzzleMoves.ToString() : SlideMetric(slideMeasure),
                "Best "+(slideBest>0 ? SlideMetric(slideBest) : "—"));
        }

        [Serializable] private class ShelfSave
        {
            public int[] front,back;
            public int combo;
            public float remaining,chain;
        }

        private int shelfCount,shelfCombo,shelfSelection;
        private int[] shelfFront,shelfBack;
        private Image[] shelfFaces,shelfShadows,shelfSlots;
        private Image shelfTime,shelfChain,shelfDrop;
        private Text shelfLabel;
        private RectTransform shelfPreview,shelfMeters;
        private float shelfDeadline,shelfComboUntil;
        private int draggingShelf,shelfPointer,shelfTarget;
        private const float ShelfPitch=228, ShelfRow=124, ShelfStep=72;
        private const float ShelfSeconds=30, ShelfComboSeconds=3;
        private static readonly Color ShelfInterior=new Color32(17,18,22,255);
        private static readonly Color ShelfFrame=new Color32(51,53,60,255);
        private static readonly Color[] ShelfColors={
            new Color32(255,100,164,255),new Color32(255,162,64,255),new Color32(248,227,57,255),
            new Color32(44,214,232,255),new Color32(102,225,150,255),new Color32(106,161,255,255),
            new Color32(243,132,238,255),new Color32(180,144,255,255),new Color32(93,196,255,255),
            new Color32(40,143,244,255),new Color32(170,225,104,255),new Color32(48,190,205,255),
            new Color32(255,112,110,255),new Color32(255,193,62,255),new Color32(89,226,191,255),
            new Color32(252,126,70,255)
        };

        private static Vector2 ShelfCenter(int i,int rows) =>
            new((i/3%3-1)*ShelfPitch+(i%3-1)*ShelfStep,((rows-1)*.5f-i/9)*ShelfRow);
        private Vector2 ShelfPosition(int i) => ShelfCenter(i,level.rows)+Vector2.down*12;

        private static string ShelfScoreKey(int index) => "score.Storage.rules2.level."+index;

        private void SetShelfHeader(int index,int points,bool preview)
        {
            Size(gameStatusPanel,-1,150);
            var layout=gameStatusPanel.GetComponent<VerticalLayoutGroup>();
            layout.padding=new RectOffset(0,0,36,0);
            layout.spacing=5;
            Size(status.rectTransform,-1,66);
            Size(statusDetail.rectTransform,-1,36);
            status.fontStyle=FontStyle.Normal;
            status.fontSize=status.resizeTextMaxSize=56;
            status.color=statusDetail.color=preview ? new Color32(92,94,103,255) : new Color32(238,240,244,255);
            SetGameStatus(points.ToString(),"Best "+PlayerPrefs.GetInt(ShelfScoreKey(index)));
        }

        private void ShelfItem(Image img,int item,bool behind)
        {
            img.enabled=item>=0;
            if(item<0) return;
            Color tint=ShelfColors[item];
            if(behind) tint=Color.Lerp(ShelfInterior,tint,.29f);
            SetArt(img,"Pieces/Animals/"+item,tint);
        }

        private void BuildShelves(RectTransform board,int rows,int[] front,int[] back,bool preview)
        {
            Image Box(string name,Vector2 p,float w,float h,Color color)
            {
                var img=BeatBox(board,name,0,0,w,h,color);
                var rect=img.rectTransform;
                rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
                rect.anchoredPosition=p;
                return img;
            }
            for(int i=0;i<front.Length;i+=3)
                Box("Shelf",ShelfCenter(i+1,rows),224,120,ShelfFrame);
            if(!preview)
            {
                shelfDrop=Box("Drop target",Vector2.zero,71,111,IceBlue);
                shelfDrop.enabled=false;
            }
            for(int i=0;i<front.Length;i++)
            {
                var pos=ShelfCenter(i,rows);
                var slot=Box("Slot",pos,64,104,ShelfInterior);
                var behind=Box("Behind",pos+Vector2.up*16,58,58,Color.white);
                var face=Box("Item",pos+Vector2.down*12,61,61,Color.white);
                behind.type=face.type=Image.Type.Simple;
                ShelfItem(behind,back[i],true);
                ShelfItem(face,front[i],false);
                if(preview) continue;
                shelfSlots[i]=slot;
                shelfShadows[i]=behind;
                shelfFaces[i]=face;
            }
        }

        private static ShelfSave ReadShelfPreview(BoardRound saved,LevelPreset preset)
        {
            if(saved.preset.rows!=preset.rows || saved.preset.count!=preset.count) return null;
            ShelfSave data;
            try { data=JsonUtility.FromJson<ShelfSave>(saved.payload); }
            catch(ArgumentException) { return null; }
            int slots=preset.rows*9;
            if(data?.front?.Length!=slots || data.back?.Length!=slots) return null;
            return data.front.Concat(data.back).All(i=>i>=-1 && i<preset.count) ? data : null;
        }

        private void ShowShelfPreview(int index,ShelfSave saved=null,int points=0)
        {
            var preset=levelSets[Game.Storage][index];
            SetShelfHeader(index,points,true);
            if(shelfPreview && shelfPreview.parent==gameViewport)
            {
                shelfPreview.gameObject.SetActive(false);
                Destroy(shelfPreview.gameObject);
            }
            shelfPreview=Element("Shelf preview",gameViewport);
            shelfPreview.SetAsFirstSibling();
            shelfPreview.sizeDelta=new Vector2(ShelfPitch*3,preset.rows*ShelfRow);
            // A sample layout must never consume the next deal or overwrite a saved round.
            if(saved==null)
            {
                var sample=new System.Random(719);
                saved=new ShelfSave {front=new int[preset.rows*9],back=new int[preset.rows*9]};
                for(int i=0;i<saved.front.Length;i++)
                {
                    saved.front[i]=i%3==i/3%3 ? -1 : sample.Next(preset.count);
                    saved.back[i]=sample.Next(4)==0 ? -1 : sample.Next(preset.count);
                }
            }
            BuildShelves(shelfPreview,preset.rows,saved.front,saved.back,true);
            var shade=BeatBox(shelfPreview,"Shade",0,0,0,0,new Color32(0,0,0,163));
            Stretch(shade.rectTransform);
        }

        private void BuildShelfMeters()
        {
            shelfMeters=Element("Shelf timers",gameViewport);
            shelfMeters.anchorMin=Vector2.zero;
            shelfMeters.anchorMax=Vector2.right;
            shelfMeters.pivot=new Vector2(.5f,0);
            shelfMeters.sizeDelta=new Vector2(-12,120);
            shelfMeters.anchoredPosition=Vector2.up*4;
            Image Bar(string name,float y)
            {
                var bar=BeatBox(shelfMeters,name,0,0,0,36,IceBlue);
                var rect=bar.rectTransform;
                rect.anchorMin=Vector2.zero;
                rect.anchorMax=Vector2.right;
                rect.pivot=Vector2.zero;
                rect.anchoredPosition=Vector2.up*y;
                return bar;
            }
            shelfTime=Bar("Time remaining",0);
            shelfChain=Bar("Combo time",36);
            shelfLabel=BeatText(shelfMeters,"",12,-10,200,56,46,TextAnchor.MiddleLeft);
            shelfLabel.fontStyle=FontStyle.Bold;
        }

        private static void SetShelfBar(Image bar,float ratio)
        {
            ratio=Mathf.Clamp01(ratio);
            bar.rectTransform.anchorMax=new Vector2(ratio,0);
            bar.color=ratio>.5f ? Color.Lerp(SunYellow,IceBlue,ratio*2-1) : Color.Lerp(NeonPink,SunYellow,ratio*2);
            bar.enabled=ratio>0;
        }

        private void StartStorage()
        {
            shelfCount=level.rows*3;
            shelfSelection=draggingShelf=shelfTarget=-1;
            ArcadeBoard(ShelfPitch*3,level.rows*ShelfRow);
            BuildShelfMeters();
            shelfFront=new int[shelfCount*3];
            shelfBack=new int[shelfCount*3];
            shelfFaces=new Image[shelfFront.Length];
            shelfShadows=new Image[shelfFront.Length];
            shelfSlots=new Image[shelfFront.Length];
            shelfCombo=0;
            shelfDeadline=gameplayTime+ShelfSeconds;
            shelfComboUntil=0;
            // Two items per shelf, dealt in triples. Start with at least one legal match.
            var deal=Order(level.count).Take(shelfCount*2/3).SelectMany(i=>Enumerable.Repeat(i,3)).ToArray();
            Shuffle(deal);
            for(int i=0;i<shelfCount;i++)
            {
                int blank=random.Next(3), next=i*2;
                for(int j=0;j<3;j++) shelfFront[i*3+j]=j==blank ? -1 : deal[next++];
                StockShelf(i);
            }
            if(restoringBoard!=null)
            {
                var data=JsonUtility.FromJson<ShelfSave>(restoringBoard.payload);
                score=restoringBoard.score;
                shelfFront=data.front; shelfBack=data.back;
                shelfCombo=data.combo;
                shelfDeadline=gameplayTime+data.remaining;
                shelfComboUntil=gameplayTime+data.chain;
            }
            BuildShelves(actionField,level.rows,shelfFront,shelfBack,false);
            captureBoard=()=>JsonUtility.ToJson(new ShelfSave { front=shelfFront,back=shelfBack,combo=shelfCombo,
                remaining=shelfDeadline-gameplayTime,chain=shelfComboUntil-gameplayTime });
            SetShelfHeader(levelIndex,score,false);
            shelfLabel.text="×"+shelfCombo;
            BindPlayInput(actionField,p=>{
                if(draggingShelf>=0) return;
                int i=ShelfSlot(BoardPoint(p));
                if(i<0) return;
                if(shelfFront[i]<0) { MoveShelf(shelfSelection,i); return; }
                shelfPointer=playInput.PointerId;
                draggingShelf=shelfSelection=i;
                PaintStorage();
                shelfFaces[i].transform.SetAsLastSibling();
            },p=>{
                if(draggingShelf<0 || playInput.PointerId!=shelfPointer) return;
                var point=BoardPoint(p);
                shelfFaces[draggingShelf].rectTransform.anchoredPosition=point;
                int slot=ShelfSlot(point);
                HighlightShelf(slot>=0 && shelfFront[slot]<0 ? slot : -1);
            },p=>{
                if(draggingShelf<0 || playInput.PointerId!=shelfPointer) return;
                int from=draggingShelf;
                draggingShelf=-1;
                HighlightShelf(-1);
                MoveShelf(from,ShelfSlot(BoardPoint(p)));
            });
            tick=TickShelf;
            TickShelf();
        }

        private void HighlightShelf(int slot)
        {
            if(shelfTarget==slot) return;
            if(shelfTarget>=0) shelfSlots[shelfTarget].color=ShelfInterior;
            shelfTarget=slot;
            shelfDrop.enabled=slot>=0;
            if(slot<0) return;
            shelfDrop.rectTransform.anchoredPosition=ShelfCenter(slot,level.rows);
            shelfSlots[slot].color=new Color32(15,64,81,255);
        }

        private int ShelfSlot(Vector2 point)
        {
            for(int i=0;i<shelfFront.Length;i++)
            {
                Vector2 delta=point-ShelfCenter(i,level.rows);
                if(Mathf.Abs(delta.x)<=ShelfStep*.5f && Mathf.Abs(delta.y)<=60) return i;
            }
            return -1;
        }

        private void StockShelf(int shelf)
        {
            int blank=random.Next(4);
            for(int i=0;i<3;i++)
            {
                int n=shelf*3+i;
                shelfBack[n]=i==blank ? -1 : random.Next(level.count);
                if(i==2 && shelfBack[n]==shelfBack[n-1] && shelfBack[n]==shelfBack[n-2])
                    shelfBack[n]=(shelfBack[n]+1)%level.count;
            }
        }

        private void MoveShelf(int from,int to)
        {
            if(ended) return;
            if(from<0 || to<0 || shelfFront[from]<0 || shelfFront[to]>=0) { PaintStorage(); return; }
            shelfSelection=-1;
            shelfFront[to]=shelfFront[from];
            shelfFront[from]=-1;
            int start=to/3*3;
            if(shelfFront[start]==shelfFront[to] && shelfFront[start+1]==shelfFront[to] && shelfFront[start+2]==shelfFront[to])
            {
                shelfCombo=gameplayTime<shelfComboUntil ? shelfCombo+1 : 1;
                score+=3*shelfCombo;
                shelfComboUntil=gameplayTime+ShelfComboSeconds;
                shelfLabel.text="×"+shelfCombo;
                PlayScaleFeedback(shelfLabel.rectTransform,1.18f,.18f);
                shelfDeadline=gameplayTime+ShelfSeconds;
                for(int n=start;n<start+3;n++)
                {
                    ShelfBurst(ShelfPosition(n),ShelfColors[shelfFront[n]]);
                    shelfFront[n]=-1;
                }
                PlayGameSound("pop");
                PromoteShelf(start);
            }
            PromoteShelf(from/3*3);
            PaintStorage();
            if(Array.IndexOf(shelfFront,-1)<0) Finish("Shelves full");
        }

        private void ShelfBurst(Vector2 origin,Color tint)
        {
            for(int i=0;i<8;i++)
            {
                float size=5+i%4;
                var dot=Shape("Match",tint,size,size,origin.x,origin.y,"UI/circle_96");
                var velocity=Around(45*i,130+43*(i%3));
                StartCoroutine(SparkFlight(dot,origin,velocity,.72f,625));
            }
        }

        private void PromoteShelf(int i)
        {
            if(shelfFront[i]>=0 || shelfFront[i+1]>=0 || shelfFront[i+2]>=0) return;
            Array.Copy(shelfBack,i,shelfFront,i,3);
            StockShelf(i/3);
            for(int j=i;j<i+3;j++) PlayScaleFeedback(shelfFaces[j].rectTransform,.6f,.22f);
        }

        private void PaintStorage()
        {
            for(int i=0;i<shelfFront.Length;i++)
            {
                ShelfItem(shelfShadows[i],shelfBack[i],true);
                ShelfItem(shelfFaces[i],shelfFront[i],false);
                bool selected=i==shelfSelection;
                shelfSlots[i].color=selected ? new Color32(32,61,76,255) : ShelfInterior;
                shelfFaces[i].rectTransform.anchoredPosition=ShelfPosition(i)+Vector2.up*(selected?12:0);
            }
            BoardScore();
            TickShelf();
        }

        private void TickShelf()
        {
            bool expired=gameplayTime>=shelfDeadline;
            if(draggingShelf>=0 && (expired || !playInput.IsHeld(shelfPointer)))
            {
                shelfFaces[draggingShelf].rectTransform.anchoredPosition=ShelfPosition(draggingShelf);
                shelfSlots[draggingShelf].color=ShelfInterior;
                HighlightShelf(-1);
                draggingShelf=shelfSelection=-1;
            }
            float chain=Mathf.Clamp01((shelfComboUntil-gameplayTime)/ShelfComboSeconds);
            SetShelfBar(shelfChain,chain);
            shelfLabel.enabled=chain>0;
            SetShelfBar(shelfTime,(shelfDeadline-gameplayTime)/ShelfSeconds);
            if(expired) Finish("Time up",revive:()=>{
                shelfMeters.gameObject.SetActive(true);
                shelfDeadline=gameplayTime+ShelfSeconds;
                draggingShelf=shelfSelection=-1;
                PaintStorage();
            });
        }
    }
}
