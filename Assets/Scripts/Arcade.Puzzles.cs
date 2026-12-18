using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int mineWidth, mineHeight, mineCount;
        private CellView[] mineTiles;
        private bool[] mined, opened, flagged;
        private bool minesPlaced, flagMode;
        private int safeOpened, flagCount;
        private CellView mineMode;
        private RectTransform puzzleBoard;
        private int puzzleMoves;


        private void StartMines()
        {
            mineWidth = level.columns;
            mineHeight = level.rows;
            mineCount = level.count;
            timeLeft = level.seconds;
            int cells = mineWidth * mineHeight;
            mined = new bool[cells];
            opened = new bool[cells];
            flagged = new bool[cells];
            safeOpened = flagCount = 0;
            minesPlaced = flagMode = false;
            mineTiles = MakeCells(body, mineWidth, mineHeight, Mathf.Min(45, 770f / mineHeight - 4), 4, TapMine,
                mineHeight > 18 ? 19 : 23);
            for (int i = 0; i < mineTiles.Length; i++)
            {
                int cell = i;
                mineTiles[i].Button.gameObject.AddComponent<ArcadeSwipe>().Move = (_, x, y) =>
                {
                    if (y != 1 || GameplayPaused) return;
                    bool previous = flagMode;
                    flagMode = true;
                    TapMine(cell);
                    flagMode = previous;
                };
            }
            var row = Row(controls, 65);
            var button = Button(row, "Mode: Reveal", () =>
            {
                if (ended) return;
                flagMode = !flagMode;
                mineMode.Text.text = flagMode ? "Mode: Flag" : "Mode: Reveal";
                FitActionButton(mineMode.Text, scale: BottomActionScale);
                SetButtonIcon(mineMode.Button, flagMode ? "Pieces/Flag" : "UI/binocular_48");
            }, Tile, 25, icon: "UI/binocular_48");
            mineMode = new CellView { Button = button, Text = button.GetComponentInChildren<UnityEngine.UI.Text>() };
            PaintMines(false);
            if (level.seconds > 0)
                tick = () =>
                {
                    timeLeft -= Time.unscaledDeltaTime;
                    if (timeLeft <= 0) Finish("Time up", revive: () =>
                    {
                        timeLeft = level.seconds * .5f;
                        UpdateMineStatus();
                    });
                    else UpdateMineStatus();
                };
        }

        private int NearbyMines(int at) => Adjacent(at, mineWidth, mineHeight, true).Count(i => mined[i]);

        private void TapMine(int cell)
        {
            if (ended || opened[cell]) return;
            if (flagMode)
            {
                if (!flagged[cell] && flagCount >= mineCount) return;
                flagged[cell] = !flagged[cell];
                flagCount += flagged[cell] ? 1 : -1;
                PaintMines(false);
                return;
            }
            if (flagged[cell]) return;
            if (!minesPlaced)
            {
                var safe = new HashSet<int>(Adjacent(cell, mineWidth, mineHeight, true)) { cell };
                foreach (int at in Order(mined.Length).Where(i => !safe.Contains(i)).Take(mineCount)) mined[at] = true;
                minesPlaced = true;
            }
            if (mined[cell])
            {
                PlayGameSound("shatter");
                PaintMines(true);
                Finish("Mine hit", revive: () =>
                {
                    if (level.seconds > 0) timeLeft += level.seconds * .5f;
                    if (flagCount == mineCount)
                    {
                        int wrong = Array.FindIndex(flagged, (mark) => mark);
                        for (int i = 0; i < flagged.Length; i++)
                            if (flagged[i] && !mined[i]) { wrong = i; break; }
                        flagged[wrong] = false;
                        flagCount--;
                    }
                    flagged[cell] = true;
                    flagCount++;
                    PaintMines(false);
                });
                return;
            }
            RevealMineRegion(cell);
            score = safeOpened;
            PaintMines(false);
            if (safeOpened == mined.Length - mineCount) Finish("Minefield cleared", won: true);
        }

        private void RevealMineRegion(int cell)
        {
            var open = new Queue<int>();
            open.Enqueue(cell);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                if (opened[at] || flagged[at] || mined[at]) continue;
                opened[at] = true;
                safeOpened++;
                if (NearbyMines(at) == 0)
                    foreach (int next in Adjacent(at, mineWidth, mineHeight, true)) open.Enqueue(next);
            }
        }

        private void PaintMines(bool reveal)
        {
            UpdateMineStatus();
            for (int i = 0; i < mineTiles.Length; i++)
            {
                if (reveal && mined[i]) Paint(mineTiles[i], Coral, "", true);
                else if (opened[i])
                {
                    int count = NearbyMines(i);
                    Paint(mineTiles[i], Background, count == 0 ? "" : count.ToString());
                }
                else Paint(mineTiles[i], flagged[i] ? Gold : Tile, "", flagged[i]);
                PaintIcon(mineTiles[i], reveal && mined[i] ? "Pieces/Mine" : flagged[i] ? "Pieces/Flag" : null, Background);
            }
        }

        private void UpdateMineStatus()
        {
            string timer = level.seconds > 0 ? $"   ·   {Mathf.CeilToInt(timeLeft)}s" : "";
            SetGameStatus($"Safe cells {safeOpened}/{mineTiles.Length - mineCount}", $"Flags {flagCount}/{mineCount}{timer}");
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
            setup.content = Mathf.Clamp(PlayerPrefs.GetInt("slide.pattern"),0,SlidePatterns.Length-1);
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
                else Stretch(Art(item.transform,"Beat/"+SlidePatterns[i]).rectTransform);
                var badge=BeatBox(item.transform,"Check",151,6,42,42,new Color(0,0,0,.55f));
                checks[i]=Art(badge.transform,"UI/checkbox_off_l_48");
                BeatPlace(checks[i].rectTransform,4,4,34,34);
                BeatClick(item,()=>{setup.content=option; Refresh();});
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
                BeatClick(hit,()=>SlideNumber(cell));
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

        private int tubeCapacity;
        private List<int>[] tubes;
        private int selectedTube;
        private int[] liquidUndo;

        private void StartLiquid() => BeginLiquid();

        private void BeginLiquid()
        {
            Clear(body);
            Clear(controls);
            puzzleMoves = 0;
            selectedTube = -1;
            liquidUndo = null;
            int colors = level.columns - 2;
            tubeCapacity = level.rows;
            tubes = Enumerable.Range(0, colors + 2).Select(i =>
                i < colors ? Enumerable.Repeat(i, tubeCapacity).ToList() : new List<int>()).ToArray();
            for (int step = 0; step < level.count; step++)
            {
                var moves = new List<(int a, int b, int count)>();
                for (int a = 0; a < tubes.Length; a++)
                {
                    int run = TopRun(tubes[a]);
                    if (run < 2) continue;
                    for (int b = 0; b < tubes.Length; b++)
                    {
                        if (a == b || tubes[b].Count == tubeCapacity ||
                            (tubes[b].Count > 0 && tubes[b][^1] == tubes[a][^1])) continue;
                        int max = Math.Min(tubeCapacity - tubes[b].Count, run - 1);
                        for (int count = 1; count <= max; count++) moves.Add((a,b,count));
                    }
                }
                if (moves.Count == 0) break;
                var move = moves[random.Next(moves.Count)];
                Pour(move.a, move.b, move.count);
                if (step >= colors * 2 && tubes.Count(t => t.Distinct().Count() > 1) >= colors - 1) break;
            }
            puzzleBoard = Stack(body, new RectOffset(9, 9, 9, 9), 12);
            var panel = puzzleBoard.gameObject.AddComponent<Image>();
            StyleFrame(panel, Color.Lerp(ShellBackdrop, GameTheme, .39f));
            panel.raycastTarget = false;
            DrawLiquid();
            Button(Row(controls, 62), "Undo last pour", () =>
            {
                if (liquidUndo == null || ended) return;
                Pour(liquidUndo[1], liquidUndo[0], liquidUndo[2]);
                liquidUndo = null;
                puzzleMoves--;
                selectedTube = -1;
                DrawLiquid();
            }, Panel, 22, icon: "UI/undo_48");
        }

        private static int TopRun(List<int> tube)
        {
            if (tube.Count == 0) return 0;
            int i = tube.Count - 1;
            while (i > 0 && tube[i - 1] == tube[^1]) i--;
            return tube.Count - i;
        }

        private void Pour(int origin, int destination, int amount)
        {
            for (int i = 0; i < amount; i++)
            {
                tubes[destination].Add(tubes[origin][^1]);
                tubes[origin].RemoveAt(tubes[origin].Count - 1);
            }
        }

        private void TapTube(int index)
        {
            if (ended || tubes.All(t => t.Count == 0 || TopRun(t) == tubeCapacity)) return;
            if (selectedTube == index) { selectedTube = -1; DrawLiquid(); return; }
            if (selectedTube < 0)
            {
                if (tubes[index].Count > 0) { selectedTube = index; DrawLiquid(); }
                return;
            }
            int from = selectedTube;
            var target = tubes[index];
            if (target.Count == tubeCapacity || (target.Count > 0 && target[^1] != tubes[from][^1]))
            {
                if (target.Count > 0) selectedTube = index;
                DrawLiquid();
                SetGameStatus("Pour into an empty tube or onto the same color");
                return;
            }
            int amount = Math.Min(TopRun(tubes[from]), tubeCapacity - target.Count);
            Pour(from, index, amount);
            liquidUndo = new[] { from, index, amount };
            selectedTube = -1;
            puzzleMoves++;
            PlayGameSound("fill");
            DrawLiquid();
            if (!tubes.All(t => t.Count == 0 || TopRun(t) == tubeCapacity)) return;
            score = Mathf.Max(1, 1000 - puzzleMoves);
            Finish($"All tubes sorted in {puzzleMoves} pours", won: true);
        }

        private void DrawLiquid()
        {
            Clear(puzzleBoard);
            SetGameStatus($"{level.label}", $"Pours {puzzleMoves}");
            const int tubesPerRow = 5;
            int bandHeight = tubeCapacity > 4 ? 26 : 36;
            for (int start = 0; start < tubes.Length; start += tubesPerRow)
            {
                var row = Row(puzzleBoard, tubeCapacity * (bandHeight + 3) + 18);
                for (int i = start; i < Math.Min(start + tubesPerRow, tubes.Length); i++)
                {
                    int tube = i;
                    var key = Button(row, "", () => TapTube(tube), i == selectedTube ? Gold : Panel,
                        kind: ButtonKind.Tile);
                    var stack = Stack(key.transform, new RectOffset(12, 12, 9, 9), 3);
                    for (int level = tubeCapacity - 1; level >= 0; level--)
                    {
                        var band = Element("Liquid level", stack);
                        Size(band, -1, bandHeight);
                        var image = band.gameObject.AddComponent<UnityEngine.UI.Image>();
                        image.raycastTarget = false;
                        SetArt(image, "Pieces/ColorBar", level < tubes[i].Count ? LiquidColor(tubes[i][level]) : Tile, false);
                    }
                }
            }
        }

        private static Color LiquidColor(int id) =>
            Color.HSVToRGB(Mathf.Repeat(.09f + id * .618034f, 1), id % 2 == 0 ? .72f : .51f, id % 3 == 0 ? .81f : .99f);

        private List<int>[] shelfFront, shelfBack;
        private CellView[] shelfTiles;
        private int shelfSelection;
        private int shelfCount, shelfSets, shelfCombo;
        private float shelfDeadline, shelfComboUntil;

        private void TickShelf()
        {
            if (gameplayTime >= shelfDeadline)
            {
                Finish($"Time up. Score {score}", revive: () => { shelfDeadline = gameplayTime + 30; });
                return;
            }
            if (gameplayTime >= shelfComboUntil) shelfCombo = 0;
            SetGameStatus($"Score {score}", $"{shelfDeadline-gameplayTime:0.0}s   x{Mathf.Max(1,shelfCombo)}");
        }

        private void StartStorage()
        {
            shelfSelection = -1;
            shelfCount = level.rows;
            shelfSets = shelfCombo = 0;
            shelfDeadline = gameplayTime + 30;
            shelfComboUntil = 0;
            tick = TickShelf;
            shelfFront = Enumerable.Range(0, shelfCount).Select(_ => new List<int>()).ToArray();
            shelfBack = Enumerable.Range(0, shelfCount).Select(_ => new List<int>()).ToArray();
            int[] colors = Order(level.count);
            // A cycle of misplaced items can be undone using the last shelf as a buffer.
            for (int i = 0; i < shelfCount - 1; i++)
            {
                int own = colors[i];
                int misplaced = colors[(i + 1) % (shelfCount - 1)];
                shelfFront[i].AddRange(new[] { own, own, misplaced });
                Shuffle(shelfFront[i]);
            }
            // A second mixed layer requires sorting too. Keep a free buffer shelf.
            for (int i = 0; i < shelfCount - 1; i++)
            {
                int offset = shelfCount - 1;
                int own = colors[offset + i];
                int other = colors[offset + (i + 1) % offset];
                shelfBack[i].AddRange(new[] { own, own, other });
                Shuffle(shelfBack[i]);
            }
            shelfTiles = new CellView[shelfCount * 3];
            var shelves = Stack(body, new RectOffset(9, 9, 9, 9), 9);
            var panel = shelves.gameObject.AddComponent<Image>();
            StyleFrame(panel, Color.Lerp(ShellBackdrop, GameTheme, .39f));
            panel.raycastTarget = false;
            for (int shelf = 0; shelf < shelfCount; shelf++)
            {
                int group = shelf;
                var line = Row(shelves, 83);
                for (int i = 0; i < 3; i++)
                {
                    int at = group * 3 + i;
                    var button = Button(line, " ", () => TapShelf(at), Tile, 28, ButtonKind.Tile);
                    shelfTiles[at] = new CellView { Button = button, Text = button.GetComponentInChildren<UnityEngine.UI.Text>() };
                }
            }
            PaintStorage();
        }

        private void TapShelf(int at)
        {
            if (ended) return;
            int index = at / 3, slot = at % 3;
            if (slot < shelfFront[index].Count)
            {
                shelfSelection = shelfSelection == at ? -1 : at;
                PaintStorage();
                return;
            }
            if (shelfSelection < 0) return;
            int source = shelfSelection / 3;
            if (source == index) { shelfSelection = -1; PaintStorage(); return; }
            var previousFront = shelfFront.Select(shelf => new List<int>(shelf)).ToArray();
            var previousBack = shelfBack.Select(shelf => new List<int>(shelf)).ToArray();
            int previousScore = score, previousSets = shelfSets;
            int product = shelfFront[source][shelfSelection % 3];
            shelfFront[source].RemoveAt(shelfSelection % 3);
            shelfFront[index].Add(product);
            shelfSelection = -1;
            CollectShelf(index);
            if (shelfFront[source].Count == 0) RefillShelf(source);
            if (shelfFront.All(f => f.Count == 0))
                for (int shelf = 0; shelf < shelfCount; shelf++) RefillShelf(shelf);
            PaintStorage();
            if (shelfFront.All(f => f.Count == 0) && shelfBack.All(f => f.Count == 0)) Finish("Shelves cleared", won: true);
            else if (shelfFront.All(f => f.Count == 3)) Finish("No free shelf slots", revive: () =>
            {
                shelfFront = previousFront;
                shelfBack = previousBack;
                score = previousScore;
                shelfSets = previousSets;
                shelfCombo = 0;
                shelfDeadline = gameplayTime + 30;
                PaintStorage();
            });
        }

        private void CollectShelf(int shelf)
        {
            while (shelfFront[shelf].Count == 3 && shelfFront[shelf].All(p => p == shelfFront[shelf][0]))
            {
                shelfCombo = gameplayTime < shelfComboUntil ? shelfCombo + 1 : 1;
                shelfSets++;
                score += 3 * shelfCombo;
                shelfComboUntil = gameplayTime + Mathf.Max(2, 5 - .2f * shelfCombo);
                shelfDeadline = gameplayTime + Mathf.Max(5, 30 - .01f * score);
                shelfFront[shelf].Clear();
                RefillShelf(shelf);
            }
        }

        private void RefillShelf(int shelf)
        {
            shelfFront[shelf].AddRange(shelfBack[shelf]);
            shelfBack[shelf].Clear();
            CollectShelf(shelf);
        }

        private void PaintStorage()
        {
            TickShelf();
            for (int i = 0; i < shelfTiles.Length; i++)
            {
                var shelf = shelfFront[i / 3];
                int slot = i % 3;
                if (slot >= shelf.Count) Paint(shelfTiles[i], Panel, "+");
                else Paint(shelfTiles[i], shelfSelection == i ? Ink : GameColors[shelf[slot] % GameColors.Length],
                    LoadArt($"Pieces/Animals/{shelf[slot]}") == null ? (shelf[slot] + 1).ToString() : "", true);
                PaintIcon(shelfTiles[i], slot < shelf.Count ? $"Pieces/Animals/{shelf[slot]}" : null, Background);
            }
        }
    }
}
