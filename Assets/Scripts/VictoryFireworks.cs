using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // One mesh for the whole celebration. Positions are relative to the result veil.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class VictoryFireworks : MaskableGraphic
    {
        private const float Rise = .26f, Lifetime = 1.18f;
        private static readonly (float time, float x, float y, float pitch, Color32 color)[] Bursts =
        {
            (.26f, .22f, .80f, 1.05f, new Color32(255, 95, 144, 255)),
            (.56f, .78f, .78f, 1.18f, new Color32(67, 227, 255, 255)),
            (1.04f, .47f, .84f, .94f, new Color32(255, 188, 42, 255))
        };

        private float elapsed;
        private int next;
        private Action<float> report;

        public void Init(Action<float> playBurst)
        {
            raycastTarget = false;
            report = playBurst;
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        internal void Advance(float dt)
        {
            elapsed += dt;
            if (elapsed >= Bursts[^1].time + Lifetime)
            {
                Destroy(gameObject);
                return;
            }
            // Skip stale reports if the app was suspended mid-celebration.
            while (next < Bursts.Length && elapsed >= Bursts[next].time)
            {
                var burst = Bursts[next++];
                if (elapsed - burst.time < .2f) report(burst.pitch);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width * .213f, rect.height * .18f);
            if (radius <= 0) return;
            foreach (var burst in Bursts)
            {
                float age = elapsed - burst.time;
                if (age < -Rise || age >= Lifetime) continue;
                float x = burst.x;
                if (rect.width > rect.height && Mathf.Abs(x - .5f) < .1f) x = .14f;
                var center = Rect.NormalizedToPoint(rect, new Vector2(x, burst.y));
                Color tint = burst.color;
                if (age < 0)
                {
                    var head = center + new Vector2((x - .5f) * radius, radius * 1.85f) * (age / Rise);
                    Streak(mesh, head - Vector2.up * (radius * .52f), head, 3, tint);
                    Glint(mesh, head, 8, Color.white);
                    continue;
                }

                float t = age / Lifetime;
                float spread = 1 - Mathf.Pow(1 - t, 3);
                if (t < .34f) Glint(mesh, center, radius * (.34f - t), Color.white);
                for (int i = 0; i < 42; i++)
                {
                    float angle = i * 2.4f + burst.time;
                    var ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    float speed = .5f + (i * 13 % 23) / 44f;
                    var tip = center + radius * (ray * (speed * spread) - Vector2.up * (.52f * t * t));
                    var tail = tip - radius * (ray * (.46f * speed * (1 - t)) - Vector2.up * (.09f * t));
                    Color spark = i % 4 == 0 ? new Color32(255, 236, 152, 255) : tint;
                    spark.a = Mathf.Clamp01((1 - t) * 2.2f);
                    Streak(mesh, tail, tip, 3.7f - t, spark);
                    if (i % 2 == 0)
                    {
                        var ember = Vector2.Lerp(center, tip, .58f) - Vector2.up * (radius * .18f * t * t);
                        Glint(mesh, ember, 4.5f - 2 * t, spark);
                    }
                    if (i % 3 == 0)
                    {
                        float twinkle = .72f + .28f * Mathf.Sin(32 * age + i);
                        Glint(mesh, tip, (12 - 5 * t) * twinkle, new Color(1, 1, .9f, spark.a));
                    }
                }
            }
        }

        private static void Glint(VertexHelper mesh, Vector2 point, float size, Color color)
        {
            Streak(mesh, point - Vector2.up * size, point, size * .22f, color);
            Streak(mesh, point + Vector2.up * size, point, size * .22f, color);
            Streak(mesh, point - Vector2.right * size, point, size * .22f, color);
            Streak(mesh, point + Vector2.right * size, point, size * .22f, color);
        }

        private static void Streak(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint)
        {
            Vector2 side = Vector2.Perpendicular(to - from).normalized * width;
            int index = mesh.currentVertCount;
            mesh.AddVert(from, new Color(tint.r, tint.g, tint.b, 0), Vector2.zero);
            mesh.AddVert(to + side, tint, Vector2.zero);
            mesh.AddVert(to - side, tint, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
        }
    }
}
