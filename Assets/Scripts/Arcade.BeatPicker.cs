using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static readonly Color BeatBlue = new Color32(22,63,224,255);
        private static readonly Color BeatCyan = new Color32(0,143,191,255);
        private static readonly Color BeatDark = new Color32(24,24,25,255);
        private static readonly string[] BeatModes = { "Easy", "Medium", "Hard" };
        private static readonly string[] BeatSkins = { "Pocket/Beat0","Pocket/Beat1","Pocket/Beat2","Pocket/Beat3" };
        private static readonly string[] BeatCards = { "Pocket/Beat4","Pocket/Beat5","Pocket/Beat6","Pocket/Beat7" };
        private int beatOffset, beatSkin;
        private RectTransform beatList;
        private ScrollRect beatScroll;
        private Image[] beatTabs;
        private int beatTab;
        private Slider beatOffsetSlider;

        private static void BeatPlace(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(x,-y);
            rect.sizeDelta = new Vector2(w,h);
        }

        private Image BeatBox(Transform parent, string name, float x, float y, float w, float h, Color tint)
        {
            var rect = Element(name,parent);
            BeatPlace(rect,x,y,w,h);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadArt("UI/Tile");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.65f;
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        private Text BeatText(Transform parent,string text,float x,float y,float w,float h,int size,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var label = Label(parent,text,size,-1,Color.white,align);
            BeatPlace(label.rectTransform,x,y,w,h);
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = size;
            label.resizeTextMinSize = 17;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return label;
        }

        // Single setup actions occupy about a third of the panel. Paired
        // actions share a centered group, allowing more space for Continue.
        private const float ResumeWidth = 174, StartWidth = 138, SetupGap = 14;
        private Image SetupAction(RectTransform panel, float y, float height, int fontSize,
            string name = "Start", bool paired = false, bool shadow = false)
        {
            bool resume = name == "Continue";
            float width = paired ? (resume ? ResumeWidth : StartWidth)
                : Mathf.Clamp((panel.sizeDelta.x - 32) / 3, StartWidth, 160);
            float left = (panel.sizeDelta.x - width) / 2;
            if (paired) left += (resume ? -StartWidth - SetupGap : ResumeWidth + SetupGap) / 2;
            if (shadow) BeatBox(panel,name+" shadow",left,y+8,width,height,BeatBlue);
            var face = BeatBox(panel,name,left,y,width,height,BeatCyan);
            BeatText(face.transform,resume ? "Continue" : "Start",0,0,width,height,fontSize);
            return face;
        }

        private Button BeatClick(Image image,Action action, bool clickSound = true)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.selectedColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                if (clickSound) PlayGameSound("click", .35f);
                action();
            });
            return button;
        }

        private Slider BeatRange(Transform panel,string title,int top,int width,int min,int max,int value,Action<int> changed,bool numeric=false,Func<int,string> format=null)
        {
            BeatText(panel,title,14,top,106,68,26,TextAnchor.MiddleLeft);
            var bar = BeatBox(panel,title+" slider",124,top,width,68,BeatBlue);
            bar.raycastTarget = true;
            var slider = bar.gameObject.AddComponent<Slider>();
            var caption = BeatText(bar.transform,"",15,0,width-30,68,30,TextAnchor.MiddleRight);
            var area = Element("Handle area",bar.transform);
            Stretch(area);
            area.offsetMin = new Vector2(9,0);
            area.offsetMax = new Vector2(-9,0);
            var handle = BeatBox(area,"Handle",0,0,18,76,Color.white);
            var rect = handle.rectTransform;
            rect.pivot = new Vector2(.5f,.5f);
            rect.sizeDelta = new Vector2(18,8);
            rect.anchoredPosition = Vector2.zero;
            handle.raycastTarget = true;
            slider.targetGraphic = handle;
            slider.handleRect = rect;
            slider.wholeNumbers = true;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            void Render(int n)
            {
                caption.text = format!=null ? format(n) : numeric ? n.ToString() : max==2 ? BeatModes[n] : n+" ms";
                caption.alignment = n > (min+slider.maxValue)*.55f ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            }
            Render(value);
            slider.onValueChanged.AddListener(v=>{ Render((int)v); changed((int)v); });
            return slider;
        }

        private void StartRhythm()
        {
            beatOffset = Mathf.Clamp(PlayerPrefs.GetInt("beat.offset",15),0,300);
            rhythmDifficulty = Mathf.Clamp(PlayerPrefs.GetInt("beat.difficulty"),0,2);
            beatSkin = SelectedSkin("beat.skin",BeatSkins.Length+BeatCards.Length);
            gamePauseButton.interactable = false;
            gameContentWidth = 700;
            SetGameStatus("0","Best "+PlayerPrefs.GetInt(LevelScoreKey()));
            status.color = statusDetail.color = new Color32(106,106,106,255);
            var root = Element("Beat setup",body);
            Size(root,-1,970);
            var cube = Art(root,"Pocket/BeatBoard");
            BeatPlace(cube.rectTransform,-50,282,764,680);
            cube.color = new Color32(122,122,122,255);
            var panel = BeatBox(root,"Beat Blocks",82,0,500,970,BeatDark).rectTransform;
            BeatText(panel,"Beat Blocks",14,0,472,78,40);
            BeatRange(panel,"Difficulty",88,360,0,2,rhythmDifficulty,n=>{
                rhythmDifficulty=n;
                PlayerPrefs.SetInt("beat.difficulty",n);
                SetGameStatus("0","Best "+PlayerPrefs.GetInt(LevelScoreKey()));
            });
            beatOffsetSlider=BeatRange(panel,"Offset",172,278,0,300,beatOffset,n=>{
                beatOffset=n;
                PlayerPrefs.SetInt("beat.offset",n);
            });
            var calibrate=BeatBox(panel,"Calibrate",416,172,68,68,BeatCyan);
            BeatClick(calibrate,CalibrateBeat);
            var icon=Art(calibrate.transform,"Pocket/UI/wand_48");
            BeatPlace(icon.rectTransform,11,11,46,46);
            string[] tabs={"Songs","Note","Cards"};
            beatTabs=new Image[tabs.Length];
            for(int i=0;i<tabs.Length;i++)
            {
                int tab=i;
                var button=beatTabs[i]=BeatBox(panel,tabs[i],16+95*i,256,95,70,BeatCyan);
                BeatText(button.transform,tabs[i],2,0,91,70,29);
                BeatClick(button,()=>ShowBeatTab(tab));
            }
            var view=BeatBox(panel,"Song viewport",16,342,468,500,BeatDark);
            view.raycastTarget=true;
            view.gameObject.AddComponent<RectMask2D>();
            beatScroll=view.gameObject.AddComponent<ScrollRect>();
            beatScroll.horizontal=false;
            beatScroll.movementType=ScrollRect.MovementType.Clamped;
            beatScroll.viewport=view.rectTransform;
            beatList=Element("Two columns",view.transform);
            beatScroll.content=beatList;
            ShowBeatTab(0);
            var start=SetupAction(panel,876,72,35,shadow:true);
            BeatClick(start,()=>{ PlayerPrefs.Save(); BeginRhythm(rhythmDifficulty); });
        }

        private void ShowBeatTab(int tab)
        {
            beatTab=tab;
            Clear(beatList);
            for(int i=0;i<3;i++)beatTabs[i].color=i==tab?BeatBlue:BeatCyan;
            int count=tab==0?levelBook.rhythmTracks.Length:tab==1?BeatSkins.Length:BeatCards.Length;
            BeatPlace(beatList,0,0,468,Mathf.Max(500,238*((count+1)/2)-8));
            for(int i=0;i<count;i++)
            {
                int id=i;
                var tile=BeatBox(beatList,"Choice "+i,238*(i%2),238*(i/2),230,230,new Color32(41,51,68,255));
                bool song=tab==0;
                int skin=tab==2?i+BeatSkins.Length:i;
                string path=song?"Beat/"+levelBook.rhythmTracks[i].audio:tab==1?BeatSkins[i]:BeatCards[i];
                var art=Art(tile.transform,path);
                int inset=song?0:45;
                BeatPlace(art.rectTransform,inset,inset,230-2*inset,230-2*inset);
                if(song)
                {
                    var title=BeatText(tile.transform,levelSets[Game.Rhythm][i].label,6,126,218,47,26);
                    title.fontStyle=FontStyle.Bold;
                    title.resizeTextMinSize=15;
                    BeatText(tile.transform,Mathf.RoundToInt(levelBook.rhythmTracks[i].bpm)+" BPM",6,169,218,29,22);
                    string grades=string.Join(" / ",Enumerable.Range(0,3).Select(d=>PlayerPrefs.GetString(BeatRankKey(id,d),"-")));
                    BeatText(tile.transform,grades,6,198,210,29,21,TextAnchor.MiddleRight);
                    var info=BeatBox(tile.transform,"Track info",4,4,52,52,Color.clear);
                    BeatClick(info,()=>ShowBeatInfo(id));
                    BeatPlace(Art(info.transform,"UI/info_48").rectTransform,5,5,42,42);
                }
                var check=Art(tile.transform,"UI/checkbox_off_l_48");
                check.name="Selected";
                BeatPlace(check.rectTransform,179,8,42,42);
                if(song)
                {
                    BeatClick(tile,()=>{
                        levelIndex=id;
                        level=levelSets[Game.Rhythm][id];
                        PlayerPrefs.SetInt("beat.song",id);
                        SetGameStatus("0","Best "+PlayerPrefs.GetInt(LevelScoreKey()));
                        MarkBeatChoice();
                    });
                }
                else
                {
                    var name=(tab==1 ? "Note " : "Card ")+(id+1);
                    SkinChoice(tile,art,skin,name,"beat.skin",()=>{ beatSkin=skin; MarkBeatChoice(); });
                }
            }
            MarkBeatChoice();
            beatScroll.StopMovement();
            beatScroll.verticalNormalizedPosition=1;
            if(tab==0 && levelIndex>=4)
                beatList.anchoredPosition=new Vector2(0,Mathf.Min(238*(levelIndex/2),beatList.sizeDelta.y-500));
        }

        private void MarkBeatChoice()
        {
            int selected=beatTab==0?levelIndex:beatSkin-(beatTab==2?BeatSkins.Length:0);
            foreach(Transform item in beatList)
            {
                if(!item.gameObject.activeSelf)continue;
                bool on=item.name=="Choice "+selected;
                var check=item.Find("Selected").GetComponent<Image>();
                check.sprite=LoadArt(on?"UI/checkbox_on_48":"UI/checkbox_off_l_48");
            }
        }

        private string BeatRankKey(int index,int difficulty) =>
            "beat.rank."+levelBook.rhythmTracks[index].audio+"."+difficulty;

        private void ShowBeatInfo(int id)
        {
            var panel=OpenGameOverlay("Track details");
            var track=levelBook.rhythmTracks[id];
            Label(panel,levelSets[Game.Rhythm][id].label,31,82,Ink);
            Label(panel,track.artist,28,40,Ink);
            Label(panel,"Free Music Archive  ·  CC BY 4.0",24,40,Ink);
            Label(panel,"Excerpt, resampled, volume adjusted and faded",21,60,Muted);
            Label(panel,$"{track.bpm} BPM    {BeatModes[rhythmDifficulty]}",26,48,Ink);
            Label(panel,"Best "+PlayerPrefs.GetInt("score.Rhythm.cube."+track.audio+".chart."+rhythmDifficulty),26,48,Ink);
            AddGameMenuAction(panel,"Source","Original track","UI/right_48",SkyTheme,()=>Application.OpenURL(track.source));
            AddGameMenuAction(panel,"License","CC BY 4.0","UI/book_48",SkyTheme,()=>Application.OpenURL(track.license));
            AddGameMenuAction(panel,"Close","Close","UI/cross_48",SkyTheme,CloseGameOverlay);
        }

        private void CalibrateBeat()
        {
            var panel=OpenGameOverlay("Offset calibration");
            Label(panel,"Tap with the pulse",34,55,Ink);
            var lamp=Label(panel,"Ready",35,80,BeatCyan);
            if (metronome == null) metronome = AddAudioSource(true, .65f);
            metronome.Stop();
            metronome.clip = LoadGameAudio("Shared/metronome");
            if (metronome.clip == null) { CloseGameOverlay(); return; }
            metronome.mute = !SoundOn;
            // Four beats per loop. The first transient is 100 ms after the start of this MP3.
            double interval = metronome.clip.length / 4.0;
            double start = AudioSettings.dspTime + .8;
            metronome.PlayScheduled(start - .1);
            var taps=new System.Collections.Generic.List<int>();
            int previous=-1;
            AddGameMenuAction(panel,"Tap","Tap","UI/stopwatch_48",SkyTheme,()=>{
                double elapsed=AudioSettings.dspTime-start;
                int pulse=Mathf.RoundToInt((float)(elapsed/interval));
                if(pulse<=previous || elapsed<0)return;
                previous=pulse;
                taps.Add(Mathf.Clamp(Mathf.RoundToInt((float)(elapsed-pulse*interval)*1000),0,300));
                if(taps.Count<5)return;
                taps.Sort();
                beatOffsetSlider.value=taps[2];
                CloseGameOverlay();
            });
            AddGameMenuAction(panel,"Cancel","Cancel","UI/cross_48",AmberTheme,CloseGameOverlay);
            StartCoroutine(BeatPulse(lamp,start,interval,()=>taps.Count));
        }

        private System.Collections.IEnumerator BeatPulse(Text lamp,double start,double interval,Func<int> count)
        {
            while(lamp!=null && lamp.isActiveAndEnabled)
            {
                double elapsed=AudioSettings.dspTime-start;
                if(elapsed>=0)
                {
                    lamp.text=$"{count()} / 5";
                    lamp.color=elapsed % interval<.17?Color.white:BeatCyan;
                    lamp.transform.localScale=Vector3.one*(elapsed % interval<.17?1.3f:1);
                }
                yield return null;
            }
        }
    }
}
