using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // The dotted background is static. The body mesh updates on cell changes
    // and during the short opening, food and collision effects.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SnakeGraphic : MaskableGraphic
    {
        internal const float PopDuration = .19f;
        private const float EntryLead = 14f/60, SegmentDelay = .047f;
        internal const float EntryTail = 4*SegmentDelay+PopDuration-EntryLead;
        private int columns, rows, food, lastHead = -1, biteCell;
        private float unit, entry, bite, collapse;
        private List<int> cells;
        private static readonly Color32 Edge = new(201,151,7,255);
        private static readonly Color32 Gold = new(255,211,23,255);
        private static readonly Color32 Eye = new(26,20,54,255);

        public void Init(int width,int height,float step,List<int> body)
        {
            columns = width;
            rows = height;
            unit = step;
            cells = body;
            raycastTarget = false;
        }

        public void Render(int target,float entryTime,int eatenAt,float biteRemaining,float collapseProgress)
        {
            if (cells[0]==lastHead && food==target && entry==entryTime && biteCell==eatenAt &&
                bite==biteRemaining && collapse==collapseProgress) return;
            lastHead=cells[0];
            food=target;
            entry=entryTime;
            biteCell=eatenAt;
            bite=biteRemaining;
            collapse=collapseProgress;
            SetVerticesDirty();
        }

        private Vector2 Center(int i) =>
            new Vector2(i%columns - (columns-1)*.5f,(rows-1)*.5f - i/columns)*unit;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (cells == null)
            {
                Color32 blue = new(24,110,174,255);
                for (int y=0; y<=rows; y++)
                    for (int x=0; x<=columns; x++)
                    {
                        if ((x==0 || x==columns) && (y==0 || y==rows)) continue;
                        ArrowStroke.Cap(mesh,new Vector2(x-columns*.5f,rows*.5f-y)*unit,unit*.083f,blue);
                    }
                return;
            }
            if (collapse>=1 || cells.Count<2 || entry>EntryLead) return;
            if (collapse<0 && food>=0 && entry<=0)
            {
                Vector2 fruit = Center(food);
                float r = unit*.49f;
                ArrowStroke.Cap(mesh,fruit,r,new Color32(192,53,108,255));
                ArrowStroke.Cap(mesh,fruit+Vector2.up*r*.06f,r*.78f,new Color32(246,105,163,255));
                ArrowStroke.Cap(mesh,fruit+new Vector2(-.28f,.32f)*r,r*.13f,new Color32(255,192,222,255));
            }
            for (int i=0;i<cells.Count;i++)
            {
                float scale=SegmentScale(i);
                if (scale<.01f) continue;
                DrawSegment(mesh,i,scale);
            }
        }

        private static float Pop(float age)
        {
            if (age<0 || age>=PopDuration) return 1;
            // Contract briefly, then overshoot and settle. Even on an exact
            // step boundary the segment stays visible throughout the pulse.
            const float squeeze = 1f/60, minimum = 1f/3;
            if (age<squeeze) return Mathf.Lerp(1,minimum,age/squeeze);
            float t=(age-squeeze)/(PopDuration-squeeze)-1;
            return 1+(1-minimum)*t*t*(3*t+2);
        }

        private float SegmentScale(int index)
        {
            if (collapse>=0)
            {
                float t=Mathf.Clamp01(2*collapse-(float)index/(cells.Count-1));
                return 1-t*t*t;
            }
            if (bite>0 && cells[index]==biteCell) return Pop(PopDuration-bite);
            if (entry>-EntryTail && index<5) return Pop(EntryLead-entry-index*SegmentDelay);
            return 1;
        }

        // Each cell owns its half of both connecting strips. A segment can
        // shrink independently without pulling either neighbour off the grid.
        private void DrawSegment(VertexHelper mesh,int i,float scale)
        {
            Vector2 center=Center(cells[i]);
            Vector2 ahead=i==0 ? Vector2.zero : (Center(cells[i-1])-center)/unit;
            Vector2 behind=i==cells.Count-1 ? Vector2.zero : (Center(cells[i+1])-center)/unit;
            float half=unit*.5f*scale;
            bool tail=i==cells.Count-1;
            bool straight=i>0 && !tail && ahead == -behind;
            for (int layer=0;layer<2;layer++)
            {
                Color32 color=layer==0 ? Edge : Gold;
                float radius=half*(layer==0 ? 1 : .73f);
                float tip=tail ? radius*.35f : radius;
                if (!straight) ArrowStroke.Cap(mesh,center,tip,color);
                if (i>0) Strip(mesh,center,ahead,half,tip,radius,color);
                if (!tail) Strip(mesh,center,behind,half,radius,radius,color);
            }
            if (i!=0 || scale<.45f) return;
            Vector2 side=new(-behind.y,behind.x);
            for (int k=-1;k<=1;k+=2)
            {
                Vector2 eye=center+(side*(k*.43f)-behind*.14f)*half;
                ArrowStroke.Cap(mesh,eye,half*.205f,Eye);
                ArrowStroke.Cap(mesh,eye+Vector2.up*half*.065f,half*.064f,Color.white);
            }
        }

        private static void Strip(VertexHelper mesh,Vector2 center,Vector2 direction,float length,
            float start,float end,Color32 color)
        {
            Vector2 side=new(-direction.y,direction.x);
            Vector2 edge=center+direction*length;
            int n=mesh.currentVertCount;
            mesh.AddVert(center+side*start,color,Vector2.zero);
            mesh.AddVert(edge+side*end,color,Vector2.zero);
            mesh.AddVert(edge-side*end,color,Vector2.zero);
            mesh.AddVert(center-side*start,color,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }
    }
}
