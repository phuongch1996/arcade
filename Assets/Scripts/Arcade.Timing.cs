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
        private int beatNext, beatHits, beatCombo, beatBest, beatTotal;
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
            beatNext = beatHits = beatCombo = beatBest = 0;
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
                Finish($"{grades[grade]}   {beatHits}/{beatTotal} notes   |   Max combo {beatBest}");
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
        private RectTransform[] spinZones;

        private static Vector2 Around(float degrees, float radius)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
        }

        private void StartSpin()
        {
            MakeActionField(517);
            timeLeft = level.seconds;
            spinHits = 0;
            wheelAngle = 0;
            spinTarget = random.Next(360);
            for (int i = 0; i < 30; i++)
            {
                var pos = Around(i * 12, 143);
                Shape("Dial marker", Tile, 19, 19, pos.x, pos.y, "UI/circle_96");
            }
            spinZones = new RectTransform[5];
            for (int i = 0; i < spinZones.Length; i++)
                spinZones[i] = Shape("Goal zone", i == 2 ? Gold : Accent, 28, 28, 0, 0);
            spinPointer = Shape("Pointer", Coral, 13, 84, 0, 0, "Pieces/ColorBar");
            BindPlayInput(actionField,_ => TapSpin());
            DrawSpin();
            tick = () =>
            {
                timeLeft -= Time.unscaledDeltaTime;
                if (timeLeft <= 0) { EndSpin(); return; }
                wheelAngle = Mathf.Repeat(wheelAngle + Time.unscaledDeltaTime *
                    (level.speed + (level.endless ? 0 : spinHits * 5.729578f)), 360);
                if (Input.GetKeyDown(KeyCode.Space)) TapSpin();
                if (!ended) DrawSpin();
            };
        }

        private void TapSpin()
        {
            if (ended) return;
            float delta = Mathf.Abs(Mathf.DeltaAngle(wheelAngle, spinTarget));
            if (delta > 36) { EndSpin(); return; }
            score += delta <= 8 ? 5 : 1;
            spinHits++;
            timeLeft = level.endless ? level.seconds : Mathf.Max(.1f, level.seconds * Mathf.Pow(.99f, spinHits));
            spinTarget = Mathf.Repeat(spinTarget + 115 + random.Next(60), 360);
            DrawSpin();
        }

        private void EndSpin() => Finish($"Dial ended. {score} points", revive: () =>
        {
            timeLeft = level.seconds;
            spinTarget = Mathf.Repeat(wheelAngle + 90, 360);
        });

        private void DrawSpin()
        {
            SetGameStatus($"Points {score}", $"{timeLeft:0.0}s");
            for (int i = 0; i < spinZones.Length; i++) spinZones[i].anchoredPosition = Around(spinTarget + (i-2) * 13, 143);
            spinPointer.anchoredPosition = Around(wheelAngle, 87);
            spinPointer.localEulerAngles = new Vector3(0,0,wheelAngle - 90);
        }

        private RectTransform towerMoving;
        private readonly List<RectTransform> towerLayers = new();
        private float towerPhase, towerWidth, towerCenter, towerMovingX;

        private int towerCombo, towerFloors;

        private void StartTower()
        {
            MakeActionField(560);
            towerLayers.Clear();
            towerFloors = towerCombo = 0;
            towerWidth = 229;
            towerCenter = towerPhase = 0;
            towerLayers.Add(Shape("Base", Tile, towerWidth, 34, 0, -247, "Pieces/Tower"));
            towerMovingX = -222;
            towerMoving = Shape("Moving floor", Accent, towerWidth, 31, towerMovingX, -211, "Pieces/Tower");
            AddUndoRow(row: AddHudActionRow(alignLeft: true));
            UpdateTowerStatus();
            BindPlayInput(actionField,_ => DropTower());
            tick = () =>
            {
                towerPhase += Time.unscaledDeltaTime * (level.speed + Mathf.Min(10, towerFloors) * 11);
                towerMovingX = -222 + Mathf.PingPong(towerPhase, 444);
                towerMoving.anchoredPosition = new Vector2(towerMovingX, towerMoving.anchoredPosition.y);
                if (Input.GetKeyDown(KeyCode.Space)) DropTower();
            };
        }

        private void DropTower()
        {
            if (ended) return;
            float left = Mathf.Max(towerCenter, towerMovingX) - towerWidth * .5f;
            float right = Mathf.Min(towerCenter, towerMovingX) + towerWidth * .5f;
            if (right - left < 3)
            {
                Finish($"Tower score {score}", revive: () => towerPhase = 0);
                return;
            }
            RememberTowerFloor();
            bool perfect = Mathf.Abs(towerCenter - towerMovingX) <= 229f * 4 / 160;
            towerCombo = perfect ? towerCombo + 1 : 1;
            towerFloors++;
            if (perfect)
            {
                left = towerCenter - towerWidth * .5f;
                right = towerCenter + towerWidth * .5f;
            }
            towerWidth = right - left;
            towerCenter = (left + right) * .5f;
            towerMoving.sizeDelta = new Vector2(towerWidth, 31);
            towerMoving.anchoredPosition = new Vector2(towerCenter, towerMoving.anchoredPosition.y);
            towerLayers.Add(towerMoving);
            PlayScaleFeedback(towerMoving, 1.08f, .14f);
            score += 2 * towerCombo;
            if (towerLayers.Count > 11)
            {
                Destroy(towerLayers[0].gameObject);
                towerLayers.RemoveAt(0);
                foreach (var layer in towerLayers) layer.anchoredPosition += Vector2.down * 36;
            }
            towerMoving = Shape("Moving floor", GameColors[score % GameColors.Length], towerWidth, 31,
                towerMovingX, towerLayers[^1].anchoredPosition.y + 36, "Pieces/Tower");
            UpdateTowerStatus();
        }

        private void UpdateTowerStatus() =>
            SetGameStatus($"Score {score}", towerCombo > 1 ? $"Perfect x{towerCombo}" : $"Floors {towerFloors}");

        private void RememberTowerFloor()
        {
            var layers = towerLayers.Select(layer =>
                (layer.anchoredPosition, layer.sizeDelta, layer.GetComponent<Image>().color)).ToArray();
            var movingPosition = towerMoving.anchoredPosition;
            var movingColor = towerMoving.GetComponent<Image>().color;
            float width = towerWidth, center = towerCenter, phase = towerPhase;
            int points = score, floors = towerFloors;
            RememberMove(() =>
            {
                foreach (var layer in towerLayers) Destroy(layer.gameObject);
                Destroy(towerMoving.gameObject);
                towerLayers.Clear();
                foreach (var (pos, size, color) in layers)
                    towerLayers.Add(Shape("Floor", color, size.x, size.y, pos.x, pos.y, "Pieces/Tower"));
                (towerWidth, towerCenter, towerPhase, towerMovingX, score) =
                    (width, center, phase, movingPosition.x, points);
                towerFloors = floors;
                towerCombo = 1;
                towerMoving = Shape("Moving floor", movingColor, width, 31,
                    movingPosition.x, movingPosition.y, "Pieces/Tower");
                UpdateTowerStatus();
            });
        }
    }
}
