using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Draw and hit-test the same projected parallelogram, including the slanted edges.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BeatFace : MaskableGraphic, IPointerDownHandler
    {
        private Vector2 u,v;
        public System.Action Press;

        public void Configure(Vector2 horizontal,Vector2 vertical)
        {
            u=horizontal*.5f;
            v=vertical*.5f;
            rectTransform.sizeDelta=new Vector2(Mathf.Abs(horizontal.x)+Mathf.Abs(vertical.x),
                Mathf.Abs(horizontal.y)+Mathf.Abs(vertical.y));
            SetVerticesDirty();
        }

        private float fill;
        public void Sweep(float progress)
        {
            if(Mathf.Approximately(fill,progress))return;
            fill=progress;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            vh.AddVert(-u-v,color,Vector2.zero);
            vh.AddVert(u-v,color,Vector2.right);
            vh.AddVert(u+v,color,Vector2.one);
            vh.AddVert(-u+v,color,Vector2.up);
            vh.AddTriangle(0,1,2);
            vh.AddTriangle(0,2,3);
            if(fill<=0)return;
            var tint=new Color32(43,174,192,255);
            var edge=Vector2.Lerp(v,-v,fill);
            vh.AddVert(-u+v,tint,Vector2.zero);
            vh.AddVert(u+v,tint,Vector2.right);
            vh.AddVert(u+edge,tint,Vector2.one);
            vh.AddVert(-u+edge,tint,Vector2.up);
            vh.AddTriangle(4,5,6);
            vh.AddTriangle(4,6,7);
        }

        public override bool Raycast(Vector2 screen,Camera camera)
        {
            if(!base.Raycast(screen,camera) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,camera,out var p))return false;
            float area=Mathf.Abs(u.x*v.y-u.y*v.x);
            return Mathf.Abs(p.x*v.y-p.y*v.x)<=area && Mathf.Abs(p.y*u.x-p.x*u.y)<=area;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if(data.button==PointerEventData.InputButton.Left)Press?.Invoke();
        }
    }
}
