using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private BeatSpectrum beatSpectrum;
        private Text beatArtist,beatComboLabel;
        private int beatHigh;
        private float beatLastHit;
        private readonly BeatSpark[] beatSparks=new BeatSpark[72];
        private int sparkCursor;
        private struct BeatSpark
        {
            public Image Image;
            public Vector2 Start,Speed;
            public Color Tint;
            public float Time;
        }

        private void BuildMusicEffects(RectTransform root)
        {
            var title=Element("Now playing",toolbarCenter);
            BeatPlace(title,5,0,315,72);
            var track=levelBook.rhythmTracks[level.content];
            BeatPlace(Art(title,"Beat/"+track.audio).rectTransform,0,0,72,72);
            BeatText(title,level.label,82,0,230,42,29,TextAnchor.MiddleLeft).resizeTextMinSize=14;
            BeatText(title,BeatModes[rhythmDifficulty],82,38,230,32,23,TextAnchor.MiddleLeft);
            beatHigh=PlayerPrefs.GetInt(LevelScoreKey());
            SetGameStatus("0","Best "+beatHigh);
            beatComboLabel=BeatText(root,"",465,-58,165,80,56,TextAnchor.MiddleRight);
            beatComboLabel.fontStyle=FontStyle.Bold;
            var line=Element("Audio spectrum",controls);
            Size(line,-1,98);
            beatSpectrum=line.gameObject.AddComponent<BeatSpectrum>();
            beatSpectrum.Load(track.audio);
            beatArtist=Label(controls,track.artist,28,48,Color.white);
            beatArtist.transform.SetAsFirstSibling();
            beatLastHit=-1;
            for(int i=0;i<beatSparks.Length;i++)
            {
                var dot=Art(root,"UI/circle_96");
                dot.rectTransform.sizeDelta=Vector2.one*(10+3*(i%4));
                dot.enabled=false;
                beatSparks[i]=new BeatSpark{Image=dot};
            }
        }

        private void BurstBeat(int lane,bool success,bool perfect)
        {
            var origin=beatFaces[lane].rectTransform.anchoredPosition;
            Color tint=success ? (perfect ? Gold : BeatCyan) : new Color32(255,39,15,255);
            int count=success?14:9;
            float now=BeatTime;
            for(int i=0;i<count;i++)
            {
                ref var dot=ref beatSparks[sparkCursor++%beatSparks.Length];
                float angle=i*2.4f+lane;
                dot.Speed=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(105+37*(i%5));
                dot.Start=origin;
                dot.Time=now;
                dot.Tint=tint;
                dot.Image.color=tint;
                dot.Image.rectTransform.anchoredPosition=origin;
                dot.Image.enabled=true;
            }
        }

        private void AnimateMusic(float time)
        {
            var track=levelBook.rhythmTracks[level.content];
            float songTime=Mathf.Max(0,time+beatOffset*.001f);
            beatSpectrum.Seek(songTime,beatClip!=null?beatClip.length:beatNotes[^1].At);
            float beats=songTime*track.bpm/60;
            beatArtist.color=Color.Lerp(Color.white,new Color32(255,138,67,255),
                Mathf.Exp(-6*Mathf.Repeat(beats,1)));
            beatComboLabel.transform.localScale=Vector3.one*(1+.28f*Mathf.Exp(-13*Mathf.Max(0,time-beatLastHit)));
            for(int i=0;i<beatSparks.Length;i++)
            {
                ref var dot=ref beatSparks[i];
                if(!dot.Image.enabled)continue;
                float age=Mathf.Max(0,time-dot.Time);
                if(age>=.48f){dot.Image.enabled=false;continue;}
                dot.Image.rectTransform.anchoredPosition=dot.Start+dot.Speed*age+Vector2.down*(190*age*age);
                dot.Image.rectTransform.localScale=Vector3.one*(1-age);
                var tint=dot.Tint;
                tint.a=.85f*(1-age/.48f);
                dot.Image.color=tint;
            }
        }
    }
}
