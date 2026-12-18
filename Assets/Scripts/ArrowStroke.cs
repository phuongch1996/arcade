using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // One continuous stroke per path, with a rounded tail and a solid directional tip.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ArrowStroke : MaskableGraphic
    {
        public List<Vector2> points;
        public float weight, tipWidth, tipLength;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (points != null && points.Count > 1) Stroke(mesh, points, color);
        }

        private void Stroke(VertexHelper mesh, IList<Vector2> line, Color32 tint)
        {
            var forward = (line[0] - line[1]).normalized;
            var side = new Vector2(-forward.y, forward.x);
            var tip = line[0] + forward * (tipLength * .5f);
            var neck = tip - forward * tipLength;
            var wing = side * (tipWidth * .5f);
            int start = mesh.currentVertCount;
            mesh.AddVert(tip, tint, Vector2.zero);
            mesh.AddVert(neck + wing, tint, Vector2.zero);
            mesh.AddVert(neck - wing, tint, Vector2.zero);
            mesh.AddTriangle(start, start+1, start+2);
            var from = neck + forward * (weight * .15f);
            float radius = weight * .5f;
            for (int i=1; i<line.Count; i++)
            {
                var to = line[i];
                bool last = i == line.Count-1;
                if (!last && (to-from).normalized == (line[i+1]-to).normalized) continue;
                float bend = last ? 0 : Mathf.Min(weight, Mathf.Min((to-from).magnitude,(line[i+1]-to).magnitude)*.45f);
                var entry = Vector2.MoveTowards(to,from,bend);
                var exit = last ? to : Vector2.MoveTowards(to,line[i+1],bend);
                Section(mesh, from, entry, radius, tint);
                var prev = entry;
                if (!last)
                {
                    for(int j=1;j<=6;j++)
                    {
                        float t = j/6f;
                        var p = Vector2.Lerp(Vector2.Lerp(entry,to,t),Vector2.Lerp(to,exit,t),t);
                        Section(mesh,prev,p,radius,tint);
                        prev=p;
                    }
                }
                from = exit;
            }
            Cap(mesh,line[^1],weight*.20f,new Color32(255,255,255,tint.a));

        }

        private static void Section(VertexHelper mesh, Vector2 a, Vector2 b, float radius, Color32 tint)
        {
            var v=(b-a).normalized;
            var offset=new Vector2(-v.y,v.x)*radius;
            int k=mesh.currentVertCount;
            mesh.AddVert(a+offset,tint,Vector2.zero);
            mesh.AddVert(b+offset,tint,Vector2.zero);
            mesh.AddVert(b-offset,tint,Vector2.zero);
            mesh.AddVert(a-offset,tint,Vector2.zero);
            mesh.AddTriangle(k,k+1,k+2);
            mesh.AddTriangle(k,k+2,k+3);
            Cap(mesh,b,radius,tint);
        }

        internal static void Cap(VertexHelper mesh, Vector2 p, float radius, Color32 tint)
        {
            int k=mesh.currentVertCount;
            mesh.AddVert(p,tint,Vector2.zero);
            for (int i=0;i<=16;i++)
            {
                float angle=i*Mathf.PI/8;
                mesh.AddVert(p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,tint,Vector2.zero);
                if(i>0) mesh.AddTriangle(k,k+i,k+i+1);
            }
        }
    }
}


