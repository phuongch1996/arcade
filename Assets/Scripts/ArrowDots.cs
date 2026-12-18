using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // A single non-interactive layer behind the moving arrows.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ArrowDots : MaskableGraphic
    {
        private const float GlowDuration = .19f;
        private static readonly Color Rest = new Color32(229, 138, 36, 255);
        private static readonly Color Flash = new Color32(255, 241, 165, 255);
        private Vector2[] centers;
        private float[] glowEnd;
        private float radius, now, lastGlow;

        public void Init(Vector2[] positions, float cell)
        {
            raycastTarget = false;
            centers = positions;
            radius = Mathf.Min(cell * .13f, 5f);
            glowEnd = new float[centers.Length];
            System.Array.Fill(glowEnd, -1f);
        }

        public bool Visible(int cell) => glowEnd[cell] >= 0;

        public void Reveal(int cell, float time, bool animate = true)
        {
            glowEnd[cell] = animate ? time + GlowDuration : 0;
            lastGlow = Mathf.Max(lastGlow, glowEnd[cell]);
            SetVerticesDirty();
        }

        public void Advance(float time)
        {
            if (now < lastGlow) SetVerticesDirty();
            now = time;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (centers == null) return;
            for (int i = 0; i < centers.Length; i++)
            {
                if (!Visible(i)) continue;
                float glow = Mathf.Clamp01((glowEnd[i] - now) / GlowDuration);
                if (glow > 0)
                    ArrowStroke.Cap(mesh, centers[i], radius * (1 + glow * 1.7f), new Color(1f,.8f,.2f,glow*.38f));
                ArrowStroke.Cap(mesh, centers[i], radius * (1 + glow * .32f), Color.Lerp(Rest, Flash, glow));
            }
        }
    }
}
