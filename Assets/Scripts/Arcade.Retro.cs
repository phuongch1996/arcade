using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int retroWidth, retroHeight;
        private float retroClock;
        private bool retroRunning;

        private static readonly Color PongPink = new Color32(232,100,158,255);
        private static readonly Color PongGold = new Color32(255,205,16,255);
        private static readonly Color PongAqua = new Color32(43,174,192,255);
        private const float PongHeight=640, PongHalf=52, PongRadius=17, PongEdge=13;
        private float pongWidth, pongPlayer, pongCpu;
        private Vector2 pongBall, pongVelocity;
        private int pongLeftPoints, pongRightPoints;
        private RectTransform pongCourt, pongMenu, pongLeft, pongRight, pongGraphic;
        private Text pongLeftText, pongRightText;
        private bool PongHumanRight => !level.local && level.second;

        private void BuildPongCourt(bool preview)
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            if(!preview) gameStatusPanel.gameObject.SetActive(false);
            pongCourt=Element("Court",gameViewport);
            pongCourt.anchorMin=pongCourt.anchorMax=pongCourt.pivot=Vector2.one*.5f;
            pongMenu=null;
            pongWidth=1440;
            pongLeft=BeatBox(pongCourt,"Pink paddle",0,0,26,2*PongHalf,PongPink).rectTransform;
            pongRight=BeatBox(pongCourt,"Yellow paddle",0,0,26,2*PongHalf,PongGold).rectTransform;
            var ball=Art(pongCourt,"UI/circle_96");
            ball.color=PongAqua;
            pongGraphic=ball.rectTransform;
            var bar=Element("Score",gameToolbar);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            bar.anchorMin=bar.anchorMax=bar.pivot=Vector2.one*.5f;
            bar.sizeDelta=new Vector2(448,40);
            Text ScoreHalf(bool right)
            {
                var half=BeatBox(bar,right?"Yellow":"Pink",right?224:0,0,224,40,right?PongGold:PongPink);
                var number=BeatText(half.transform,"0",0,0,224,40,30);
                if(right) number.color=Color.black;
                return number;
            }
            pongLeftText=ScoreHalf(false);
            pongRightText=ScoreHalf(true);
            pongLeftPoints=pongRightPoints=0;
            pongPlayer=pongCpu=PongHeight/2;
            pongBall=new Vector2(pongWidth/2,PongHeight/2);
            retroRunning=false;
            if(preview)
            {
                pongCourt.gameObject.AddComponent<CanvasGroup>().alpha=.48f;
                bar.gameObject.AddComponent<CanvasGroup>().alpha=.48f;
            }
            FitPong();
        }

        private void ShowPongOptions()
        {
            BuildPongCourt(true);
            int mode=Mathf.Clamp(PlayerPrefs.GetInt("pong.mode",1),0,2);
            bool second=PlayerPrefs.GetInt("pong.yellow")==1;
            pongMenu=Element("Paddle Duel",gameViewport);
            pongMenu.anchorMin=pongMenu.anchorMax=pongMenu.pivot=Vector2.one*.5f;
            pongMenu.sizeDelta=new Vector2(620,774);
            DotTile(pongMenu.gameObject.AddComponent<Image>(),DotBackground,.7f);
            BeatText(pongMenu,"Paddle Duel",0,0,620,70,40);
            var blue=new Color32(20,87,139,255);
            var cpu=BeatBox(pongMenu,"CPU game",16,72,588,414,blue).rectTransform;
            var local=BeatBox(pongMenu,"Local game",16,502,588,256,blue).rectTransform;
            foreach(var panel in new[]{cpu,local})
            {
                bool solo=panel==cpu;
                BeatText(panel,solo?"Vs CPU":"Two players",0,0,588,62,36);
                BeatPlace(Art(panel,solo?"UI/bot_96":"UI/human_96").rectTransform,251,65,86,86);
                var start=SetupAction(panel,solo?332:174,64,34,solo?"Start CPU":"Start local",shadow:true);
                BeatClick(start,()=>{
                    PlayerPrefs.SetInt("pong.mode",mode);
                    PlayerPrefs.SetInt("pong.yellow",second?1:0);
                    PlayerPrefs.Save();
                    int index=solo?mode:0;
                    var preset=levelSets[Game.Pong][index].Copy();
                    preset.local=!solo;
                    preset.second=solo && second;
                    if(!solo) preset.record=".local";
                    PlayConfiguredLevel(Game.Pong,index,seedSource.Next(),preset);
                });
            }
            var slider=BeatRange(cpu,"Difficulty",164,448,0,2,mode,n=>mode=n);
            var fill=BeatBox(slider.transform,"Fill",0,0,0,68,PongAqua).rectTransform;
            fill.SetAsFirstSibling();
            void Fill(float n)=>fill.sizeDelta=new Vector2(n*224,68);
            slider.onValueChanged.AddListener(Fill);
            Fill(mode);
            BeatText(cpu,"Color",16,248,200,64,30,TextAnchor.MiddleLeft);
            var pink=BeatBox(cpu,"Pink side",436,248,64,64,PongPink);
            var yellow=BeatBox(cpu,"Yellow side",508,248,64,64,PongGold);
            var check=Art(cpu,"UI/tick_48");
            void Pick(bool right)
            {
                second=right;
                BeatPlace(check.rectTransform,right?518:446,258,44,44);
            }
            BeatClick(pink,()=>Pick(false));
            BeatClick(yellow,()=>Pick(true));
            Pick(second);
        }

        private void FitPong()
        {
            if(!pongCourt || pongCourt.parent!=gameViewport) return;
            var area=gameViewport.rect.size;
            if(area.x<=0 || area.y<=0) return;
            float scale=area.y/PongHeight;
            float width=area.x/scale;
            pongBall.x*=width/pongWidth;
            pongWidth=width;
            pongCourt.sizeDelta=new Vector2(width,PongHeight);
            pongCourt.localScale=Vector3.one*scale;
            if(pongMenu) pongMenu.localScale=Vector3.one*Mathf.Min(area.x/640,area.y/790);
            DrawPong();
        }

        private void StartPong()
        {
            BuildPongCourt(false);
            var input=pongCourt.gameObject.AddComponent<Image>();
            input.color=Color.clear;
            var triggers=pongCourt.gameObject.AddComponent<EventTrigger>();
            void Bind(EventTriggerType type)
            {
                var entry=new EventTrigger.Entry{eventID=type};
                entry.callback.AddListener(e=>{
                    var data=(PointerEventData)e;
                    if(data.button!=PointerEventData.InputButton.Left || ended || GameplayPaused) return;
                    if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(pongCourt,data.position,data.pressEventCamera,out var point)) return;
                    // Keep each drag bound to its original side in a two-player rally.
                    float startX=point.x;
                    if(type==EventTriggerType.Drag && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        pongCourt,data.pressPosition,data.pressEventCamera,out var start)) startX=start.x;
                    bool right=startX>0;
                    if(!level.local && right!=PongHumanRight) return;
                    SetPongPaddle(right,PongHeight/2-point.y);
                    if(type==EventTriggerType.PointerDown) ServePong();
                });
                triggers.triggers.Add(entry);
            }
            Bind(EventTriggerType.PointerDown);
            Bind(EventTriggerType.Drag);
            tick=TickPong;
        }

        private void SetPongPaddle(bool right,float y)
        {
            y=Mathf.Clamp(y,PongHalf,PongHeight-PongHalf);
            if(right) pongCpu=y;
            else pongPlayer=y;
        }

        private void ServePong()
        {
            if(retroRunning) return;
            float angle=Mathf.Lerp(.25f,.78f,(float)random.NextDouble());
            pongVelocity=new Vector2((random.Next(2)==0?-1:1)*Mathf.Cos(angle),
                (random.Next(2)==0?-1:1)*Mathf.Sin(angle))*590;
            retroRunning=true;
        }

        private void TickPong()
        {
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            void Keys(bool right,KeyCode up,KeyCode down)
            {
                if(Input.GetKeyDown(up)||Input.GetKeyDown(down)) ServePong();
                int direction=(Input.GetKey(down)?1:0)-(Input.GetKey(up)?1:0);
                if(direction!=0) SetPongPaddle(right,(right?pongCpu:pongPlayer)+direction*dt*620);
            }
            Keys(PongHumanRight,KeyCode.UpArrow,KeyCode.DownArrow);
            if(level.local) Keys(true,KeyCode.W,KeyCode.S);
            if(Input.GetKeyDown(KeyCode.Space)) ServePong();
            AdvancePong(dt);
        }

        private void AdvancePong(float dt)
        {
            // Small physics steps keep edge hits stable even when a frame is slow.
            while(retroRunning && dt>0 && !ended)
            {
                float step=Mathf.Min(dt,1f/120);
                dt-=step;
                if(!level.local)
                {
                    bool right=!PongHumanRight;
                    float weight=1-Mathf.Pow(1-level.speed,step*60);
                    SetPongPaddle(right,Mathf.Lerp(right?pongCpu:pongPlayer,pongBall.y,weight));
                }
                float oldX=pongBall.x;
                pongBall+=pongVelocity*step;
                if(pongBall.y<PongRadius || pongBall.y>PongHeight-PongRadius)
                {
                    float y=pongBall.y<PongRadius?PongRadius:PongHeight-PongRadius;
                    pongBall.y=2*y-pongBall.y;
                    pongVelocity.y=-pongVelocity.y;
                    PongImpact(PongAqua);
                }
                bool toRight=pongVelocity.x>0;
                float face=(toRight ? .9f : .1f)*pongWidth+(toRight?-1:1)*(PongEdge+PongRadius);
                float paddle=toRight?pongCpu:pongPlayer;
                if((toRight?oldX<face && pongBall.x>=face:oldX>face && pongBall.x<=face)
                    && Mathf.Abs(pongBall.y-paddle)<=PongHalf+PongRadius*.75f)
                {
                    pongBall.x=2*face-pongBall.x;
                    float offset=Mathf.Clamp((pongBall.y-paddle)/PongHalf,-1,1);
                    float angle=offset*1.04f;
                    float speed=Mathf.Min(1190,pongVelocity.magnitude*1.075f);
                    pongVelocity=new Vector2((toRight?-1:1)*Mathf.Cos(angle),Mathf.Sin(angle))*speed;
                    PongImpact(toRight?PongGold:PongPink);
                }
                if(pongBall.x<-PongRadius || pongBall.x>pongWidth+PongRadius) PongPoint(pongBall.x>0);
            }
        }

        private void PongImpact(Color tint)
        {
            PlayGameSound("pop",.55f);
            StartCoroutine(PongSparks(pongBall,tint));
        }

        private System.Collections.IEnumerator PongSparks(Vector2 origin,Color tint)
        {
            var dots=new Image[9];
            for(int i=0;i<dots.Length;i++) dots[i]=Art(pongCourt,"UI/circle_96");
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.25f)
            {
                for(int i=0;i<dots.Length;i++)
                {
                    float a=i*2.4f,r=(14+44*t)*(1-i*.045f),d=(12-i%3*2)*(1-t);
                    BeatPlace(dots[i].rectTransform,origin.x+Mathf.Cos(a)*r-d/2,origin.y+Mathf.Sin(a)*r-d/2,d,d);
                    dots[i].color=tint;
                }
                yield return null;
            }
            foreach(var dot in dots) Destroy(dot.gameObject);
        }

        private void PongPoint(bool left)
        {
            retroRunning=false;
            PlayGameSound("pop", .55f);
            if(left) pongLeftPoints++; else pongRightPoints++;
            pongLeftText.text=pongLeftPoints.ToString();
            pongRightText.text=pongRightPoints.ToString();
            pongBall=new Vector2(pongWidth/2,PongHeight/2);
            if(!level.local) SetPongPaddle(!PongHumanRight,PongHeight/2);
            if(Mathf.Max(pongLeftPoints,pongRightPoints)<level.goal) return;
            score=level.local?level.goal:PongHumanRight?pongRightPoints:pongLeftPoints;
            bool won=level.local || score==level.goal;
            string winner=level.local?(left?"Pink wins":"Yellow wins"):(won?"You win":"CPU wins");
            Finish(winner,won);
        }

        private void DrawPong()
        {
            BeatPlace(pongLeft,pongWidth*.1f-PongEdge,pongPlayer-PongHalf,26,2*PongHalf);
            BeatPlace(pongRight,pongWidth*.9f-PongEdge,pongCpu-PongHalf,26,2*PongHalf);
            BeatPlace(pongGraphic,pongBall.x-PongRadius,pongBall.y-PongRadius,2*PongRadius,2*PongRadius);
        }

        private static readonly Vector2Int[][] Tetrominos =
        {
            new[] { new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(2,0) },
            new[] { new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(0,1), new Vector2Int(1,1) },
            new[] { new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(0,1) },
            new[] { new Vector2Int(-1,1), new Vector2Int(0,1), new Vector2Int(0,0), new Vector2Int(1,0) },
            new[] { new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(0,1), new Vector2Int(1,1) },
            new[] { new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(1,1) },
            new[] { new Vector2Int(-1,1), new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0) }
        };
        private readonly Queue<int> tetrisBag = new();
        private Vector2Int[] fallingShape;
        private int tetrisPiece, tetrisX, tetrisY, tetrisLines;

        [Serializable] private class BlocksSave
        {
            public int[] cells,bag;
            public Vector2Int[] piece;
            public int id,x,y,lines;
            public float clock;
            public bool guide;
        }

        private Image[] blockCells,blockPreview,blockGhost;
        private bool tetrisTouch,tetrisSoftDrop,blockGuide;
        private Vector2 blockPress;
        private int blockShift;
        private const int BlockSize=49;

        private void StartTetris()
        {
            ArcadeBoard(650,1112);
            retroWidth=level.columns;
            retroHeight=level.rows;
            retroRunning=true;
            blockGuide=PlayerPrefs.GetInt("arcade.options.Tetris.guide",1)!=0;
            blockCells=new Image[220];
            blockGhost=new Image[4];
            blockPreview=new Image[12];
            for(int i=0;i<220;i++)
                blockCells[i]=BeatBox(actionField,"Block",17+i%10*BlockSize,19+i/10*BlockSize,46,46,Color.clear);
            for(int i=0;i<4;i++)
            {
                var edge=blockGhost[i]=BeatBox(actionField,"Landing",0,0,46,46,Color.white);
                BeatBox(edge.transform,"Inset",3,3,40,40,new Color32(37,37,42,255));
            }
            for(int i=0;i<12;i++) blockPreview[i]=BeatBox(actionField,"Upcoming",0,0,28,28,IceBlue);
            AddUndoRow(row:AddHudActionRow(alignLeft:true));
            tetrisBag.Clear();
            tetrisTouch=tetrisSoftDrop=false;
            if(restoringBoard==null)
            {
                board=new int[200];
                tetrisLines=0;
                NextTetrisPiece();
            }
            else
            {
                var data=JsonUtility.FromJson<BlocksSave>(restoringBoard.payload);
                board=data.cells; fallingShape=data.piece;
                tetrisX=data.x; tetrisY=data.y; tetrisPiece=data.id;
                retroClock=data.clock; tetrisLines=data.lines;
                blockGuide=data.guide;
                score=restoringBoard.score;
                foreach(int p in data.bag) tetrisBag.Enqueue(p);
            }
            captureBoard=()=>JsonUtility.ToJson(new BlocksSave { cells=board,bag=tetrisBag.ToArray(),piece=fallingShape,
                x=tetrisX,y=tetrisY,id=tetrisPiece,lines=tetrisLines,clock=retroClock,guide=blockGuide });
            BindPlayInput(actionField,p=>{
                tetrisTouch=true;
                tetrisSoftDrop=false;
                blockShift=0;
                blockPress=BoardPoint(p);
            },p=>DragBlocks(BoardPoint(p),false),p=>DragBlocks(BoardPoint(p),true));
            DrawTetris();
            tick=()=>{
                ReadDirections((x,y)=>{ if(y==-1) RotateTetris(); else MoveTetris(x,y); });
                if(Input.GetKeyDown(KeyCode.Space)) DropTetris();
                AdvanceBlocks(Time.unscaledDeltaTime);
            };
        }

        private void AdvanceBlocks(float dt)
        {
            float interval=level.endless?level.speed:Mathf.Max(.055f,level.speed*Mathf.Pow(.8f,score/1000));
            if(tetrisSoftDrop) interval=Mathf.Min(.055f,interval);
            retroClock+=dt;
            while(!ended && retroClock>=interval)
            {
                retroClock-=interval;
                MoveTetris(0,1);
            }
        }

        private void DragBlocks(Vector2 p,bool release)
        {
            if(!tetrisTouch || ended) return;
            Vector2 delta=(p-blockPress)/BlockSize;
            int shift=Mathf.Clamp(Mathf.RoundToInt(delta.x),-10,10);
            while(blockShift!=shift)
            {
                int step=Math.Sign(shift-blockShift);
                MoveTetris(step,0);
                blockShift+=step;
            }
            tetrisSoftDrop=delta.y<-.8f;
            if(!release) return;
            tetrisTouch=false;
            if(tetrisSoftDrop) DropTetris();
            else if(shift==0) RotateTetris();
            tetrisSoftDrop=false;
        }

        private void NextTetrisPiece()
        {
            tetrisTouch=tetrisSoftDrop=false;
            retroClock=0;
            if(tetrisBag.Count<4)
                foreach(int value in Order(Tetrominos.Length)) tetrisBag.Enqueue(value);
            tetrisPiece=tetrisBag.Dequeue();
            fallingShape=(Vector2Int[])Tetrominos[tetrisPiece].Clone();
            tetrisX=4;
            tetrisY=-2;
        }

        private bool FitsTetris(Vector2Int[] shape, int x, int y)
        {
            foreach (Vector2Int part in shape)
            {
                int cx = x + part.x, cy = y + part.y;
                if (cx < 0 || cx >= retroWidth || cy >= retroHeight || cy >= 0 && board[cy * retroWidth + cx] != 0)
                    return false;
            }
            return true;
        }

        private void MoveTetris(int dx, int dy)
        {
            if (ended) return;
            retroRunning = true;
            PlayGameSound(dy == 0 ? "click" : "pop", .4f);
            if (FitsTetris(fallingShape, tetrisX + dx, tetrisY + dy)) { tetrisX += dx; tetrisY += dy; }
            else if (dy == 1)
            {
                RememberTetrisPiece();
                LockTetris();
            }
            DrawTetris();
        }

        private void RotateTetris()
        {
            if (ended) return;
            retroRunning = true;
            PlayGameSound("click", .45f);
            if (tetrisPiece == 1) return;
            var rotated = fallingShape.Select(p => new Vector2Int(-p.y, p.x)).ToArray();
            foreach (int offset in new[] { 0, -1, 1, -2, 2 })
            {
                int kick=Mathf.Max(tetrisY,-2-rotated.Min(p=>p.y));
                if (!FitsTetris(rotated, tetrisX + offset, kick)) continue;
                tetrisY=kick;
                fallingShape = rotated;
                tetrisX += offset;
                DrawTetris();
                return;
            }
        }

        private void DropTetris()
        {
            if (ended) return;
            retroRunning = true;
            RememberTetrisPiece();
            PlayGameSound("pop", .55f);
            while (FitsTetris(fallingShape, tetrisX, tetrisY + 1)) tetrisY++;
            LockTetris();
            DrawTetris();
        }

        private void RememberTetrisPiece()
        {
            var previous = (int[])board.Clone();
            var shape = (Vector2Int[])fallingShape.Clone();
            var bag = tetrisBag.ToArray();
            int x = tetrisX, y = tetrisY, piece = tetrisPiece, points = score, lines = tetrisLines;
            RememberMove(() =>
            {
                board = previous;
                fallingShape = shape;
                tetrisBag.Clear();
                foreach (int next in bag) tetrisBag.Enqueue(next);
                (tetrisX, tetrisY, tetrisPiece, score, tetrisLines) = (x, y, piece, points, lines);
                tetrisTouch=tetrisSoftDrop=false;
                retroClock = 0;
                DrawTetris();
            });
        }

        private void ReviveTetris()
        {
            Array.Clear(board, 0, retroWidth * 5);
            tetrisTouch=tetrisSoftDrop=false;
            tetrisX = 4;
            tetrisY = -2;
            fallingShape = (Vector2Int[])Tetrominos[tetrisPiece].Clone();
            retroClock = 0;
            DrawTetris();
        }

        private void LockTetris()
        {
            if (fallingShape.Any(p => p.y + tetrisY < 0))
            {
                Finish($"Stack reached the top. {tetrisLines} lines", revive: ReviveTetris);
                return;
            }
            foreach (var p in fallingShape) board[(tetrisY + p.y) * retroWidth + tetrisX + p.x] = tetrisPiece + 1;
            int write = retroHeight - 1, cleared = 0;
            for (int read = retroHeight - 1; read >= 0; read--)
            {
                bool full = true;
                for (int x = 0; x < retroWidth; x++) full &= board[read * retroWidth + x] != 0;
                if (full) { StartCoroutine(FlashBlockRow(read)); cleared++; continue; }
                if (write != read) Array.Copy(board, read * retroWidth, board, write * retroWidth, retroWidth);
                write--;
            }
            if (write >= 0) Array.Clear(board, 0, (write + 1) * retroWidth);
            if (cleared > 0) PlayGameSound("shatter");
            tetrisLines += cleared;
            score += 5 * cleared * (cleared + 1);
            NextTetrisPiece();
        }

        private void DrawTetris()
        {
            if(ended) return;
            BoardScore();
            int landing=tetrisY;
            while(FitsTetris(fallingShape,tetrisX,landing+1)) landing++;
            for(int i=0;i<blockCells.Length;i++)
            {
                int id=i<20 ? 0 : board[i-20];
                blockCells[i].color=id==0 ? (i<20 ? Color.clear : new Color32(37,37,42,255)) : GameColors[id-1];
            }
            for(int j=0;j<4;j++)
            {
                var p=fallingShape[j];
                int x=p.x+tetrisX,y=p.y+tetrisY;
                if(y>=-2) blockCells[(y+2)*10+x].color=GameColors[tetrisPiece];
                var ghost=blockGhost[j];
                ghost.gameObject.SetActive(blockGuide && landing>tetrisY && landing+p.y>=0 &&
                    !fallingShape.Any(q=>q.x==p.x && q.y+tetrisY==landing+p.y));
                BeatPlace(ghost.rectTransform,17+x*BlockSize,19+(landing+2+p.y)*BlockSize,46,46);
            }
            int slot=0;
            foreach(int next in tetrisBag)
            {
                var shape=Tetrominos[next];
                float center=(shape.Min(p=>p.x)+shape.Max(p=>p.x))*.5f;
                for(int i=0;i<4;i++)
                {
                    var preview=blockPreview[slot*4+i];
                    preview.color=GameColors[next];
                    BeatPlace(preview.rectTransform,565+(shape[i].x-center)*30,117+slot*97+shape[i].y*30,28,28);
                }
                if(++slot>=3) break;
            }
        }

        private System.Collections.IEnumerator FlashBlockRow(int row)
        {
            var flash=BeatBox(actionField,"Line clear",16,19+(row+2)*BlockSize,490,46,Color.white);
            float start=gameplayTime;
            while(flash && gameplayTime-start<.25f)
            {
                float t=(gameplayTime-start)*4;
                flash.color=new Color(1,1,1,1-t);
                yield return null;
            }
            if(flash) Destroy(flash.gameObject);
        }

        private sealed class SpringColumn
        {
            public float Left, Width;
            public RectTransform Body;
            public float Right => Left + Width;
        }

        private const float SpringUnits = 42f, SpringSpan = 720f / SpringUnits;
        private const float SpringOrigin = SpringSpan * .25f, SpringFloor = .129f;
        private const float SpringHalfFoot = 18f / SpringUnits, SpringMaxJump = 10.5f;
        private static readonly Color SpringBlue = new Color32(28, 66, 245, 255);
        private readonly List<SpringColumn> springColumns = new();
        private SpringColumn springCurrent;
        private float bounceCharge, bounceTime, bounceDistance, bounceLandedAt, bounceStartTime;
        private float springScroll, springScrollDistance;
        private bool bounceHeld, bounceAirborne, springFalling;
        private RectTransform springPower, springBody;

        private RectTransform SpringShape(string name, Color color)
        {
            var rect = Element(name, actionField);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadArt("UI/Tile");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private void StartBounce()
        {
            actionField = Element("Spring playfield", page);
            actionField.SetAsFirstSibling();
            actionField.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(actionField);
            // This playfield bypasses the page layout, including its reserved bottom strip.
            actionField.offsetMin = Vector2.up * page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            actionField.gameObject.AddComponent<RectMask2D>();
            actionField.gameObject.AddComponent<Image>().color = Color.clear;
            springColumns.Clear();
            springScroll = springScrollDistance = 0;
            bounceCharge = bounceTime = bounceDistance = bounceLandedAt = 0;
            bounceHeld = bounceAirborne = springFalling = false;
            springCurrent = CreateSpringColumn();
            springCurrent.Width = 3.4f;
            springCurrent.Left = SpringOrigin - springCurrent.Width * .5f;
            springColumns.Add(springCurrent);
            while (springColumns[^1].Left < SpringSpan + SpringMaxJump) AppendSpringColumn(CreateSpringColumn());
            springBody = SpringShape("Jumper", new Color32(255,30,15,255));
            springBody.sizeDelta = new Vector2(0,64);
            springBody.pivot = new Vector2(.5f,0);
            var jumper = springBody.GetComponent<Image>();
            jumper.type = Image.Type.Simple;
            SetArt(jumper,"Pocket/Jump",Color.white,false);
            var gauge = SpringShape("Power track",SpringBlue);
            gauge.anchorMin = new Vector2(.9f,.345f);
            gauge.anchorMax = new Vector2(.955f,.655f);
            gauge.sizeDelta = Vector2.zero;
            springPower = SpringShape("Power",Gold);
            springPower.SetParent(gauge,false);
            springPower.anchorMin = Vector2.zero;
            springPower.anchorMax = Vector2.right;
            springPower.sizeDelta = Vector2.zero;
            status.fontStyle = FontStyle.Normal;
            gameStatusPanel.GetComponent<VerticalLayoutGroup>().padding.top = 42;
            Size(gameStatusPanel, -1, 134);
            RefreshSpringScore();
            var triggers = actionField.gameObject.AddComponent<EventTrigger>();
            actionField.GetComponent<Image>().raycastTarget = true;
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => ChargeBounce());
            triggers.triggers.Add(down);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => LaunchBounce());
            triggers.triggers.Add(up);
            RefreshSpringScore();
            DrawBounce();
            tick = TickBounce;
        }

        private SpringColumn CreateSpringColumn()
        {
            var pillar = SpringShape("Pillar",SpringBlue);
            pillar.SetAsFirstSibling();
            return new SpringColumn { Body = pillar };
        }

        private void AppendSpringColumn(SpringColumn column)
        {
            var previous = springColumns[^1];
            float distance = Mathf.Lerp(level.initial, level.goal, (float)random.NextDouble()) / SpringUnits;
            column.Width = Mathf.Lerp(level.columns, level.rows, (float)random.NextDouble()) / SpringUnits;
            column.Left = Mathf.Max(previous.Right + .95f, previous.Left + previous.Width * .5f + distance - .25f);
            springColumns.Add(column);
        }

        private void RefreshSpringScore() =>
            SetGameStatus(score.ToString(), $"Best {PlayerPrefs.GetInt(LevelScoreKey())}");

        private void ChargeBounce()
        {
            if (ended || GameplayPaused || bounceAirborne || springFalling || bounceHeld) return;
            bounceCharge = 0;
            bounceStartTime = gameplayTime;
            bounceHeld = true;
        }

        private void LaunchBounce()
        {
            if (ended || !bounceHeld || bounceAirborne) return;
            bounceHeld = false;
            bounceAirborne = true;
            PlayGameSound("pop", .45f);
            bounceTime = 0;
            bounceDistance = bounceCharge * SpringMaxJump;
            springPower.anchorMax = Vector2.right;
        }

        private void TickBounce()
        {
            if (Input.GetKeyDown(KeyCode.Space)) ChargeBounce();
            if (Input.GetKeyUp(KeyCode.Space)) LaunchBounce();
            AdvanceBounce(Time.unscaledDeltaTime);
        }

        private void AdvanceBounce(float delta)
        {
            if (springFalling)
            {
                const float fallDuration = .36f;
                bounceTime += delta;
                float t = Mathf.Clamp01(bounceTime / fallDuration);
                float depth = actionField.rect.height * SpringFloor + springBody.rect.height;
                springBody.anchoredPosition = Vector2.down * (depth * t * (.55f + .45f * t));
                if (bounceTime < fallDuration + .1f) return;
                springFalling = false;
                Finish($"Missed the platform. Score {score}", revive: () =>
                {
                    bounceLandedAt = gameplayTime;
                    DrawBounce();
                });
                return;
            }
            if (bounceHeld)
            {
                bounceCharge = Mathf.PingPong((gameplayTime - bounceStartTime) / level.seconds, 1);
                springPower.anchorMax = new Vector2(1, bounceCharge);
            }
            if (!bounceAirborne && springScroll <= 0) return;
            springScroll = Mathf.Max(0, springScroll - delta / .36f);
            if (bounceAirborne) bounceTime += delta / .85f;
            DrawBounce();
            if (!bounceAirborne || bounceTime < 1) return;
            bounceAirborne = false;
            float end = SpringOrigin + bounceDistance;
            // Any overlap between the feet and a pillar supports the jumper.
            var landed = springColumns.Find(c => end + SpringHalfFoot >= c.Left && end - SpringHalfFoot <= c.Right);
            if (landed == null)
            {
                // Keep the last jump position over the gap while falling below the ledge.
                springFalling = true;
                bounceTime = 0;
                return;
            }

            PlayGameSound("pop", .55f);
            float delay = bounceStartTime - bounceLandedAt;
            int quickBonus = delay < .5f ? Mathf.FloorToInt((.5f - delay) * 20) + 1 : 0;
            if (landed != springCurrent)
                score += 10 + quickBonus + Mathf.FloorToInt(bounceDistance * SpringUnits / 10);
            bounceLandedAt = gameplayTime;
            springCurrent = landed;
            foreach (var column in springColumns) column.Left -= bounceDistance;
            springScrollDistance = bounceDistance;
            springScroll = 1;
            // Only recycle pillars that were fully outside the viewport before scrolling.
            while (springColumns[0].Right + bounceDistance < -.5f)
            {
                var old = springColumns[0];
                springColumns.RemoveAt(0);
                AppendSpringColumn(old);
            }
            while (springColumns[^1].Left < SpringSpan + SpringMaxJump) AppendSpringColumn(CreateSpringColumn());
            RefreshSpringScore();
            DrawBounce();
        }

        private void DrawBounce()
        {
            float offset = springScrollDistance * Mathf.SmoothStep(0, 1, springScroll);
            foreach (var column in springColumns)
            {
                column.Body.anchorMin = new Vector2((column.Left + offset) / SpringSpan, 0);
                column.Body.anchorMax = new Vector2((column.Right + offset) / SpringSpan, SpringFloor);
                column.Body.sizeDelta = Vector2.zero;
                column.Body.anchoredPosition = Vector2.zero;
            }
            float t = bounceAirborne ? Mathf.Clamp01(bounceTime) : 0;
            float x = (SpringOrigin + offset + t * bounceDistance) / SpringSpan;
            float y = SpringFloor + 4 * t * (1 - t) * (.07f + .35f * bounceCharge);
            springBody.anchorMin = new Vector2(x - SpringHalfFoot / SpringSpan, y);
            springBody.anchorMax = new Vector2(x + SpringHalfFoot / SpringSpan, y);
            springBody.anchoredPosition = Vector2.zero;
        }

        private readonly List<int> stairs = new();
        private RectTransform[] stairViews;
        private RectTransform stairPlayer;

        private readonly Queue<int> pendingSteps=new();
        private readonly List<int> climbedSteps=new();
        private Image stepTimer;
        private int jumpSide;
        private float jumpAge;
        private bool fallingStep;
        private float StepLimit => level.endless ? level.seconds : Mathf.Max(.1f,level.seconds*Mathf.Pow(.99f,score));

        private void StartStepUp()
        {
            ArcadeBoard(690,996);
            actionField.gameObject.AddComponent<RectMask2D>();
            stairs.Clear();
            pendingSteps.Clear();
            climbedSteps.Clear();
            retroRunning=fallingStep=false;
            jumpAge=jumpSide=0;
            for(int i=0;i<36;i++) stairs.Add(random.Next(2)==0?-1:1);
            stairViews=new RectTransform[stairs.Count+12];
            for(int i=0;i<stairViews.Length;i++)
                stairViews[i]=BoardBox("Step",OceanBlue,62,24,0,0).rectTransform;
            stairPlayer=BoardBox("Climber",NeonPink,42,76,0,0).rectTransform;
            BeatBox(stairPlayer,"Eye",27,16,9,12,Color.white);
            stepTimer=RoundTimer();
            stepTimer.transform.parent.gameObject.SetActive(false);
            timeLeft=StepLimit;
            BindPlayInput(FullTapArea(),p=>Climb(BoardPoint(p).x<0?-1:1));
            BoardScore();
            DrawStairs();
            tick=()=>{
                ReadDirections((x,_)=>{ if(x!=0) Climb(x); });
                AdvanceSteps(Time.unscaledDeltaTime);
            };
        }

        private void Climb(int side)
        {
            if(ended || fallingStep) return;
            retroRunning=true;
            stepTimer.transform.parent.gameObject.SetActive(true);
            pendingSteps.Enqueue(side);
            if(jumpSide==0) BeginStep();
        }

        private void BeginStep()
        {
            jumpAge=0;
            jumpSide=pendingSteps.Count>0 ? pendingSteps.Dequeue() : 0;
            fallingStep=jumpSide!=0 && jumpSide!=stairs[0];
            if(jumpSide!=0) PlayGameSound("pop");
        }

        private void AdvanceSteps(float dt)
        {
            if(!retroRunning || ended) return;
            while(dt>0)
            {
                if(fallingStep)
                {
                    jumpAge+=dt;
                    DrawStairs();
                    if(jumpAge>=.62f) Finish("Missed step",revive:ResetClimber);
                    return;
                }
                float elapsed=jumpSide==0 ? dt : Mathf.Min(dt,.135f-jumpAge);
                timeLeft-=elapsed;
                dt-=elapsed;
                if(jumpSide==0)
                {
                    if(timeLeft<=0) { fallingStep=true; jumpAge=0; }
                    break;
                }
                jumpAge+=elapsed;
                if(jumpAge<.135f) break;
                climbedSteps.Insert(0,stairs[0]);
                if(climbedSteps.Count>11) climbedSteps.RemoveAt(11);
                stairs.RemoveAt(0);
                stairs.Add(random.Next(2)==0?-1:1);
                score++;
                timeLeft=StepLimit;
                BoardScore();
                BeginStep();
            }
            DrawStairs();
        }

        private void ResetClimber()
        {
            pendingSteps.Clear();
            BeginStep();
            timeLeft=StepLimit;
            retroRunning=false;
            stepTimer.transform.parent.gameObject.SetActive(false);
            DrawStairs();
        }

        private void DrawStairs()
        {
            float t=Mathf.Clamp01(jumpAge/.135f);
            Vector2 shift=fallingStep ? Vector2.zero : new Vector2(-jumpSide*62*t,-24*t);
            var origin=new Vector2(0,-280);
            float x=0;
            bool visible=true;
            for(int i=0;i<=stairs.Count;i++)
            {
                if(i>0) x+=stairs[i-1]*62;
                visible &= Mathf.Abs(x+shift.x)<366;
                if(stairViews[i].gameObject.activeSelf!=visible) stairViews[i].gameObject.SetActive(visible);
                stairViews[i].anchoredPosition=origin+shift+new Vector2(x,24*i);
            }
            x=0;
            for(int i=0;i<11;i++)
            {
                var r=stairViews[stairs.Count+1+i];
                r.gameObject.SetActive(i<climbedSteps.Count);
                if(i>=climbedSteps.Count) continue;
                x-=climbedSteps[i]*62;
                r.anchoredPosition=origin+shift+new Vector2(x,-24*(i+1));
            }
            if(jumpSide!=0) stairPlayer.localScale=new Vector3(jumpSide,1,1);
            stairPlayer.anchoredPosition=origin+new Vector2(fallingStep?jumpSide*t*62:0,
                50+Mathf.Sin(t*Mathf.PI)*29-(fallingStep?1050*jumpAge*jumpAge:0));
            SetTimer(stepTimer,timeLeft/StepLimit);
        }
    }
}
