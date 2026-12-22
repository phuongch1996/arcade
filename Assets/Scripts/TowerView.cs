using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Orthographic projection of the same X/Z rectangles used by the hit test.
    // All faces share a single CanvasRenderer, including detached pieces.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class TowerView : MaskableGraphic
    {
        internal const float Height=20;
        internal struct Floor
        {
            internal Vector2 center,size;
            internal int points,combo;
            internal Color tint;
        }

        internal struct Fragment
        {
            internal Floor floor;
            internal int index;
            internal bool alongX;
            internal float direction,age;
        }

        internal readonly List<Floor> floors=new();
        internal readonly List<Fragment> fragments=new();
        internal Floor slider;
        internal Vector2 cameraCenter;
        internal float lift,clock,miss,landing,entry;
        internal bool preview,perfect;
        private Vector2 origin;
        private float scale;
        private static readonly Color ClearBlack=new(0,0,0,0);

        private static Vector2 Project(Vector2 p) => new((p.x-p.y)*.61f,-(p.x+p.y)*.405f);

        private static void Vertex(VertexHelper vh,Vector2 p,Color c) => vh.AddVert(p,c,Vector2.zero);

        private static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color top,Color bottom)
        {
            int n=vh.currentVertCount;
            Vertex(vh,a,top); Vertex(vh,b,top); Vertex(vh,c,bottom); Vertex(vh,d,bottom);
            vh.AddTriangle(n,n+1,n+2);
            vh.AddTriangle(n,n+2,n+3);
        }

        private static void Edge(VertexHelper vh,Vector2 a,Vector2 b,Color tint,float width)
        {
            var outward=Vector2.Perpendicular(b-a).normalized*width;
            var faded=tint;
            faded.a=0;
            Quad(vh,a,b,b+outward,a+outward,tint,faded);
        }

        private static void Face(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color top,Color bottom)
        {
            // Back-face culling also handles the underside of a tumbling offcut.
            if(Vector2.Dot(Vector2.Perpendicular(b-a),c-a)>=0) return;
            Quad(vh,a,b,c,d,top,bottom);
            Edge(vh,a,b,top,1.05f);
            Edge(vh,b,c,(top+bottom)*.5f,1.05f);
            Edge(vh,c,d,bottom,1.05f);
            Edge(vh,d,a,(top+bottom)*.5f,1.05f);
        }

        private Vector2 FloorCenter(Floor f,int index) =>
            origin+scale*(Project(f.center-cameraCenter)+Vector2.up*((index-floors.Count+1)*Height+lift));

        private void Block(VertexHelper vh,Floor f,int index,float angle=0,bool alongX=false,float fall=0)
        {
            Vector2 center=FloorCenter(f,index)-Vector2.up*(fall*scale);
            Vector2 half=f.size*(.5f*scale);
            float depth=index==0 ? rectTransform.rect.height*2 : (Height+.15f)*scale;
            float s=Mathf.Sin(angle),co=Mathf.Cos(angle);
            var x=Project(Vector2.right);
            var z=Project(Vector2.up);
            var y=Vector2.up;
            if(angle!=0)
            {
                var axis=alongX ? x : z;
                var tilted=axis*co-y*s;
                y=y*co+axis*s;
                if(alongX) x=tilted; else z=tilted;
                center+=(y-Vector2.up)*(.5f*depth);
            }

            x*=half.x;
            z*=half.y;
            var a=center-x-z;
            var b=center+x-z;
            var c=center+x+z;
            var d=center-x+z;
            var down=-y*depth;
            Color top=f.tint;
            Color left=Color.Lerp(top,new Color32(52,5,65,255),.28f);
            Color right=Color.Lerp(top,new Color32(151,48,138,255),.16f);
            if(index==0)
            {
                left=new Color32(13,34,66,255);
                right=new Color32(21,57,100,255);
            }
            var shade=Color.Lerp(left,Color.black,.28f);
            Face(vh,d,c,c+down,d+down,left,Color.Lerp(left,Color.black,.07f));
            Face(vh,c,b,b+down,c+down,right,Color.Lerp(right,Color.black,.06f));
            if(angle!=0)
            {
                Face(vh,b,a,a+down,b+down,right,left);
                Face(vh,a,d,d+down,a+down,left,shade);
                Face(vh,a+down,d+down,c+down,b+down,shade,left);
            }
            Face(vh,a,b,c,d,Color.Lerp(top,Color.white,index==0 ? .02f : .1f),top);
        }

        private void ShadowOnTop(VertexHelper vh)
        {
            var support=floors[^1];
            Vector2 low=support.center-support.size*.5f, high=low+support.size;
            // A parallel light projects the moving slab onto the supporting face.
            Vector2 offset=slider.center-support.center;
            Vector2 corner=slider.center-slider.size*.5f-new Vector2(13,11);
            var min=Vector2.Max(low,corner);
            var max=Vector2.Min(high,corner+slider.size);
            var center=FloorCenter(support,floors.Count-1);
            Vector2 At(float x,float z) => center+Project(new Vector2(x,z)-support.center)*scale;
            var shade=new Color(0,.015f,.075f,.46f);
            if(min.x<max.x && min.y<max.y)
                Quad(vh,At(min.x,min.y),At(max.x,min.y),At(max.x,max.y),At(min.x,max.y),shade,shade);

            // Continue the shadow over the near edge when the slab overhangs it.
            float limit=floors.Count==1 ? 126 : Height;
            if(offset.x>0 && offset.x<support.size.x+13)
            {
                float drop=Mathf.Min(limit,offset.x*Height/13);
                float end=Mathf.Max(low.y,high.y-drop*11/Height);
                Vector2 down=Vector2.down*(scale*drop);
                Quad(vh,At(high.x,low.y),At(high.x,high.y),At(high.x,end)+down,At(high.x,low.y)+down,shade,shade);
            }
            if(offset.y>0 && offset.y<support.size.y+11)
            {
                float drop=Mathf.Min(limit,offset.y*Height/11);
                float end=Mathf.Max(low.x,high.x-drop*13/Height);
                Vector2 down=Vector2.down*(scale*drop);
                Quad(vh,At(low.x,high.y),At(high.x,high.y),At(end,high.y)+down,At(low.x,high.y)+down,shade,shade);
            }
        }

        private void FragmentMesh(VertexHelper vh,Fragment cut)
        {
            float t=cut.age;
            var slab=cut.floor;
            var axis=cut.alongX ? Vector2.right : Vector2.up;
            slab.center+=axis*(cut.direction*t*245);
            Block(vh,slab,cut.index,cut.direction*t*(2.45f+t*2.1f),cut.alongX,60*t+1190*t*t);
        }

        private static void Dot(VertexHelper vh,Vector2 center,float radius,Color tint)
        {
            Vector2 a=Vector2.up*radius,b=new Vector2(.866f,.5f)*radius,c=new Vector2(.866f,-.5f)*radius;
            Quad(vh,center+a,center+b,center+c,center-a,tint,tint);
            Quad(vh,center-a,center-b,center-c,center+a,tint,tint);
        }

        private void Atmosphere(VertexHelper vh,float w,float h)
        {
            // Fade to the game's black backdrop before the edge of the viewport.
            Color tint=preview ? new Color32(82,54,194,255) : Color.HSVToRGB(Mathf.Repeat(.51f+clock*.006f,1),.85f,.84f);
            const int columns=18,rows=26;
            for(int j=0;j<=rows;j++)
            {
                float v=(float)j/rows;
                for(int i=0;i<=columns;i++)
                {
                    float u=(float)i/columns;
                    float r=(u-.5f)*(u-.5f)*4+(v-.34f)*(v-.34f)*2.8f;
                    float glow=Mathf.Pow(Mathf.Clamp01(1-r),2)*Mathf.SmoothStep(0,1,v*4);
                    Color shade=Color.Lerp(Color.black,tint,glow*(preview ? .30f : .42f));
                    int n=vh.currentVertCount;
                    Vertex(vh,new Vector2((u-.5f)*w,(v-.5f)*h),shade);
                    if(i==0 || j==0) continue;
                    vh.AddTriangle(n-columns-2,n-1,n);
                    vh.AddTriangle(n-columns-2,n,n-columns-1);
                }
            }
            for(int i=1;i<=53;i++)
            {
                float u=Mathf.Repeat(i*.618034f+.022f*Mathf.Sin(i+clock*.32f),1);
                float v=Mathf.Repeat(.2718f*i+clock*(.027f+i%4*.006f),1);
                float alpha=Mathf.Sin(v*Mathf.PI)*(.32f+.17f*Mathf.Sin(i*4.7f+clock*1.6f));
                Dot(vh,new Vector2((u-.5f)*w,(v-.5f)*h),(.85f+i%5*.83f)*w/696,new Color(.74f,.92f,1,alpha));
            }
        }

        private void LandingEffect(VertexHelper vh)
        {
            if(landing<=0) return;
            var floor=floors[^1];
            float t=1-landing/.48f;
            var c=FloorCenter(floor,floors.Count-1);
            Color tint=perfect ? new Color(1,.88f,.49f,1-t) : new Color(.92f,.98f,1,(1-t)*.65f);
            var half=floor.size*(.5f+t*.12f);
            var a=Project(new Vector2(-half.x,-half.y))*scale;
            var b=Project(new Vector2(half.x,-half.y))*scale;
            if(perfect)
            {
                Edge(vh,c+a,c+b,tint,7); Edge(vh,c+b,c-a,tint,7);
                Edge(vh,c-a,c-b,tint,7); Edge(vh,c-b,c+a,tint,7);
            }
            int count=perfect ? 24 : 9;
            for(int i=0;i<count;i++)
            {
                float angle=i*2*Mathf.PI/count;
                Vector2 direction=new(Mathf.Cos(angle),Mathf.Sin(angle));
                var p=c+Vector2.Scale(direction,new Vector2(half.x,half.y*.68f))*scale;
                p+=scale*(direction*t*(35+13*(i%4))+Vector2.up*t*(110-118*t));
                Dot(vh,p,(1-t)*(2+i%3)*scale,tint);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(floors.Count==0) return;
            float w=rectTransform.rect.width,h=rectTransform.rect.height;
            if(w<=0 || h<=0) return;
            float zoom=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.72f,miss));
            scale=Mathf.Min(w/696,h/725)*(1+zoom*.82f);
            origin=Vector2.up*(h*Mathf.Lerp(-.176f,.018f,zoom)-entry*130*scale);
            Atmosphere(vh,w,h);
            foreach(var cut in fragments) if(cut.direction<0) FragmentMesh(vh,cut);
            // Skip faces already below the viewport, including in very long runs.
            int visible=Mathf.CeilToInt(((origin.y+h*.5f)/scale+lift+330)/Height);
            for(int i=Mathf.Max(0,floors.Count-1-visible);i<floors.Count;i++)
            {
                var f=floors[i];
                if(FloorCenter(f,i).y+100*scale< -h*.5f) continue;
                Block(vh,f,i);
            }
            if(miss<=0)
            {
                ShadowOnTop(vh);
                Block(vh,slider,floors.Count);
            }
            foreach(var cut in fragments) if(cut.direction>0) FragmentMesh(vh,cut);
            LandingEffect(vh);
            var lower=new Vector2(-w*.5f,-h*.5f);
            var upper=lower+Vector2.up*(h*.11f);
            Quad(vh,upper,upper+Vector2.right*w,lower+Vector2.right*w,lower,ClearBlack,Color.black);
        }
    }
}
