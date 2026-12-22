using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Small procedural silhouettes retain crisp edges at every canvas scale.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BoardGraphic : MaskableGraphic
    {
        internal float start, span=360, thickness;

        private void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            int n=vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero);
            vh.AddVert(b,color,Vector2.zero);
            vh.AddVert(c,color,Vector2.zero);
            vh.AddVert(d,color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);
            vh.AddTriangle(n,n+2,n+3);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float w=rectTransform.rect.width*.5f;
            int sides=Mathf.Max(2,Mathf.CeilToInt(span*.65f));
            Vector2 Unit(int i)
            {
                float a=(start+span*i/sides)*Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            Vector2 v=Unit(0);
            for(int i=1;i<=sides;i++)
            {
                var next=Unit(i);
                Quad(vh,v*w,next*w,next*(w-thickness),v*(w-thickness));
                v=next;
            }
        }
    }

    public sealed partial class Arcade
    {
        private BoardGraphic GraphicArc(string name,Color tint,float w,float h,float x,float y,float thickness=0)
        {
            var r=Element(name,actionField);
            r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,y);
            var g=r.gameObject.AddComponent<BoardGraphic>();
            g.raycastTarget=false;
            g.thickness=thickness;
            g.color=tint;
            return g;
        }
    }
}
