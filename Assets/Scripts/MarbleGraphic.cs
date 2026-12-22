using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // A narrow, transparent fringe on each contour keeps the art smooth on
    // overlay canvases, where hardware MSAA is not always available.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class MarbleGraphic : MaskableGraphic
    {
        internal enum Part { Rail, Orb, Launcher, Tunnel, Sight }
        internal Part part;
        internal Vector2[] points;
        internal float width;

        private const float Fringe=1.25f;

        private static Color Fade(Color c)
        {
            c.a=0;
            return c;
        }

        private static void Point(VertexHelper vh,Vector2 position,Color tint) =>
            vh.AddVert(position,tint,Vector2.zero);

        private static void Quad(VertexHelper vh,int a,int b,int c,int d)
        {
            vh.AddTriangle(a,b,c);
            vh.AddTriangle(a,c,d);
        }

        private static void Oval(VertexHelper vh,Vector2 center,float x,float y,Color tint,
            float tilt=0,float shading=0)
        {
            int count=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(x,y)*1.6f),16,64);
            int start=vh.currentVertCount;
            float rad=tilt*Mathf.Deg2Rad;
            Vector2 dx=new(Mathf.Cos(rad),Mathf.Sin(rad)),dy=new(-dx.y,dx.x);
            Point(vh,center,tint);
            for(int i=0;i<=count;i++)
            {
                float a=i*(2*Mathf.PI/count);
                var u=dx*Mathf.Cos(a);
                var v=dy*Mathf.Sin(a);
                Vector2 p=center+u*x+v*y;
                var edge=(u+v)*(Fringe*.5f);
                var fill=Color.Lerp(tint,Color.black,Mathf.Max(0,-(u+v).y)*shading);
                Point(vh,p-edge,fill);
                Point(vh,p+edge,Fade(fill));
                if(i==0) continue;
                int n=start+2*i+1;
                vh.AddTriangle(start,n-2,n);
                Quad(vh,n-2,n-1,n+1,n);
            }
        }

        private static void Disc(VertexHelper vh,Vector2 center,float radius,Color tint) =>
            Oval(vh,center,radius,radius,tint);

        private void Ball(VertexHelper vh)
        {
            float r=rectTransform.rect.width*.5f;
            // Dark edges separate adjacent marbles even in a single-color run.
            Disc(vh,Vector2.zero,r,Color.Lerp(color,Color.black,.32f));
            Oval(vh,Vector2.up*(r*.035f),r*.84f,r*.84f,color,0,.095f);
            if(r>14)
                Oval(vh,new Vector2(-.35f,.45f)*r,r*.19f,r*.095f,Color.Lerp(color,Color.white,.52f),38);
        }

        private void Strip(VertexHelper vh,Vector2 p,Vector2 normal,float radius,int first)
        {
            int i=vh.currentVertCount;
            var inside=normal*(radius-Fringe*.5f);
            var outside=normal*(radius+Fringe*.5f);
            Point(vh,p-outside,Fade(color));
            Point(vh,p-inside,color);
            Point(vh,p+inside,color);
            Point(vh,p+outside,Fade(color));
            if(i==first) return;
            for(int j=i;j<i+3;j++) Quad(vh,j-4,j-3,j+1,j);
        }

        private void Rail(VertexHelper vh)
        {
            if(points==null || points.Length<2) return;
            float r=width*.5f;
            var previous=points[0];
            Vector2 heading=Vector2.zero;
            int first=vh.currentVertCount;
            for(int i=1;i<points.Length;i++)
            {
                var next=points[i]-previous;
                if(next.sqrMagnitude<.0001f) continue;
                next.Normalize();
                var tangent=(heading+next).normalized;
                float correction=Mathf.Max(.75f,Vector2.Dot(next,tangent));
                Strip(vh,previous,Vector2.Perpendicular(tangent)/correction,r,first);
                previous=points[i];
                heading=next;
            }
            Strip(vh,previous,Vector2.Perpendicular(heading),r,first);
            Disc(vh,points[0],r,color);
            Disc(vh,previous,r,color);
        }

        private static void Launcher(VertexHelper vh)
        {
            // Top-down tree frog. Its eyes frame the active ball, while the
            // smaller reserve sits in the circular marking on its back.
            Color ink=new Color32(24,33,47,255), foot=new Color32(49,70,91,255);
            Color body=new Color32(85,116,137,255), brow=new Color32(120,163,175,255);
            Color pupil=new Color32(15,29,43,255);
            for(int side=-1;side<=1;side+=2)
            {
                var haunch=new Vector2(35*side,-19);
                Oval(vh,haunch,17,30,ink,-31*side);
                Oval(vh,haunch,13,26,foot,-31*side);
                var heel=new Vector2(24*side,-43);
                Oval(vh,heel,21,9,ink,5*side);
                Oval(vh,heel,18,6,body,5*side);
            }
            Oval(vh,Vector2.zero,44,47,ink);
            Oval(vh,new Vector2(0,1),40,42,body,0,.3f);
            Oval(vh,new Vector2(0,17),36,23,brow);
            Disc(vh,new Vector2(0,-10),20,foot);
            Disc(vh,new Vector2(0,-10),17,ink);
            for(int side=-1;side<=1;side+=2)
            {
                var eye=new Vector2(28*side,28);
                Disc(vh,eye,17,ink);
                Disc(vh,eye,14,brow);
                Disc(vh,eye,10,new Color32(232,250,249,255));
                Disc(vh,eye+new Vector2(-side*1.5f,2),6.9f,pupil);
                Disc(vh,eye+new Vector2(-side*1.5f-2,5),2.4f,Color.white);
                Disc(vh,new Vector2(6*side,26),2.3f,foot);
            }
        }

        private void Tunnel(VertexHelper vh)
        {
            Disc(vh,Vector2.zero,23,color);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                Vector2 u=new(Mathf.Cos(a),Mathf.Sin(a));
                Oval(vh,u*15,10.5f,5,Color.Lerp(color,Color.white,.22f),i*60+41);
            }
            Disc(vh,Vector2.zero,14,new Color32(12,15,23,255));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            switch(part)
            {
                case Part.Rail: Rail(vh); break;
                case Part.Orb: Ball(vh); break;
                case Part.Launcher: Launcher(vh); break;
                case Part.Tunnel: Tunnel(vh); break;
                case Part.Sight:
                    Strip(vh,Vector2.zero,Vector2.right,width*.5f,0);
                    Strip(vh,Vector2.up*rectTransform.rect.height,Vector2.right,width*.5f,0);
                    break;
            }
        }
    }
}
