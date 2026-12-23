using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static bool HasArcadeBoard(Game game) => game is Game.SpinAround or Game.StepUp
            or Game.Storage or Game.Sudoku or Game.Tetris or Game.TicTacToe
            or Game.TowerStack or Game.Zuma;

        private static readonly Color NeonPink = new Color32(255,65,134,255);
        private static readonly Color SunYellow = new Color32(255,209,16,255);
        private static readonly Color OceanBlue = new Color32(15,119,222,255);
        private static readonly Color IceBlue = new Color32(0,203,224,255);

        private RectTransform ArcadeBoard(float width,float height)
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            actionField = Element("Play board",gameViewport);
            actionField.anchorMin = actionField.anchorMax = actionField.pivot = Vector2.one*.5f;
            actionField.sizeDelta = new Vector2(width,height);
            return actionField;
        }

        private Vector2 BoardPoint(Vector2 point)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(actionField,point,canvas.worldCamera,out var local);
            return local;
        }

        private Image BoardBox(string name,Color color,float w,float h,float x,float y)
        {
            var img = BeatBox(actionField,name,0,0,w,h,color);
            var rect = img.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one*.5f;
            rect.anchoredPosition = new Vector2(x,y);
            return img;
        }

        private Image RoundTimer()
        {
            var bar = BeatBox(gameViewport,"Time remaining",0,0,0,18,new Color32(35,40,53,255));
            var rect = bar.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.pivot = new Vector2(.5f,0);
            rect.sizeDelta = new Vector2(-36,18);
            rect.anchoredPosition = Vector2.up*6;
            var fill = BeatBox(rect,"Time",0,0,0,0,IceBlue);
            Stretch(fill.rectTransform);
            return fill;
        }

        private static void SetTimer(Image fill,float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            fill.rectTransform.anchorMax = new Vector2(ratio,1);
            fill.color = ratio < .2f ? NeonPink : ratio < .45f ? SunYellow : IceBlue;
        }

        private void BoardScore() => SetGameStatus(score.ToString(),"Best "+PlayerPrefs.GetInt(LevelScoreKey()));

        private void Spark(Vector2 pos,Color tint,int count=10)
        {
            for(int i=0;i<count;i++)
            {
                var r=Shape("Spark",tint,11,11,pos.x,pos.y,"UI/circle_96");
                StartCoroutine(SparkFlight(r,pos,Around(360f*i/count,110+40*(i%3))));
            }
        }

        private System.Collections.IEnumerator SparkFlight(RectTransform piece,Vector2 origin,Vector2 velocity,float duration=.45f,float fall=300)
        {
            float start=gameplayTime;
            while(piece && gameplayTime-start<duration)
            {
                float t=gameplayTime-start;
                piece.anchoredPosition=origin+velocity*t+Vector2.down*(fall*t*t);
                piece.localScale=Vector3.one*(1-t/duration);
                yield return null;
            }
            if(piece) Destroy(piece.gameObject);
        }

        // Each resumable game owns its payload. Save the actual configured preset, including its record key.
        [Serializable] private sealed class BoardRound
        {
            public int index,score,seed,paid;
            public bool revived;
            public LevelPreset preset;
            public string payload;
        }

        private Func<string> captureBoard;
        private BoardRound restoringBoard;
        private static string BoardKey(Game game) => "arcade.round.v1."+game;

        private void SaveBoardRound()
        {
            if(!inGame || ended || level==null || captureBoard==null) return;
            var data=new BoardRound { index=levelIndex, seed=runSeed, score=score, preset=level,
                revived=usedRevive, paid=goldPaidThisRun, payload=captureBoard() };
            PlayerPrefs.SetString(BoardKey(current),JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private void TrailMaps(RectTransform panel,int y,int selected,Action<int> changed)
        {
            BeatText(panel,"Map",16,y,454,48,30,TextAnchor.MiddleLeft);
            var names=new[]{"Loop","Spiral","Switchback"};
            var frames=new Image[names.Length];
            var strokes=new MarbleGraphic[names.Length];
            var badges=new Image[names.Length];
            var captions=new Text[names.Length];
            var backdrop=Element("Map preview",actionField);
            backdrop.anchorMin=backdrop.anchorMax=backdrop.pivot=Vector2.one*.5f;
            backdrop.sizeDelta=new Vector2(696,942);
            backdrop.SetAsFirstSibling();
            var shadow=TrailRail(backdrop,RoutePoints(selected,32),1.07f,24,new Color32(20,22,27,255));

            void Pick(int route)
            {
                for(int i=0;i<names.Length;i++)
                {
                    bool active=route==i;
                    frames[i].color=active ? new Color32(37,205,223,255) : new Color32(48,56,72,255);
                    strokes[i].color=active ? Color.white : new Color32(160,175,192,255);
                    badges[i].gameObject.SetActive(active);
                    captions[i].color=active ? Color.white : new Color32(196,205,220,255);
                }
                if(selected==route) return;
                selected=route;
                shadow.points=Array.ConvertAll(RoutePoints(route,32),p=>p*1.07f);
                shadow.SetVerticesDirty();
                changed(route);
            }

            for(int i=0;i<names.Length;i++)
            {
                int n=i;
                float x=i==2 ? 135 : 16+234*i;
                float top=y+56+i/2*213;
                var frame=frames[i]=BeatBox(panel,"Route "+(i+1),x,top,220,201,BeatCyan);
                var tile=BeatBox(frame.transform,"Map",3,3,214,195,new Color32(28,34,46,255));
                var stroke=strokes[i]=TrailRail(tile.rectTransform,RoutePoints(i),.176f,5,Color.white);
                stroke.rectTransform.anchoredPosition=Vector2.up*18;
                captions[i]=BeatText(tile.transform,names[i],0,151,214,42,25);
                var badge=badges[i]=BeatBox(tile.transform,"Selected",168,10,36,36,BeatCyan);
                var mark=Art(badge.transform,"UI/tick_48");
                BeatPlace(mark.rectTransform,4,4,28,28);
                mark.raycastTarget=false;
                BeatClick(frame,()=>Pick(n));
            }
            Pick(selected);
        }

        private void ShowArcadeOptions(Game game,LevelPreset[] presets)
        {
            if(game==Game.TowerStack) { ShowTowerOptions(); return; }
            string prefix="arcade.options."+game+".";
            bool difficulty=game is Game.Storage or Game.Sudoku or Game.TicTacToe;
            bool resume=game is Game.Storage or Game.Sudoku or Game.Tetris or Game.Zuma;
            int index=Mathf.Clamp(PlayerPrefs.GetInt(prefix+"mode",difficulty ? 1 : 0),0,difficulty ? 2 : presets.Length-1);
            int speed=PlayerPrefs.GetInt(prefix+"speed",game==Game.Zuma ? 1 : 5);
            int colors=PlayerPrefs.GetInt(prefix+"colors",4);
            int route=Mathf.Clamp(PlayerPrefs.GetInt(prefix+"route",0),0,2);
            bool guide=PlayerPrefs.GetInt(prefix+"guide",1)!=0;
            bool second=PlayerPrefs.GetInt(prefix+"second")!=0;
            int y=82;
            ArcadeBoard(490,100);
            var background=game is Game.Zuma or Game.Storage ? new Color32(22,26,34,255) : new Color32(22,29,49,255);
            var panel=BeatBox(actionField,"Setup",0,0,490,100,background).rectTransform;
            BeatText(panel,Array.Find(Catalog,e=>e.Id==game).Title,12,8,466,62,38);
            void Range(string title,int min,int max,int value,Action<int> changed,bool numeric,RectTransform row=null)
            {
                var slider=BeatRange(row ? row : panel,title,row ? 0 : y,346,min,max,value,changed,numeric);
                var fill=BeatBox(slider.transform,"Fill",0,0,0,0,BeatCyan).rectTransform;
                Stretch(fill);
                fill.SetAsFirstSibling();
                slider.fillRect=fill;
                if(!row) y+=86;
            }
            void Toggle(string title,bool value,Action<bool> changed)
            {
                var row=Element(title+" row",panel);
                BeatPlace(row,16,y,454,68);
                QuickToggle(row,title,454,value,changed);
                y+=82;
            }
            void Play(int mode)
            {
                var preset=presets[mode].Copy();
                PlayerPrefs.SetInt(prefix+"mode",index);
                PlayerPrefs.SetInt(prefix+"guide",guide ? 1 : 0);
                PlayerPrefs.SetInt(prefix+"second",second ? 1 : 0);
                PlayerPrefs.SetInt(prefix+"speed",speed);
                PlayerPrefs.SetInt(prefix+"colors",colors);
                PlayerPrefs.SetInt(prefix+"route",route);
                if(game==Game.TicTacToe) preset.second=mode!=3 && second;
                if(game==Game.Tetris && preset.endless)
                {
                    preset.initial=speed;
                    preset.speed=1f/speed;
                    preset.record=".level.1.speed"+speed;
                }
                if(game==Game.Zuma)
                {
                    preset.count=colors;
                    preset.aim=guide;
                    preset.content=route;
                    if(preset.endless) { preset.difficulty=speed-1; preset.speed=40*speed; }
                    preset.record=$".level.{mode}.{route}.{colors}.{preset.difficulty}";
                }
                if(resume) PlayerPrefs.DeleteKey(BoardKey(game));
                PlayerPrefs.Save();
                PlayConfiguredLevel(game,mode,seedSource.Next(),preset);
            }
            ShelfSave shelfSnapshot=null;
            if(difficulty) Range("Difficulty",0,2,index,n=>{
                index=n;
                if(game==Game.Storage && shelfSnapshot==null) ShowShelfPreview(n);
            },false);
            if(game==Game.Sudoku)
            {
                ReadGridOptions();
                GridOptions(Toggle);
            }
            if(game==Game.TicTacToe)
            {
                BeatText(panel,"Play as",16,y,150,66,28,TextAnchor.MiddleLeft);
                var cross=BeatBox(panel,"Cross",195,y,130,66,NeonPink);
                var circle=BeatBox(panel,"Circle",339,y,130,66,SunYellow);
                BeatText(cross.transform,"X",0,0,130,66,38);
                BeatText(circle.transform,"O",0,0,130,66,38);
                void Pick(bool o)
                {
                    second=o;
                    cross.color=o ? Color.gray*.55f : NeonPink;
                    circle.color=o ? SunYellow : Color.gray*.55f;
                }
                BeatClick(cross,()=>Pick(false));
                BeatClick(circle,()=>Pick(true));
                Pick(second);
                y+=82;
            }
            if(game==Game.Zuma) Range("Colors",4,6,colors,n=>colors=n,true);
            if(game is Game.Tetris or Game.Zuma) Toggle(game==Game.Tetris?"Landing guide":"Aim guide",guide,b=>guide=b);
            RectTransform trailSpeed=null,trailMaps=null;
            void LayoutTrail()
            {
                if(!trailMaps) return;
                bool endless=index==1;
                trailSpeed.gameObject.SetActive(endless);
                float top=trailSpeed.anchoredPosition.y-(endless?86:0);
                trailMaps.anchoredPosition=new Vector2(0,top);
                actionField.sizeDelta=panel.sizeDelta=new Vector2(490,trailMaps.sizeDelta.y-top);
            }
            if(game is Game.SpinAround or Game.StepUp or Game.Tetris or Game.Zuma)
            {
                Transform speedRow=null;
                Toggle("Endless",index==1,b=>{
                    index=b ? 1 : 0;
                    if(game==Game.Zuma) LayoutTrail();
                    if(speedRow) speedRow.GetComponent<Slider>().interactable=b;
                    if(speedRow) speedRow.GetComponent<CanvasGroup>().alpha=b ? 1 : .35f;
                });
                if(game==Game.Tetris)
                {
                    Range("Speed",1,10,speed,n=>speed=n,true);
                    speedRow=panel.GetChild(panel.childCount-1);
                    speedRow.GetComponent<Slider>().interactable=index==1;
                    speedRow.gameObject.AddComponent<CanvasGroup>().alpha=index==1 ? 1 : .35f;
                }
            }
            var actions=panel;
            if(game==Game.Zuma)
            {
                trailSpeed=Element("Endless speed",panel);
                BeatPlace(trailSpeed,0,y,490,86);
                Range("Speed",1,3,speed,n=>speed=n,true,trailSpeed);
                actions=trailMaps=Element("Maps",panel);
                BeatPlace(trailMaps,0,y,490,586);
                TrailMaps(trailMaps,0,route,n=>route=n);
                y=490;
            }
            if(resume)
            {
                BoardRound saved=null;
                try { if(PlayerPrefs.HasKey(BoardKey(game))) saved=JsonUtility.FromJson<BoardRound>(PlayerPrefs.GetString(BoardKey(game))); }
                catch(ArgumentException) { saved=null; }
                bool canLoad=saved?.preset!=null && saved.index>=0 && saved.index<presets.Length && !string.IsNullOrEmpty(saved.payload);
                if(game==Game.Storage)
                {
                    if(canLoad) shelfSnapshot=ReadShelfPreview(saved,presets[saved.index]);
                    canLoad=shelfSnapshot!=null;
                    if(canLoad) ShowShelfPreview(saved.index,shelfSnapshot,saved.score);
                    else ShowShelfPreview(index);
                }
                bool dimContinue=!canLoad && (game is Game.Zuma or Game.Storage);
                var load=BeatClick(SetupAction(actions,y,66,30,"Continue",true,!dimContinue),()=>{
                    restoringBoard=saved;
                    try { PlayConfiguredLevel(game,saved.index,saved.seed,saved.preset); }
                    finally { restoringBoard=null; }
                });
                load.interactable=canLoad;
                if(dimContinue)
                {
                    load.transition=Selectable.Transition.None;
                    load.image.color=new Color32(38,60,75,255);
                    load.GetComponentInChildren<Text>().color=new Color32(129,155,173,255);
                }
            }
            BeatClick(SetupAction(actions,y,66,32,paired:resume,shadow:true),()=>Play(index));
            y+=96;
            if(game==Game.TicTacToe)
            {
                BeatBox(panel,"Divider",20,y,450,2,Muted);
                BeatText(panel,"Two players",12,y+12,466,60,34);
                BeatClick(SetupAction(panel,y+84,66,32,shadow:true),()=>Play(3));
                y+=180;
            }
            actionField.sizeDelta=panel.sizeDelta=new Vector2(490,y);
            LayoutTrail();
        }
    }
}
