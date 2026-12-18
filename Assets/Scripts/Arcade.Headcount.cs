using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private enum HeadPath { Left, Chimney, Exit }
        private sealed class Visitor
        {
            public bool alien, female;
            public Color color;
            public HeadPath path;
            public float start;
            public Image image;
        }

        private static readonly float[] AlienChance = { .01f, .05f, .10f };
        private static readonly float[] ChimneyChance = { .10f, .20f, .30f };
        private readonly List<Visitor> headRoom = new();
        private readonly List<Visitor> headWave = new();
        private int headDifficulty, headSpawnCount, headAnswer;
        private bool headOpen;
        private float headTime;
        private const float HeadSpeed = 200f;

        private void StartHeadcount()
        {
            headDifficulty=levelIndex;
            headSpawnCount=level.count;
            BuildHeadcount(false);
            tick=TickHeadcount;
            ResetHeadRoom();
        }

        private void ResetHeadRoom()
        {
            headRoom.Clear();
            headPrevious.gameObject.SetActive(true);
            headPrevious.text="0";
            gamePauseButton.interactable=true;
            BeginHeadWave();
        }

        private void BeginHeadWave()
        {
            headTime=0;
            headOpen=false;
            headResponse.gameObject.SetActive(false);
            headEntry.text="";
            headWave.Clear();
            int leaving=headRoom.Count>0 ? random.Next(headRoom.Count) : 0;
            for (int i=0;i<leaving;i++)
            {
                var visitor=headRoom[^1];
                headRoom.RemoveAt(headRoom.Count-1);
                visitor.path=HeadPath.Exit;
                visitor.start=i*level.seconds;
                headWave.Add(visitor);
            }
            float first=leaving==0 ? 0 : leaving*level.seconds+1;
            for (int i=0;i<headSpawnCount;i++)
            {
                headWave.Add(new Visitor
                {
                    alien=random.NextDouble()<AlienChance[level.difficulty],
                    female=random.Next(2)==0,
                    color=random.Next(4) switch { 0=>DotRed, 1=>DotBlue, 2=>DotYellow, _=>BeatCyan },
                    path=random.NextDouble()<ChimneyChance[level.difficulty] ? HeadPath.Chimney : HeadPath.Left,
                    start=first+i*level.seconds
                });
            }
            headSpawnCount++;
        }

        private void TickHeadcount()
        {
            if (!headOpen)
            {
                AdvanceHeadcount(Time.unscaledDeltaTime);
                return;
            }
            foreach (char c in Input.inputString)
            {
                if (c>='0' && c<='9') PressHeadKey(c-'0');
                else if (c=='\b') PressHeadKey(10);
                else if (c=='\r' || c=='\n') PressHeadKey(11);
                if (!headOpen) break;
            }
        }

        private void AdvanceHeadcount(float delta)
        {
            if (headOpen || ended || GameplayPaused) return;
            headTime+=delta;
            float half=actionField.rect.width*.5f/headActors.localScale.x;
            var inside=new Vector2(113,-140);
            var left=new Vector2(-half-60,-140);
            var top=new Vector2(113,headHouseTop+20);
            var right=new Vector2(half+60,-140);
            bool active=false;
            foreach (var v in headWave)
            {
                if (headTime<v.start) { active=true; break; }
                var from=v.path==HeadPath.Exit ? inside : v.path==HeadPath.Left ? left : top;
                var to=v.path==HeadPath.Exit ? right : inside;
                float elapsed=headTime-v.start;
                if (v.image==null)
                {
                    string sprite=v.alien ? (v.female?"AlienWoman":"Alien") : (v.female?"Woman":"People");
                    v.image=Art(headActors,"Pocket/"+sprite);
                    v.image.color=Color.Lerp(Color.white,v.color,.2f);
                    // The path tracks the feet so the house fully covers each visitor.
                    v.image.rectTransform.pivot=new Vector2(.5f,0);
                    v.image.rectTransform.sizeDelta=Vector2.one*120;
                    PlayGameSound("pop",.35f);
                }
                // Visitors overlap in time. A chimney trip takes longer than a side entry.
                float travel=HeadSpeed*elapsed;
                v.image.rectTransform.anchoredPosition=Vector2.MoveTowards(from,to,travel);
                if (travel<(to-from).magnitude) active=true;
            }
            if (active) return;

            // Keep the actual visitors. Departures in the next wave must have
            // the same species as the characters removed from the house.
            for (int pass=0;pass<2;pass++)
            {
                var path=pass==0 ? HeadPath.Left : HeadPath.Chimney;
                for (int i=headWave.Count-1;i>=0;i--)
                    if (headWave[i].path==path) headRoom.Add(headWave[i]);
            }
            foreach (var v in headWave)
            {
                v.image.gameObject.SetActive(false);
                Destroy(v.image.gameObject);
                v.image=null;
            }
            headWave.Clear();
            headAnswer=0;
            foreach (var visitor in headRoom) if (!visitor.alien) headAnswer++;
            headOpen=true;
            headResponse.gameObject.SetActive(true);
        }

        private void PressHeadKey(int key)
        {
            if (!headOpen || ended || GameplayPaused) return;
            string value=headEntry.text;
            if (key==11)
            {
                if (value.Length>0) AnswerHeadcount(int.Parse(value));
                return;
            }
            if (key==10)
            {
                if (value.Length>0) headEntry.text=value.Substring(0,value.Length-1);
            }
            else if (value.Length<4) headEntry.text=value+key;
        }

        private void AnswerHeadcount(int guess)
        {
            if (!headOpen || ended || GameplayPaused) return;
            headOpen=false;
            headResponse.gameObject.SetActive(false);
            if (guess!=headAnswer)
            {
                headPrevious.gameObject.SetActive(false);
                PlayGameSound("lost");
                Finish($"Score {score}",revive:ResetHeadRoom);
                return;
            }
            // Only humans are entered on the keypad, but every occupant scores.
            score+=headRoom.Count;
            headScore.text=score.ToString();
            headPrevious.text=headAnswer.ToString();
            PlayGameSound("fill");
            BeginHeadWave();
        }
    }
}
