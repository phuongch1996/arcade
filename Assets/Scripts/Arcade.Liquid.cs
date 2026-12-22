using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int tubeCapacity, selectedTube, liquidBest;
        private List<int>[] tubes;
        private RectTransform liquidRoot;
        private LiquidView[] bottles;
        private LiquidSave liquidResume;
        private Image waterStream;
        private readonly Queue<(int from,int to,int amount)> pourQueue = new();
        private float pourClock, liquidFinishDelay;
        private bool pouring;
        private readonly Image[] drops=new Image[8];

        private static readonly Color[] Water =
        {
            new Color32(0,209,232,255), new Color32(255,64,92,255), new Color32(255,221,0,255),
            new Color32(35,90,248,255), new Color32(57,214,82,255), new Color32(255,132,20,255),
            new Color32(159,52,245,255), new Color32(170,225,12,255), new Color32(249,79,222,255),
            new Color32(31,146,103,255), new Color32(151,186,255,255), new Color32(147,40,59,255),
            new Color32(255,187,139,255)
        };

        [Serializable] private class LiquidSave { public int[] cells; public int moves; }
        private static string LiquidKey(int difficulty) => "liquid.v2."+difficulty;
        private static bool SortedTube(List<int> t,int capacity) => TopRun(t)==capacity;

        private void SaveLiquid()
        {
            if(!inGame || current!=Game.LiquidSort || level==null || ended || LiquidWon()) return;
            var save=new LiquidSave {moves=puzzleMoves,cells=new int[tubes.Length*tubeCapacity]};
            for(int i=0;i<tubes.Length;i++)
                for(int j=0;j<tubes[i].Count;j++) save.cells[i*tubeCapacity+j]=tubes[i][j]+1;
            PlayerPrefs.SetString(LiquidKey(levelIndex),JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        private LiquidSave ReadLiquid(int index)
        {
            var preset=levelSets[Game.LiquidSort][index];
            string json=PlayerPrefs.GetString(LiquidKey(index));
            if(string.IsNullOrEmpty(json)) return null;
            LiquidSave data;
            try { data=JsonUtility.FromJson<LiquidSave>(json); }
            catch(ArgumentException) { return null; }
            if(data?.cells?.Length!=preset.rows*preset.columns || data.moves<0) return null;
            var counts=new int[preset.columns-1];
            foreach(int c in data.cells)
            {
                if(c<0 || c>=counts.Length) return null;
                counts[c]++;
            }
            return counts.Skip(1).All(c=>c==preset.rows) ? data : null;
        }

        private void ShowLiquidOptions()
        {
            body.gameObject.SetActive(false);
            int index=Mathf.Clamp(PlayerPrefs.GetInt("liquid.mode"),0,2);
            var panel=BeatBox(gameViewport,"Liquid options",0,0,480,270,DotBackground).rectTransform;
            liquidRoot=panel;
            panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
            panel.anchoredPosition=Vector2.zero;
            BeatText(panel,"Liquid Sort",12,5,456,62,37);
            var resume=SetupAction(panel,177,70,32,"Continue",paired:true);
            var start=SetupAction(panel,177,70,32,paired:true);
            HeadShadow(resume);
            HeadShadow(start);
            LiquidSave saved=null;
            void Begin(bool load)
            {
                PlayerPrefs.SetInt("liquid.mode",index);
                liquidResume=load ? saved : null;
                BeginLevel(Game.LiquidSort,index,seedSource.Next());
            }
            var button=BeatClick(resume,()=>Begin(true));
            BeatClick(start,()=>Begin(false));
            void Select(int n)
            {
                index=n;
                saved=ReadLiquid(n);
                button.interactable=saved!=null;
            }
            BeatRange(panel,"Difficulty",84,340,0,2,index,Select);
            Select(index);
        }

        private void FitCenteredBoard(RectTransform root,float maxScale=1f,float bottomInset=0)
        {
            if(!root || root.parent!=gameViewport) return;
            Vector2 area=gameViewport.rect.size;
            area.y-=bottomInset;
            if(area.x<=0 || area.y<=0) return;
            float scale=Mathf.Min(maxScale,Mathf.Min(area.x/root.sizeDelta.x,area.y/root.sizeDelta.y));
            root.localScale=Vector3.one*scale;
            float room=Mathf.Max(0,(area.y-root.sizeDelta.y*scale)*.5f);
            float center=gameViewport.InverseTransformPoint(page.TransformPoint(page.rect.center)).y;
            root.anchoredPosition=Vector2.up*Mathf.Clamp(center,bottomInset*.5f-room,bottomInset*.5f+room);
        }

        private bool LiquidWon() => tubes.All(t=>t.Count==0 || SortedTube(t,tubeCapacity));
        private bool CanPour(int a,int b) => a!=b && tubes[a].Count>0 && tubes[b].Count<tubeCapacity &&
            (tubes[b].Count==0 || tubes[a][^1]==tubes[b][^1]);

        // Search only for a witness. Reject expensive deals instead of making the player wait.
        private bool HasLiquidSolution(HashSet<string> seen,int depth)
        {
            if(LiquidWon()) return true;
            if(depth>120 || seen.Count>=500) return false;
            var state=new char[tubeCapacity*tubes.Length];
            for(int i=0;i<tubes.Length;i++)
                for(int j=0;j<tubes[i].Count;j++) state[i*tubeCapacity+j]=(char)(1+tubes[i][j]);
            if(!seen.Add(new string(state))) return false;
            for(int empty=0;empty<=1;empty++)
            for(int a=0;a<tubes.Length;a++)
            {
                int run=TopRun(tubes[a]);
                if(run==0 || run==tubeCapacity || (empty==1 && run==tubes[a].Count)) continue;
                for(int b=0;b<tubes.Length;b++)
                {
                    if((tubes[b].Count==0)!=(empty==1) || !CanPour(a,b)) continue;
                    int count=Math.Min(run,tubeCapacity-tubes[b].Count);
                    Pour(a,b,count);
                    bool ok=HasLiquidSolution(seen,depth+1);
                    Pour(b,a,count);
                    if(ok) return true;
                    if(seen.Count>=500) return false;
                    if(empty==1) break;
                }
            }
            return false;
        }

        private void DealLiquid()
        {
            int colors=level.columns-2;
            int[] deck=Enumerable.Range(0,colors*tubeCapacity).Select(i=>i%colors).ToArray();
            for(int attempt=0;attempt<24;attempt++)
            {
                Shuffle(deck);
                for(int i=0;i<colors;i++)
                {
                    tubes[i].Clear();
                    for(int j=0;j<tubeCapacity;j++) tubes[i].Add(deck[i*tubeCapacity+j]);
                }
                if(!tubes.Any(t=>SortedTube(t,tubeCapacity)) && HasLiquidSolution(new HashSet<string>(),0)) return;
            }
            // A cyclic top layer always unwinds using one empty tube.
            for(int i=0;i<colors;i++)
            {
                tubes[i].Clear();
                for(int j=1;j<tubeCapacity;j++) tubes[i].Add(i);
                tubes[i].Add((i+1)%colors);
            }

        }

        private sealed class LiquidView
        {
            public RectTransform root;
            public Vector2 home;
            public Image lip;
            public Image[] bands;
            public List<int> visible=new();
        }

        private const float GlassWidth=96, Band=51;
        private float GlassHeight => Band*tubeCapacity+6;

        private void StartLiquid()
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            selectedTube=-1;
            pouring=false;
            liquidFinishDelay=0;
            pourQueue.Clear();
            pourClock=0;
            tubeCapacity=level.rows;
            tubes=Enumerable.Range(0,level.columns).Select(i=>new List<int>(tubeCapacity)).ToArray();
            puzzleMoves=liquidResume?.moves ?? 0;
            if(liquidResume==null) DealLiquid();
            else for(int i=0;i<liquidResume.cells.Length;i++)
                if(liquidResume.cells[i]>0) tubes[i/tubeCapacity].Add(liquidResume.cells[i]-1);
            liquidResume=null;
            liquidBest=PlayerPrefs.GetInt(LevelScoreKey());
            int cols=level.columns==6 ? 3 : 5;
            int rows=level.columns/cols;
            float pitch=GlassHeight+45;
            liquidRoot=Element("Liquid board",gameViewport);
            liquidRoot.anchorMin=liquidRoot.anchorMax=liquidRoot.pivot=Vector2.one*.5f;
            liquidRoot.sizeDelta=new Vector2(646,rows*pitch+40);
            bottles=new LiquidView[tubes.Length];
            for(int i=0;i<tubes.Length;i++)
            {
                int index=i;
                var v=bottles[i]=new LiquidView();
                v.home=new Vector2((i%cols-(cols-1)*.5f)*129,((rows-1)*.5f-i/cols)*pitch);
                v.root=Element("Glass "+i,liquidRoot);
                v.root.anchorMin=v.root.anchorMax=v.root.pivot=Vector2.one*.5f;
                v.root.sizeDelta=new Vector2(GlassWidth,GlassHeight);
                v.root.anchoredPosition=v.home;
                v.lip=BeatBox(v.root,"Lip",7,-16,82,11,Color.white);
                var edge=BeatBox(v.root,"Outline",0,0,GlassWidth,GlassHeight,Color.white);
                var inside=BeatBox(edge.transform,"Water",2,2,GlassWidth-4,GlassHeight-4,new Color32(37,37,37,255));
                edge.pixelsPerUnitMultiplier=inside.pixelsPerUnitMultiplier=.65f;
                inside.gameObject.AddComponent<Mask>();
                v.bands=new Image[tubeCapacity];
                for(int j=0;j<tubeCapacity;j++)
                {
                    var layer=BeatBox(inside.transform,"Layer",0,0,GlassWidth-4,Band,Color.white);
                    layer.sprite=null;
                    v.bands[j]=layer;
                }
                v.visible.AddRange(tubes[i]);
                DrawBottle(v,v.visible.Count);
                var hit=BeatBox(liquidRoot,"Tube "+i,0,0,124,GlassHeight+32,Color.clear);
                hit.rectTransform.anchorMin=hit.rectTransform.anchorMax=hit.rectTransform.pivot=Vector2.one*.5f;
                hit.rectTransform.anchoredPosition=v.home+Vector2.up*6;
                hit.sprite=null;
                BeatClick(hit,()=>TapTube(index), clickSound:false);
            }
            waterStream=BeatBox(liquidRoot,"Stream",0,0,9,0,Color.white);
            waterStream.sprite=null;
            var line=waterStream.rectTransform;
            line.anchorMin=line.anchorMax=Vector2.one*.5f;
            line.pivot=new Vector2(.5f,1);
            waterStream.enabled=false;
            for(int i=0;i<drops.Length;i++)
            {
                var drop=Art(waterStream.transform,"UI/circle_96");
                drop.rectTransform.anchorMin=drop.rectTransform.anchorMax=new Vector2(.5f,0);
                drop.enabled=false;
                drops[i]=drop;
            }
            tick=TickLiquid;
            MarkTubes();
            SaveLiquid();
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


        private void DrawBottle(LiquidView v,float volume)
        {
            for(int j=0;j<tubeCapacity;j++)
            {
                var image=v.bands[j];
                float h=Mathf.Clamp01(volume-j)*Band;
                image.enabled=h>0 && j<v.visible.Count;
                if(!image.enabled) continue;
                image.color=Water[v.visible[j]];
                BeatPlace(image.rectTransform,0,GlassHeight-4-j*Band-h,GlassWidth-4,h+.45f);
            }
        }

        private void MarkTubes()
        {
            SetGameStatus(puzzleMoves.ToString(),"Best "+(liquidBest==0 ? "—" : liquidBest.ToString()));
            for(int i=0;i<tubes.Length;i++)
            {
                bool active=i==selectedTube;
                var v=bottles[i];
                v.lip.color=active ? Gold : selectedTube>=0 && CanPour(selectedTube,i) ? SlideBlue : Color.white;
                v.root.localScale=Vector3.one*(active ? 1.08f : 1);
            }
        }

        private void TapTube(int index)
        {
            if(ended || GameplayPaused || LiquidWon() || index<0 || index>=tubes.Length) return;
            int from=selectedTube;
            if(from>=0 && CanPour(from,index))
            {
                int amount=Math.Min(TopRun(tubes[from]),tubeCapacity-tubes[index].Count);
                Pour(from,index,amount);
                pourQueue.Enqueue((from,index,amount));
                selectedTube=-1;
                puzzleMoves++;
            }
            else selectedTube=from==index || tubes[index].Count==0 ? -1 : index;
            MarkTubes();
        }

        private void TickLiquid() => AdvanceLiquid(Time.unscaledDeltaTime);

        private void AdvanceLiquid(float dt)
        {
            if(liquidFinishDelay>0)
            {
                liquidFinishDelay-=dt;
                if(liquidFinishDelay<=0)
                {
                    score=puzzleMoves;
                    PlayerPrefs.DeleteKey(LiquidKey(levelIndex));
                    PlayerPrefs.Save();
                    Finish("Victory",true);
                }
                return;
            }
            if(pourQueue.Count==0) return;
            var (from,to,count)=pourQueue.Peek();
            var src=bottles[from];
            var dst=bottles[to];
            if(!pouring)
            {
                pouring=true;
                src.root.SetAsLastSibling();
                waterStream.transform.SetAsLastSibling();
                src.root.localScale=Vector3.one;
                int color=src.visible[^1];
                waterStream.color=Water[color];
                for(int j=0;j<count;j++) dst.visible.Add(color);
                PlayGameSound("fill");
            }
            pourClock+=dt;
            float duration=.22f+.13f*count;
            float progress=Mathf.Clamp01((pourClock-.23f)/duration);
            float back=Mathf.Clamp01((pourClock-.23f-duration)/.24f);
            float lift=Mathf.SmoothStep(0,1,pourClock/.23f)-Mathf.SmoothStep(0,1,back);
            float sign=dst.home.x>0 ? 1 : -1;
            float angle=-sign*Mathf.Lerp(36,73,progress);
            Vector2 mouth=dst.home+Vector2.up*(GlassHeight*.5f+51);
            Vector2 tilt=Quaternion.Euler(0,0,angle)*new Vector3(sign*37,GlassHeight*.5f+4,0);
            src.root.anchoredPosition=Vector2.Lerp(src.home,mouth-tilt,lift);
            src.root.localRotation=Quaternion.Euler(0,0,angle*lift);
            float amount=count*progress;
            DrawBottle(src,src.visible.Count-amount);
            DrawBottle(dst,dst.visible.Count-count+amount);
            waterStream.enabled=progress>0 && progress<1;
            waterStream.rectTransform.anchoredPosition=mouth;
            waterStream.rectTransform.sizeDelta=new Vector2(9,GlassHeight+51-(dst.visible.Count-count+amount)*Band);
            for(int i=0;i<drops.Length;i++)
            {
                var drop=drops[i];
                drop.enabled=waterStream.enabled;
                if(!drop.enabled) continue;
                float t=Mathf.Repeat(progress*2.5f+i*.37f,1);
                drop.color=waterStream.color;
                drop.rectTransform.anchoredPosition=new Vector2((i%2==0?1:-1)*t*(18+i*2),t*(76-88*t));
                drop.rectTransform.sizeDelta=Vector2.one*(7-5*t);
            }
            if(back<1) return;
            pouring=false;
            src.visible.RemoveRange(src.visible.Count-count,count);
            pourClock=0;
            pourQueue.Dequeue();
            MarkTubes();
            if(pourQueue.Count==0 && LiquidWon()) liquidFinishDelay=.35f;
        }
    }
}
