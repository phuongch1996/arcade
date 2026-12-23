using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        // The origin is the middle of the opening. The floor is 760 units below it.
        private const float OrchardHalf=280, OrchardFloor=-760, FruitRelease=64, DangerLine=-80;
        private const float OrchardStep=1f/120;
        private const string OrchardKey="orchard.round.v1";
        private sealed class OrchardFruit
        {
            public int Kind;
            public Vector2 Position,Velocity;
            public float Angle,Spin,Danger;
            public bool Landed;
            public RectTransform Rect;
            public float Radius => OrchardGraphic.Radii[Kind];
        }

        [Serializable]
        private sealed class OrchardRound
        {
            public int points,held,next,paid;
            public bool revived;
            public float aim;
            public int[] tiers;
            public Vector2[] centers;
            public float[] angles;
        }

        private readonly List<OrchardFruit> fruits=new();
        private OrchardRound orchardResume;
        private int fruitNext,fruitQueued,orchardBest;
        private float fruitCursor,fruitClock,orchardBlink,orchardSaveIn,orchardFreeze;
        private OrchardGraphic fruitMarker,fruitPreview;
        private RectTransform fruitGuide;
        private CanvasGroup orchardLine;
        private RectTransform orchardOptions,orchardHud;
        private Text orchardScore,orchardRecord;

        private OrchardRound ReadOrchard()
        {
            string json=PlayerPrefs.GetString(OrchardKey);
            if (string.IsNullOrEmpty(json)) return null;
            OrchardRound data;
            try { data=JsonUtility.FromJson<OrchardRound>(json); }
            catch(ArgumentException) { return null; }
            if (data?.tiers==null || data.centers?.Length!=data.tiers.Length || data.angles?.Length!=data.tiers.Length ||
                data.points<0 || data.held<0 || data.held>=5 || data.next<0 || data.next>=5) return null;
            for(int i=0;i<data.tiers.Length;i++)
            {
                var p=data.centers[i];
                if(data.tiers[i]<0 || data.tiers[i]>=OrchardGraphic.Radii.Length ||
                    !(Mathf.Abs(p.x)<=OrchardHalf && p.y>=OrchardFloor && p.y<400)) return null;
            }
            return data;
        }

        private void SaveOrchard()
        {
            if(!inGame || current!=Game.FruitMerge || level==null || ended) return;
            var data=new OrchardRound
            {
                points=score, held=fruitNext, next=fruitQueued, aim=fruitCursor,
                revived=usedRevive, paid=goldPaidThisRun,
                tiers=new int[fruits.Count], centers=new Vector2[fruits.Count], angles=new float[fruits.Count]
            };
            for(int i=0;i<fruits.Count;i++)
            {
                var f=fruits[i];
                data.tiers[i]=f.Kind;
                data.centers[i]=f.Position;
                data.angles[i]=f.Angle;
            }
            PlayerPrefs.SetString(OrchardKey,JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            orchardSaveIn=2f;
        }

        private void StartFruit()
        {
            var saved=orchardResume;
            orchardResume=null;
            fruits.Clear();
            fruitNext=saved?.held ?? random.Next(level.initial);
            fruitQueued=saved?.next ?? random.Next(level.initial);
            fruitCursor=saved?.aim ?? 0;
            fruitClock=orchardBlink=0;
            orchardFreeze=saved==null ? 0 : .4f;
            score=saved?.points ?? 0;
            usedRevive=saved?.revived ?? false;
            goldPaidThisRun=Math.Max(0,saved?.paid ?? 0);
            orchardBest=Mathf.Max(PlayerPrefs.GetInt(LevelScoreKey()),score);
            BuildOrchard(false);
            if (saved!=null)
                for(int i=0;i<saved.tiers.Length;i++)
                {
                    var fruit=AddFruit(saved.tiers[i],saved.centers[i],Vector2.zero);
                    fruit.Angle=saved.angles[i];
                    fruit.Landed=true;
                }
            RefreshOrchardAim();
            DrawOrchard();
            SaveOrchard();
            BindPlayInput(FullTapArea(),AimFruit,AimFruit,ReleaseFruit);
            tick=TickFruit;
        }

        private OrchardFruit AddFruit(int kind,Vector2 position,Vector2 velocity)
        {
            var view=CreateOrchardArt(actionField,kind,"Fruit");
            var f=new OrchardFruit {Kind=kind,Position=position,Velocity=velocity,Rect=view.rectTransform};
            f.Rect.anchoredPosition=position;
            fruits.Add(f);
            return f;
        }

        private void RemoveFruit(int i)
        {
            var rect=fruits[i].Rect;
            rect.gameObject.SetActive(false);
            Destroy(rect.gameObject);
            fruits.RemoveAt(i);
        }

        private void DropFruit(float x)
        {
            if(ended || GameplayPaused) return;
            orchardFreeze=0;
            SetFruitCursor(x);
            AddFruit(fruitNext,new Vector2(fruitCursor,FruitRelease),Vector2.down*200);
            PlayGameSound("pop",.6f);
            fruitNext=fruitQueued;
            fruitQueued=random.Next(level.count);
            RefreshOrchardAim();
        }

        private void TickFruit()
        {
            AdvanceOrchard(Time.unscaledDeltaTime);
            if(ended) return;
            if (Input.GetKey(KeyCode.LeftArrow)) SetFruitCursor(fruitCursor-350*Time.unscaledDeltaTime);
            if (Input.GetKey(KeyCode.RightArrow)) SetFruitCursor(fruitCursor+350*Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Space)) DropFruit(fruitCursor);
        }

        private void AimFruit(Vector2 screenPoint)
        {
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(actionField,screenPoint,canvas.worldCamera,out var point))
                SetFruitCursor(point.x);
        }

        private void ReleaseFruit(Vector2 screenPoint)
        {
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(actionField,screenPoint,canvas.worldCamera,out var point))
                DropFruit(point.x);
        }

        private void AdvanceOrchard(float delta)
        {
            if(ended) return;
            if(orchardFreeze>0)
            {
                orchardFreeze=Mathf.Max(0,orchardFreeze-delta);
                return;
            }
            AdvanceOrchardEffects(delta);
            fruitClock+=Mathf.Min(delta,.25f);
            while(fruitClock>=OrchardStep && !ended)
            {
                fruitClock-=OrchardStep;
                SimulateFruit(OrchardStep);
            }
            DrawOrchard();
            if (ended) return;
            orchardSaveIn-=delta;
            if(orchardSaveIn<=0) SaveOrchard();
        }

        private void SimulateFruit(float dt)
        {
            foreach(var f in fruits)
            {
                f.Velocity.y-=980*dt;
                f.Velocity*=1-.1f*dt;
                f.Position+=f.Velocity*dt;
                f.Angle+=f.Spin*dt;
                f.Spin*=1-.45f*dt;
            }

            // Iterative disc contacts allow piles to settle while retaining tangential rolling.
            for(int pass=0;pass<6;pass++)
            {
                for(int i=fruits.Count-1;i>=0;i--)
                {
                    var a=fruits[i];
                    ClampFruit(a);
                    for(int j=i-1;j>=0;j--)
                    {
                        var b=fruits[j];
                        Vector2 d=b.Position-a.Position;
                        float gap=a.Radius+b.Radius;
                        if (d.sqrMagnitude>gap*gap) continue;
                        if(a.Kind==b.Kind)
                        {
                            MergeFruit(i,j);
                            // Both indices disappeared. Restart this contact sweep on the new list.
                            i=fruits.Count;
                            break;
                        }
                        // A perfectly vertical impact is an unstable equilibrium. Break the
                        // symmetry by a fraction of a pixel so repeated taps can roll off.
                        if(Mathf.Abs(d.x)<.01f && Mathf.Abs(a.Velocity.y-b.Velocity.y)>40)
                            d.x=((i+j+a.Kind)%2==0 ? .24f : -.24f);
                        float len=d.magnitude;
                        var n=len>.0001f ? d/len : Vector2.right;
                        float weight=b.Radius/gap;
                        Vector2 correction=n*(gap-len);
                        a.Position-=weight*correction;
                        b.Position+=(1-weight)*correction;
                        a.Landed=b.Landed=true;
                        ResolveFruitContact(a,b,n,weight);
                    }
                }
            }

            bool danger=false;
            foreach(var f in fruits)
            {
                ClampFruit(f);
                if(!f.Landed || f.Position.y+f.Radius<=DangerLine) { f.Danger=0; continue; }
                danger=true;
                f.Danger+=dt;
                if(f.Danger<2f) continue;
                fruitMarker.gameObject.SetActive(false);
                fruitGuide.gameObject.SetActive(false);
                orchardHud.gameObject.SetActive(false);
                PlayerPrefs.DeleteKey(OrchardKey);
                PlayerPrefs.Save();
                Finish($"Score {score}",revive:ReviveOrchard);
                return;
            }
            orchardBlink=danger ? orchardBlink+dt : 0;
        }

        // Normal points from a to b. Mass is proportional to radius and I = m*r*r/2.
        private static void ResolveFruitContact(OrchardFruit a,OrchardFruit b,Vector2 normal,float weight)
        {
            Vector2 relative=(b==null ? Vector2.zero : b.Velocity)-a.Velocity;
            float speed=Vector2.Dot(relative,normal);
            if(speed>=0) return;
            float impulse=-speed*(speed< -42 ? (b==null ? 1.15f : 1.3f) : 1f);
            var tangent=Vector2.Perpendicular(normal);
            float slip=Vector2.Dot(relative,tangent)-a.Spin*a.Radius-(b==null ? 0 : b.Spin*b.Radius);
            float friction=Mathf.Clamp(-slip/3,-.85f*impulse,.85f*impulse);
            Vector2 kick=normal*impulse+tangent*friction;
            a.Velocity-=weight*kick;
            a.Spin-=2*friction*weight/a.Radius;
            if(b==null) return;
            b.Velocity+=(1-weight)*kick;
            b.Spin-=2*friction*(1-weight)/b.Radius;
        }

        private static void ClampFruit(OrchardFruit f)
        {
            float edge=OrchardHalf-f.Radius;
            if(Mathf.Abs(f.Position.x)>edge)
            {
                float side=Mathf.Sign(f.Position.x);
                f.Position.x=side*edge;
                ResolveFruitContact(f,null,Vector2.right*side,1);
                f.Landed=true;
            }
            if(f.Position.y<OrchardFloor+f.Radius)
            {
                f.Position.y=OrchardFloor+f.Radius;
                ResolveFruitContact(f,null,Vector2.down,1);
                f.Landed=true;
            }
        }

        private void MergeFruit(int higher,int lower)
        {
            var a=fruits[higher];
            var b=fruits[lower];
            Vector2 pos=(a.Position+b.Position)*.5f;
            var velocity=(a.Velocity+b.Velocity)*.5f;
            int tier=Mathf.Min(a.Kind+1,OrchardGraphic.Radii.Length-1);
            float radius=OrchardGraphic.Radii[tier];
            RemoveFruit(higher);
            RemoveFruit(lower);
            if(a.Kind<tier)
            {
                pos.x=Mathf.Clamp(pos.x,-OrchardHalf+radius,OrchardHalf-radius);
                AddFruit(tier,pos,velocity);
            }
            int points=(tier+1)*(tier+2)/2;
            score+=points;
            orchardBest=Mathf.Max(orchardBest,score);
            RefreshOrchardScore();
            PlayGameSound("pop", .85f, a.Kind == tier ? .7f : Mathf.Max(.6f, 1.25f - tier * .05f));
            OrchardBurst(pos,radius,points);
        }

        private void ReviveOrchard()
        {
            for(int i=fruits.Count-1;i>=0;i--)
            {
                var f=fruits[i];
                if(f.Position.y>OrchardFloor*.5f)
                {
                    OrchardBurst(f.Position,f.Radius,0);
                    RemoveFruit(i);
                }
                else f.Danger=0;
            }
            orchardBlink=fruitClock=0;
            gamePauseButton.interactable=true;
            fruitMarker.gameObject.SetActive(true);
            fruitGuide.gameObject.SetActive(true);
            orchardHud.gameObject.SetActive(true);
            DrawOrchard();
            SaveOrchard();
        }
    }
}

