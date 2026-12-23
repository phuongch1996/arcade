using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private RectTransform actionField;

        private void MakeActionField(float height, Color? color = null, float width = -1)
        {
            var holder = width > 0 ? CenteredGameRow(height) : body;
            gameContentWidth = width > 0 ? width : gameBodyWidth;
            actionField = FramedArea(holder, "Playfield", width, height, color ?? Panel);
            actionField.gameObject.AddComponent<RectMask2D>();
        }

        private RectTransform Shape(string name, Color color, float width, float height, float x, float y, string artwork = null)
        {
            var rect = Element(name, actionField);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x,y);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            if (artwork != null) SetArt(image, artwork, color, false);
            image.raycastTarget = false;
            return rect;
        }

        private sealed class BeatNote
        {
            public float At;
            public int Lane;
            public RectTransform Rect;
            public bool Resolved;
        }
        private readonly List<BeatNote> beatNotes = new();
        private AudioSource beatAudio;
        private AudioClip beatClip;
        private double beatStart, beatPausedAt;
        private int beatCountdown;
        private int beatNext, beatHits, beatPerfect, beatCombo, beatBest, beatTotal;
        private bool beatPlaying, beatPaused;
        private int rhythmDifficulty;

        private readonly BeatFace[] beatFaces = new BeatFace[12];
        private static readonly KeyCode[] BeatKeys = {
            KeyCode.U, KeyCode.I, KeyCode.Q, KeyCode.W,
            KeyCode.A, KeyCode.S, KeyCode.Z, KeyCode.X,
            KeyCode.J, KeyCode.K, KeyCode.N, KeyCode.M
        };
        private float BeatTime => (float)(AudioSettings.dspTime - beatStart) - beatOffset * .001f;

        private void BuildBeatCube()
        {
            var holder = Element("Beat cube",body);
            Size(holder,-1,748);
            var root = Element("Twelve pads",holder);
            root.sizeDelta = new Vector2(720,640);
            root.localScale = new Vector3(1.11f,1.11f,1);
            var right = new Vector2(137,-79);
            var left = new Vector2(-137,-79);
            var down = new Vector2(0,-159);
            for (int i=0;i<12;i++)
            {
                int id=i;
                var u=i<4?right:i<8?right:-left;
                var v=i<4?left:down;
                var origin=i<4?new Vector2(0,317):i<8?new Vector2(-274,159):new Vector2(0,1);
                var rect=Element("Pad "+i,root);
                rect.anchoredPosition=origin+u*(.5f+i%2)+v*(.5f+i%4/2);
                var pad=beatFaces[i]=rect.gameObject.AddComponent<BeatFace>();
                pad.Configure(u,v);
                pad.color=BeatDark;
                pad.Press=()=>HitBeat(id);
            }
            var outline=Art(root,"Pocket/BeatBoard");
            Stretch(outline.rectTransform);
            outline.color=Color.white;
            BuildMusicEffects(root);
        }

        private void BeginRhythm(int difficulty)
        {
            Clear(body);
            Clear(controls);
            gamePauseButton.interactable = true;
            gameContentWidth = gameBodyWidth;
            rhythmDifficulty = difficulty;
            status.color = Ink;
            statusDetail.color = Muted;
            SetGameStatus("0","Best "+PlayerPrefs.GetInt(LevelScoreKey()));
            BuildBeatCube();
            beatNotes.Clear();
            beatNext = beatHits = beatPerfect = beatCombo = beatBest = 0;
            var track = levelBook.rhythmTracks[level.content];
            // Each chart slot is an eighth note from the same score as the audio.
            // Easy plays half notes, Medium the pulse, Hard all accents.
            int stride = difficulty == 0 ? 4 : difficulty == 1 ? 2 : 1;
            for (int slot = 0; slot < track.chart.Length; slot += stride)
            {
                char lane = track.chart[slot];
                if (lane == '-') continue;
                float at = (track.leadBeats * 2 + slot) * 30f / track.bpm;
                // Move a four-note phrase around the three faces, avoiding overlaps on rapid repeats.
                int cell = (slot / 8 + level.content) % 3 * 4 + lane - '0';
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    if (!beatNotes.Any(n => n.Lane == cell && at - n.At < 1.05f)) break;
                    cell = (cell + 5) % 12;
                }
                beatNotes.Add(new BeatNote { At = at, Lane = cell });
            }
            beatTotal = beatNotes.Count;
            beatCountdown = 0;
            beatPlaying = true;
            PlayRhythmTrack(track.audio);
            tick = TickRhythm;
        }

        private void PlayRhythmTrack(string track)
        {
            if (beatAudio == null) beatAudio = AddAudioSource(false, .51f);
            beatAudio.Stop();
            beatAudio.mute = !MusicOn;
            beatClip = LoadGameAudio("Tracks/" + track);
            beatAudio.clip = beatClip;
            beatStart = AudioSettings.dspTime + .1;
            if (beatClip != null) beatAudio.PlayScheduled(beatStart);
        }

        private void StopGameAudio()
        {
            if (metronome != null) metronome.Stop();
            if (beatAudio != null)
            {
                beatAudio.Stop();
                beatAudio.clip = null;
            }
            beatClip = null;
            beatPlaying = false;
            beatPaused = false;
        }

        private void PauseRhythm()
        {
            if (!beatPlaying || beatPaused) return;
            beatPaused = true;
            beatPausedAt = AudioSettings.dspTime;
            if (beatPausedAt < beatStart) beatAudio.Stop();
            else beatAudio.Pause();
        }

        private void ResumeRhythm()
        {
            if (!beatPaused || GameplayPaused) return;
            bool pending = beatPausedAt < beatStart;
            beatStart += AudioSettings.dspTime - beatPausedAt;
            beatPaused = false;
            if (beatClip == null) return;
            if (pending) beatAudio.PlayScheduled(beatStart);
            else beatAudio.UnPause();
        }

        private void TickRhythm()
        {
            if (!beatPlaying) return;
            float now = BeatTime;
            // Count down inside the song's lead-in, without delaying the chart.
            int seconds = beatTotal == 0 ? 0 : Mathf.CeilToInt(beatNotes[0].At - now);
            if (seconds > 0 && seconds <= 3 && seconds != beatCountdown)
            {
                beatCountdown = seconds;
                PlayGameSound("pop", .48f);
            }
            for (int id=0; id<BeatKeys.Length; id++)
                if (Input.GetKeyDown(BeatKeys[id])) HitBeat(id);
            float approach = Mathf.Min(.78f, 72f / levelBook.rhythmTracks[level.content].bpm);
            AnimateMusic(now);
            foreach (var pad in beatFaces)
                pad.color = Color.Lerp(pad.color,BeatDark,Time.unscaledDeltaTime*14);
            while (beatNext < beatNotes.Count && beatNotes[beatNext].At-now <= approach)
            {
                var note = beatNotes[beatNext++];
                var pad = beatFaces[note.Lane];
                string key = beatSkin < BeatSkins.Length ? BeatSkins[beatSkin] : BeatCards[beatSkin-BeatSkins.Length];
                note.Rect=beatSkin==0 ? pad.rectTransform : Art(pad.transform,key).rectTransform;
                if(beatSkin!=0)note.Rect.sizeDelta=Vector2.one*94;
            }
            foreach (var note in beatNotes)
            {
                if (note.Rect == null || note.Resolved) continue;
                var pad = beatFaces[note.Lane];
                float progress = Mathf.Clamp01(1+(now-note.At)/approach);
                if(beatSkin!=0)note.Rect.localScale=Vector3.one*(.24f+progress*.76f);
                pad.Sweep(progress);
                if (now-note.At > BeatWindow)
                {
                    ResolveBeat(note);
                    beatCombo=0;
                    pad.color=BeatCyan;
                    beatComboLabel.text="";
                    BurstBeat(note.Lane,false,false);
                }
            }
            if (now >= (beatClip != null ? beatClip.length : beatNotes[^1].At + .5f))
            {
                string[] grades = { "F","D","C","B","A","S","SS","SSS" };
                float ratio = beatHits / (float)beatTotal;
                int grade = ratio>=1 ? 7 : ratio>=.98f ? 6 : ratio>=.95f ? 5 : ratio>=.90f ? 4 :
                    ratio>=.80f ? 3 : ratio>=.70f ? 2 : ratio>=.60f ? 1 : 0;
                string key = BeatRankKey(level.content,rhythmDifficulty);
                if (grade > Array.IndexOf(grades,PlayerPrefs.GetString(key,""))) PlayerPrefs.SetString(key,grades[grade]);
                StopGameAudio();
                Finish($"{grades[grade]}   {beatHits}/{beatTotal} notes   |   Max combo {beatBest}", won: grade > 0);
                return;
            }
            SetGameStatus(score.ToString(), $"Best {beatHigh}");
        }

        private float BeatWindow => rhythmDifficulty == 0 ? .26f : rhythmDifficulty == 1 ? .20f : .15f;

        private void HitBeat(int lane)
        {
            if (!beatPlaying || ended || beatPaused || GameplayPaused) return;
            float now = BeatTime;
            var note = beatNotes.Where(n => n.Lane == lane && !n.Resolved && n.Rect != null)
                .OrderBy(n => Mathf.Abs(now - n.At)).FirstOrDefault();
            if (note == null || Mathf.Abs(now - note.At) > BeatWindow) { beatCombo = 0; beatComboLabel.text=""; return; }
            float error = Mathf.Abs(now - note.At);
            score += error < .095f ? 100 + beatCombo * 3 : 55 + beatCombo;
            beatFaces[lane].color = Color.white;
            beatCombo++;
            beatComboLabel.text="x"+beatCombo;
            beatLastHit=now;
            BurstBeat(lane,true,error<.095f);
            if (error < .095f) beatPerfect++;
            beatHits++;
            beatBest = Math.Max(beatBest, beatCombo);
            ResolveBeat(note);
        }

        private void ResolveBeat(BeatNote note)
        {
            note.Resolved = true;
            var pad=beatFaces[note.Lane];
            pad.Sweep(0);
            if (note.Rect != null && note.Rect!=pad.rectTransform) Destroy(note.Rect.gameObject);
        }

        private float wheelAngle, spinTarget;
        private int spinHits;
        private RectTransform spinPointer;

        private static Vector2 Around(float degrees, float radius)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
        }

        private Image spinTime;
        private RectTransform spinTargetArc;
        private Text dialScore;
        private float spinStop, spinElapsed;
        private const float SpinSecondsToDoubleSpeed = 40f;
        private float SpinLimit => level.endless ? level.seconds : Mathf.Max(.1f,level.seconds*Mathf.Pow(.99f,spinHits));

        private void StartSpin()
        {
            ArcadeBoard(662,700);
            gameStatusPanel.gameObject.SetActive(false);
            spinTime=RoundTimer();
            spinHits=0;
            spinElapsed=0;
            spinStop=0;
            timeLeft=SpinLimit;
            wheelAngle=270;
            spinTarget=90;
            GraphicArc("Dial",OceanBlue,580,580,0,0,56);
            var zone=GraphicArc("Scoring arc",IceBlue,580,580,0,0,56);
            zone.start=-17; zone.span=34;
            spinTargetArc=zone.rectTransform;
            var bull=GraphicArc("Perfect",SunYellow,580,580,0,0,56);
            bull.start=-4; bull.span=8;
            bull.rectTransform.SetParent(spinTargetArc,false);
            spinPointer=BoardBox("Pointer",NeonPink,25,95,0,0).rectTransform;
            GraphicArc("Score disc",SunYellow,256,256,0,0,128);
            dialScore=BeatText(actionField,"0",196,266,270,108,82);
            dialScore.color=Color.black;
            BeatText(actionField,"Best "+PlayerPrefs.GetInt(LevelScoreKey()),216,374,230,50,30).color=Color.black;
            BindPlayInput(FullTapArea(),_=>TapSpin());
            DrawSpin();
            tick=()=>{
                if(Input.GetKeyDown(KeyCode.Space)) TapSpin();
                AdvanceSpin(Time.unscaledDeltaTime);
            };
        }

        private void AdvanceSpin(float dt)
        {
            if(spinStop>0)
            {
                spinStop-=dt;
                if(spinStop<=0) Finish("Dial stopped",revive:()=>{
                    spinStop=0;
                    gameStatusPanel.gameObject.SetActive(false);
                    timeLeft=SpinLimit;
                    spinTarget=Mathf.Repeat(wheelAngle+120,360);
                    DrawSpin();
                });
                return;
            }
            timeLeft-=dt;
            // Sample the midpoint of the frame so the ramp is consistent across refresh rates.
            float multiplier = 1f + Mathf.Min(2f, (spinElapsed + dt * .5f) / SpinSecondsToDoubleSpeed);
            spinElapsed += dt;
            wheelAngle = Mathf.Repeat(wheelAngle + level.speed * multiplier * dt, 360f);
            DrawSpin();
            if(timeLeft<=0) spinStop=.35f;
        }

        private void TapSpin()
        {
            if(ended || spinStop>0) return;
            float delta=Mathf.Abs(Mathf.DeltaAngle(wheelAngle,spinTarget));
            if(delta>17) { spinStop=.36f; return; }
            score+=delta<=4 ? 5 : 1;
            spinHits++;
            timeLeft=SpinLimit;
            Spark(spinPointer.anchoredPosition,delta<=4?SunYellow:IceBlue);
            PlayScaleFeedback(dialScore.rectTransform,.7f,.18f);
            PlayGameSound(delta<=4 ? "shatter" : "pop");
            spinTarget=Mathf.Repeat(spinTarget+115+random.Next(60),360);
            DrawSpin();
        }

        private void DrawSpin()
        {
            spinTargetArc.localEulerAngles=Vector3.forward*spinTarget;
            spinPointer.anchoredPosition=Around(wheelAngle,262);
            spinPointer.localEulerAngles=Vector3.forward*(wheelAngle-90);
            dialScore.text=score.ToString();
            SetTimer(spinTime,timeLeft/SpinLimit);
        }

        private TowerView tower;
        private List<TowerView.Floor> floors => tower.floors;
        private RectTransform towerPanel;
        private Text floorNumber,floorBonus,towerMessage;
        private int towerCombo,towerBest;
        private float towerPhase,towerOffset,towerMiss,floorFlash;
        private bool TowerX => floors.Count%2==1;
        private Vector2 TowerAxis => TowerX ? Vector2.right : Vector2.up;

        private void BuildTowerStage(bool preview)
        {
            ArcadeBoard(0,0);
            Stretch(actionField);
            gameViewport.gameObject.AddComponent<RectMask2D>();
            var scene=Element("Tower",actionField);
            Stretch(scene);
            tower=scene.gameObject.AddComponent<TowerView>();
            tower.raycastTarget=false;
            tower.preview=preview;
            tower.entry=preview ? 0 : 1;
            floors.Add(new TowerView.Floor {size=Vector2.one*229,tint=new Color32(21,66,116,255)});
            towerBest=PlayerPrefs.GetInt(LevelScoreKey());
            towerCombo=0;
            floorFlash=towerMiss=0;

            var hud=AddHudActionRow(alignLeft:true);
            var column=Stack(hud,null,0);
            Size(column,112,92);
            column.GetComponent<LayoutElement>().flexibleWidth=0;
            column.SetAsFirstSibling();
            floorNumber=Label(column,"0",43,54,Color.white,TextAnchor.MiddleLeft);
            floorNumber.resizeTextForBestFit=true;
            floorNumber.resizeTextMinSize=23;
            floorNumber.resizeTextMaxSize=43;
            var secondary=new Color32(187,210,229,255);
            Label(column,"Floor",26,32,secondary,TextAnchor.MiddleLeft);
            status.fontStyle=FontStyle.Normal;
            status.resizeTextMaxSize=status.fontSize=43;
            if(status.TryGetComponent<Outline>(out var stroke)) stroke.enabled=false;
            statusDetail.color=secondary;
            statusDetail.resizeTextMaxSize=26;
            AddUndoRow(row:hud);
            DotActionStyle(undoButton);
            var caption=undoButton.GetComponentInChildren<Text>();
            caption.fontSize=28;
            FitActionButton(caption,HudButtonHeight);
            if(preview) hud.gameObject.AddComponent<CanvasGroup>().alpha=.52f;
            var disabled=undoButton.colors;
            disabled.disabledColor=new Color(.59f,.65f,.73f,.56f);
            undoButton.colors=disabled;

            floorBonus=BeatText(actionField,"",18,0,200,52,30,TextAnchor.MiddleLeft);
            towerMessage=BeatText(actionField,"",0,0,560,92,57);
            towerMessage.rectTransform.anchorMin=towerMessage.rectTransform.anchorMax=new Vector2(.5f,.82f);
            towerMessage.rectTransform.pivot=Vector2.one*.5f;
            towerMessage.fontStyle=FontStyle.Bold;
            NextFloor();
        }

        private void ShowTowerOptions()
        {
            BuildTowerStage(true);
            towerOffset=-22;
            DrawTower();
            towerPanel=Element("Tower setup",gameViewport);
            towerPanel.anchorMin=towerPanel.anchorMax=towerPanel.pivot=Vector2.one*.5f;
            towerPanel.sizeDelta=new Vector2(432,182);
            var panel=BeatBox(towerPanel,"Setup",0,0,432,182,new Color32(23,28,42,255)).rectTransform;
            BeatText(panel,"Tower Stack",0,8,432,69,39);
            var start=SetupAction(panel,86,66,32,shadow:true);
            start.color=new Color32(43,174,192,255);
            panel.Find("Start shadow").GetComponent<Image>().color=new Color32(10,98,148,255);
            BeatClick(start,()=>BeginLevel(Game.TowerStack,0,seedSource.Next()));
            tick=()=>{
                towerOffset=-22+Mathf.Sin(gameplayTime*1.25f)*24;
                DrawTower();
            };
        }

        private void StartTower()
        {
            BuildTowerStage(false);
            BindPlayInput(actionField,_=>DropTower());
            tick=()=>{
                if(Input.GetKeyDown(KeyCode.Space)) DropTower();
                AdvanceTower(Time.unscaledDeltaTime);
            };
        }

        private void NextFloor()
        {
            towerPhase=0;
            towerOffset=-288;
            tower.slider=floors[^1];
            float hue=Mathf.Repeat(.893f-(floors.Count-1)*.026f,1);
            tower.slider.tint=Color.HSVToRGB(hue,.47f,1);
            floorNumber.text=(floors.Count-1).ToString();
            SetGameStatus(score.ToString(),"Best "+towerBest);
            DrawTower();
        }

        private void AdvanceTower(float dt)
        {
            if(ended) return;
            // Keep camera movement continuous when a cut shifts the new center.
            float follow=1-Mathf.Exp(-13*dt);
            tower.cameraCenter=Vector2.Lerp(tower.cameraCenter,floors[^1].center,follow);
            tower.lift=Mathf.Lerp(tower.lift,0,follow);
            tower.entry=Mathf.Lerp(tower.entry,0,1-Mathf.Exp(-8*dt));
            tower.landing=Mathf.Max(0,tower.landing-dt);
            floorFlash=Mathf.Max(0,floorFlash-dt);
            for(int i=tower.fragments.Count-1;i>=0;i--)
            {
                var cut=tower.fragments[i];
                cut.age+=dt;
                if(cut.age>.96f) tower.fragments.RemoveAt(i);
                else tower.fragments[i]=cut;
            }
            if(towerMiss>0)
            {
                towerMiss+=dt;
                DrawTower();
                if(towerMiss<.72f) return;
                undoButton.gameObject.SetActive(false);
                floorNumber.transform.parent.gameObject.SetActive(false);
                Finish("Tower ended",revive:()=>{
                    floorNumber.transform.parent.gameObject.SetActive(true);
                    undoButton.gameObject.SetActive(true);
                    towerMiss=floorFlash=0;
                    tower.fragments.Clear();
                    towerBest=PlayerPrefs.GetInt(LevelScoreKey());
                    undoButton.interactable=undoHistory.Count>0;
                    NextFloor();
                });
                return;
            }
            towerPhase+=dt*(level.speed+Mathf.Min(10,floors.Count-1)*11);
            towerOffset=Mathf.PingPong(towerPhase,576)-288;
            DrawTower();
        }

        private void DrawTower()
        {
            tower.clock=gameplayTime;
            tower.miss=towerMiss;
            tower.slider.center=floors[^1].center+TowerAxis*towerOffset;
            tower.SetVerticesDirty();
            float alpha=Mathf.Clamp01(floorFlash*4);
            floorBonus.enabled=floorFlash>0;
            floorBonus.color=new Color(.55f,.96f,1,alpha);
            floorBonus.rectTransform.anchoredPosition=new Vector2(18,-40+40*floorFlash);
            towerMessage.enabled=floorFlash>0 && towerMessage.text.Length>0;
            towerMessage.color=new Color(1,1,1,alpha);
            towerMessage.rectTransform.anchoredPosition=Vector2.down*(floorFlash*24);
        }

        private void CutLoose(TowerView.Floor piece)
        {
            tower.fragments.Add(new TowerView.Fragment {
                floor=piece,index=floors.Count,alongX=TowerX,direction=Mathf.Sign(towerOffset)
            });
        }

        private void DropTower()
        {
            if(ended || towerMiss>0) return;
            var top=floors[^1];
            float distance=Mathf.Abs(towerOffset),extent=Vector2.Dot(TowerAxis,top.size);
            if(distance>=extent)
            {
                tower.slider.center=top.center+TowerAxis*towerOffset;
                CutLoose(tower.slider);
                towerMiss=.001f;
                floorFlash=0;
                undoButton.interactable=false;
                DrawTower();
                return;
            }
            int count=floors.Count;
            if(count>=2) RememberMove(()=>{
                PlayGameSound("crunch");
                floors.RemoveRange(count-1,floors.Count-count+1);
                towerCombo=floors[^1].combo;
                score=floors[^1].points;
                tower.lift=-2*TowerView.Height;
                tower.landing=floorFlash=0;
                tower.fragments.Clear();
                if(undoHistory.Count>0) undoHistory.RemoveAt(undoHistory.Count-1);
                NextFloor();
            });
            bool perfect=distance<=Mathf.Min(5.725f,extent*.3f);
            towerCombo=perfect ? towerCombo+1 : 1;
            if(!perfect)
            {
                var piece=tower.slider;
                piece.size=top.size-TowerAxis*(extent-distance);
                piece.center=top.center+TowerAxis*(Mathf.Sign(towerOffset)*(extent+distance)*.5f);
                CutLoose(piece);
                top.center+=TowerAxis*(towerOffset*.5f);
                top.size-=TowerAxis*distance;
            }
            PlayGameSound(perfect?"fill":"pop");
            bool wasRecord=score>towerBest;
            score+=2*towerCombo;
            floorBonus.text="+"+(2*towerCombo);
            towerMessage.text=towerCombo>1 ? $"Perfect ×{towerCombo}" :
                score>towerBest && !wasRecord ? "New best!" : perfect ? "Perfect!" : distance<extent*.18f ? "Nice!" : "";
            floorFlash=.84f;
            tower.perfect=perfect;
            tower.landing=.48f;
            top.tint=tower.slider.tint;
            top.points=score;
            top.combo=towerCombo;
            floors.Add(top);
            tower.lift+=TowerView.Height;
            NextFloor();
        }
    }
}
