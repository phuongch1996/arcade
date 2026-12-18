using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Each fruit is a single cached UI mesh. Rolling only changes its transform.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class OrchardGraphic : MaskableGraphic
    {
        internal static readonly float[] Radii =
            {14.52f,19.36f,24.2f,30.25f,37.51f,45.98f,55.66f,66.55f,79.86f,94.38f,108.9f};
        private static readonly Color[] FruitTints =
        {
            new Color32(255,34,16,255), new Color32(252,248,0,255), new Color32(163,51,255,255),
            new Color32(255,96,0,255), new Color32(52,115,255,255), new Color32(255,170,0,255),
            new Color32(255,83,123,255), new Color32(118,229,0,255), new Color32(255,206,0,255),
            new Color32(0,226,245,255), new Color32(0,195,0,255)
        };
        private static readonly Color LeafTint = new Color32(88,237,0,255);
        private static readonly Color Ink = new Color32(23,23,23,255);
        private int kind;
        private float radius;
        private VertexHelper mesh;

        internal void SetFruit(int value)
        {
            kind=value;
            radius=Radii[value];
            raycastTarget=false;
            rectTransform.sizeDelta=Vector2.one*radius*3.2f;
            SetVerticesDirty();
        }

        internal void SetRing(float size,float alpha)
        {
            kind=-1;
            radius=size;
            raycastTarget=false;
            color=new Color(.88f,.88f,.88f,alpha);
            SetVerticesDirty();
        }

        private static Vector2 Polar(float t) => new(Mathf.Cos(t),Mathf.Sin(t));

        private void Oval(Vector2 center,float rx,float ry,Color tint,float tilt=0)
        {
            int start=mesh.currentVertCount;
            int n=rx>25 ? 56 : 20;
            var u=Polar(tilt);
            var v=Vector2.Perpendicular(u);
            Color edge=tint;
            edge.a=0;
            float feather=Mathf.Min(.82f,Mathf.Min(rx,ry)*.5f);
            mesh.AddVert(center,tint,Vector2.zero);
            for(int i=0;i<=n;i++)
            {
                var p=Polar(i*Mathf.PI*2/n);
                var x=u*p.x;
                var y=v*p.y;
                int k=mesh.currentVertCount;
                mesh.AddVert(center+x*(rx-feather)+y*(ry-feather),tint,Vector2.zero);
                mesh.AddVert(center+x*(rx+feather)+y*(ry+feather),edge,Vector2.zero);
                if(i==0) continue;
                mesh.AddTriangle(start,k-2,k);
                mesh.AddTriangle(k-2,k-1,k);
                mesh.AddTriangle(k-1,k+1,k);
            }
        }

        private void Dot(float x,float y,float size,Color tint) =>
            Oval(new Vector2(x,y)*radius,size*radius,size*radius,tint);

        private void Line(Vector2 a,Vector2 b,float width,Color tint)
        {
            int k=mesh.currentVertCount;
            var offset=Vector2.Perpendicular((b-a).normalized)*(.5f*width);
            mesh.AddVert(a+offset,tint,Vector2.zero);
            mesh.AddVert(b+offset,tint,Vector2.zero);
            mesh.AddVert(b-offset,tint,Vector2.zero);
            mesh.AddVert(a-offset,tint,Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);
            mesh.AddTriangle(k,k+2,k+3);
        }

        private void Leaf(float x,float y,float size)
        {
            var center=new Vector2(x+size*.9f,y+size*.2f)*radius;
            Oval(center,size*radius,size*radius*.55f,LeafTint,.5f);
        }

        private void Crown()
        {
            int k=mesh.currentVertCount;
            foreach(var point in CrownPoints) mesh.AddVert(point*radius,LeafTint,Vector2.zero);
            for(int i=1;i<CrownPoints.Length-1;i++) mesh.AddTriangle(k,k+i,k+i+1);
        }

        private static readonly Vector2[] CrownPoints =
        {
            new(0,.73f),new(-.45f,.72f),new(-.62f,1.18f),new(-.18f,.88f),
            new(0,1.3f),new(.18f,.88f),new(.62f,1.18f),new(.45f,.72f)
        };

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(radius<=0) return;
            mesh=vh;
            float r=radius;
            if(kind<0)
            {
                for(int j=0;j<36;j++)
                    Line(Polar(j*Mathf.PI/18)*r,Polar((j+1)*Mathf.PI/18)*r,3,color);
                mesh=null;
                return;
            }
            Color body=FruitTints[kind];
            float width=Mathf.Max(1.5f,r*.09f);
            if(kind==0)
            {
                for(int j=-2;j<=2;j++)
                {
                    var tip=Polar(Mathf.PI*.5f+j*.42f)*r;
                    Line(tip*.8f,tip*1.04f,width,Ink);
                }
            }
            else if(kind==1 || kind==6)
            {
                Line(new Vector2(.05f,.9f)*r,new Vector2(.38f,1.3f)*r,width,LeafTint*.8f);
                Leaf(.38f,1.3f,.34f);
            }
            else if(kind==2)
                Line(new Vector2(0,.92f)*r,new Vector2(.12f,1.34f)*r,width,LeafTint);

            Oval(Vector2.zero,r,r,Color.Lerp(body,Ink,.3f));
            Oval(Vector2.up*r*.065f,r*.92f,r*.925f,body);
            Oval(Vector2.up*r*.27f,r*.78f,r*.6f,new Color(1,1,1,.09f));
            Patterns(body);
            float eye=Mathf.Max(1.6f,r*.095f);
            for(int side=-1;side<=1;side+=2)
            {
                var p=new Vector2(.34f*side,.08f)*r;
                Oval(p,eye,eye*1.45f,Ink);
                Oval(p+new Vector2(.3f,.3f)*eye,eye*.35f,eye*.35f,new Color(1,1,1,.85f));
                Dot(side*.56f,-.18f,.11f,new Color(.9f,.4f,.64f,.4f));
            }
            Vector2 Smile(float t) => (new Vector2(0,-.1f)+Polar(t)*.22f)*r;
            Vector2 last=Smile(-.5f);
            for(int j=1;j<=12;j++)
            {
                var next=Smile(-.5f-j*(Mathf.PI-1)/12);
                Line(last,next,Mathf.Max(1.5f,r*.06f),Ink);
                last=next;
            }
            Oval(new Vector2(-.43f,.54f)*r,.2f*r,.105f*r,new Color(1,1,1,.6f),.5f);
            mesh=null;
        }

        private void Patterns(Color body)
        {
            var pale=Color.Lerp(body,Color.white,.4f);
            var shade=Color.Lerp(body,Color.black,.18f);
            float r=radius;
            switch(kind)
            {
                case 2:
                    pale.a=.25f;
                    Dot(-.3f,.22f,.3f,pale);
                    Dot(.28f,-.18f,.26f,pale);
                    break;
                case 3:
                    Crown();
                    Dot(-.42f,.1f,.06f,pale); Dot(0,.32f,.06f,pale); Dot(.42f,.1f,.06f,pale);
                    Dot(-.24f,-.28f,.06f,pale); Dot(.24f,-.28f,.06f,pale); Dot(0,-.6f,.06f,pale);
                    break;
                case 4:
                    Dot(.975f,0,.14f,pale); Dot(-.975f,0,.14f,pale);
                    break;
                case 5: Leaf(.1f,.92f,.3f); break;
                case 7:
                    for(int j=-1;j<=1;j++)
                        for(int a=-4;a<4;a++)
                        {
                            var p=new Vector2(j*.45f,-.12f);
                            Line((p+Polar(a*.1f)*.42f)*r,(p+Polar((a+1)*.1f)*.42f)*r,r*.07f,shade);
                        }
                    break;
                case 8:
                    shade.a=.52f;
                    for(int j=-2;j<=2;j++)
                    for(int s=-1;s<=1;s+=2)
                    {
                        var normal=new Vector2(1,s).normalized;
                        float h=j*.35f;
                        var offset=Vector2.Perpendicular(normal)*Mathf.Sqrt(.92f*.92f-h*h);
                        Line((normal*h-offset)*r,(normal*h+offset)*r,r*.065f,shade);
                    }
                    Crown();
                    break;
                case 9: case 10:
                    for(int j=-2;j<=2;j++)
                    {
                        Vector2 Stripe(float a) => new Vector2(j*.35f*Mathf.Cos(a),.9f*Mathf.Sin(a))*r;
                        for(int n=-10;n<10;n++)
                            Line(Stripe(n*.15f),Stripe((n+1)*.15f),r*(kind==9 ? .07f : .13f),shade);
                    }
                    break;
            }
        }
    }
}

