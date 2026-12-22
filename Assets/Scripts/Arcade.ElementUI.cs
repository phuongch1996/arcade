using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private sealed class OrbView
        {
            public RectTransform root;
            public Image face, symbol;
            public Text plus;
            public Vector2 start;
            public bool cleared;
        }

        private RectTransform orbRoot, orbGrid;
        private Image orbEnemy, orbHealthBar, orbTimer;
        private Text orbHealthLabel, orbMultiplier, orbHit;
        private OrbView[] orbTiles;
        private readonly Sprite[] orbSymbols = new Sprite[7];

        // The Pocket artwork uses dark silhouettes. Reuse the original alpha
        // so both white symbols and colored opponents remain sharp.
        private Sprite OrbSymbol(int kind)
        {
            if (orbSymbols[kind]) return orbSymbols[kind];
            var source = LoadArt("Pocket/Orb" + kind).texture;
            var pixels = source.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255,255,255,pixels[i].a);
            var mask = new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);
            mask.wrapMode = TextureWrapMode.Clamp;
            mask.SetPixels32(pixels);
            mask.Apply(false,true);
            return orbSymbols[kind] = Sprite.Create(mask,new Rect(0,0,mask.width,mask.height),
                Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        private static void OrbPlace(RectTransform item, Vector2 center, float side)
        {
            item.anchorMin = item.anchorMax = Vector2.up;
            item.pivot = Vector2.one * .5f;
            item.anchoredPosition = center;
            item.sizeDelta = Vector2.one * side;
        }

        private Image OrbDisc(RectTransform parent, Vector2 center, float side, int kind, out Image symbol)
        {
            var disc = Art(parent,"UI/circle_192");
            OrbPlace(disc.rectTransform,center,side);
            disc.color = OrbColors[kind];
            symbol = Art(disc.transform,"Pocket/Orb"+kind);
            symbol.sprite = OrbSymbol(kind);
            Stretch(symbol.rectTransform);
            return disc;
        }

        private void BuildOrbLegend()
        {
            var legend = Element("Element strengths",gameStatusPanel);
            legend.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            BeatPlace(legend,19,0,150,178);
            void Disc(float x,float y,int k) => OrbDisc(legend,new Vector2(x,-y),48,k,out _);
            void Arrow(float x,float y,float angle)
            {
                var a = Art(legend,"UI/right_48");
                OrbPlace(a.rectTransform,new Vector2(x,-y),20);
                a.rectTransform.localEulerAngles = Vector3.forward * angle;
            }
            Disc(24,24,1); Disc(120,24,2); Disc(72,97,3);
            Arrow(72,24,0); Arrow(96,61,-122); Arrow(48,61,122);
            Disc(24,150,4); Disc(120,150,5);
            Arrow(62,150,180); Arrow(82,150,0);
        }

        private void BuildOrbCourt()
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            BuildOrbLegend();
            orbRoot = Element("Element court",gameViewport);
            orbRoot.anchorMin = orbRoot.anchorMax = orbRoot.pivot = Vector2.one * .5f;
            orbRoot.sizeDelta = new Vector2(696,906);
            orbEnemy = Art(orbRoot,"Pocket/Orb1");
            OrbPlace(orbEnemy.rectTransform,new Vector2(348,-110),250);
            orbHealthBar = BeatBox(orbRoot,"Health",228,224,184,18,BeatCyan);
            orbHealthLabel = BeatText(orbRoot,"",420,211,86,42,27,TextAnchor.MiddleLeft);
            orbMultiplier = BeatText(orbRoot,"",0,0,146,68,49);
            orbHit = BeatText(orbRoot,"",0,0,124,64,41);
            orbMultiplier.rectTransform.pivot = orbHit.rectTransform.pivot = Vector2.one * .5f;
            orbMultiplier.rectTransform.anchoredPosition = new Vector2(550,-218);
            orbGrid = Element("Orbs",orbRoot);
            BeatPlace(orbGrid,0,264,OrbStep * OrbCols,OrbStep * OrbRows);
            orbGrid.gameObject.AddComponent<RectMask2D>();
            orbTiles = new OrbView[board.Length];
            for (int i = 0; i < board.Length; i++)
            {
                var disc = OrbDisc(orbGrid,OrbPoint(i),108,board[i]%10,out var symbol);
                var plus = BeatText(disc.transform,"+",74,-4,38,41,38);
                plus.fontStyle = FontStyle.Bold;
                plus.gameObject.AddComponent<Outline>().effectColor = new Color32(24,25,57,255);
                orbTiles[i] = new OrbView { root = disc.rectTransform, face = disc, symbol = symbol, plus = plus };
                SetOrb(orbTiles[i],board[i]);
            }
            BeatBox(orbRoot,"Time track",0,871,696,32,new Color32(25,28,40,255));
            orbTimer = BeatBox(orbRoot,"Time",0,871,696,32,BeatCyan);
            orbTrails.Clear();
            DrawOrbOpponent();
            DrawOrbTime();
        }

        private void FitElements()
        {
            if (level == null) { FitCenteredBoard(orbRoot); return; }
            if (!orbRoot || orbRoot.parent != gameViewport) return;
            var area = gameViewport.rect.size;
            if (area.x <= 0 || area.y <= 0) return;
            float scale = Mathf.Min(area.x / orbRoot.sizeDelta.x,area.y / orbRoot.sizeDelta.y);
            orbRoot.localScale = Vector3.one * scale;
            orbRoot.anchoredPosition = Vector2.down * (.32f * (area.y - orbRoot.sizeDelta.y * scale));
        }

        private void SetOrb(OrbView tile,int value)
        {
            tile.face.color = OrbColors[value % 10];
            tile.symbol.sprite = OrbSymbol(value % 10);
            tile.plus.gameObject.SetActive(value > 10);
        }

        private void DrawOrbOpponent()
        {
            SetGameStatus(score.ToString(),"Best " + PlayerPrefs.GetInt(LevelScoreKey()));
            orbEnemy.sprite = OrbSymbol(enemyKind);
            orbEnemy.color = OrbColors[enemyKind];
            float ratio = enemyHealth / (100f * enemyWave);
            orbHealthBar.rectTransform.sizeDelta = new Vector2(184 * ratio,18);
            orbHealthBar.color = ratio > .65f ? BeatCyan : ratio > .5f ? OrbColors[4] :
                ratio > .25f ? OrbColors[1] : new Color32(255,62,79,255);
            orbHealthLabel.text = enemyHealth.ToString();
        }

        private void DrawOrbTime()
        {
            float t = orbSeconds / OrbBudget;
            orbTimer.rectTransform.sizeDelta = new Vector2(696 * t,32);
            var yellow = new Color32(255,209,35,255);
            orbTimer.color = t > .8f ? Color.Lerp(OrbColors[2],BeatCyan,(t-.8f)*5) :
                t > .55f ? Color.Lerp(yellow,OrbColors[2],(t-.55f)*4) :
                Color.Lerp(new Color32(255,48,78,255),yellow,t/.55f);
        }

        private enum OrbPhase { Idle, Settle, Burst, Fall, Defeat }
        private OrbPhase orbPhase;
        private float orbElapsed, orbFeedback;
        private bool orbDefeated;
        private readonly System.Collections.Generic.List<Image> orbTrails = new();

        private void OrbFeedback(float dt)
        {
            orbFeedback = Mathf.Max(0,orbFeedback-dt);
            float hit = Mathf.Clamp01((orbFeedback-.34f)/.18f);
            float fade = Mathf.Clamp01(orbFeedback/.25f);
            orbEnemy.rectTransform.anchoredPosition = new Vector2(348 + hit * 12 * Mathf.Sin(hit*11),
                -110 + 7 * Mathf.Sin(gameplayTime*2.7f));
            orbEnemy.rectTransform.localScale = Vector3.one * (1 - hit * .14f);
            orbHit.rectTransform.anchoredPosition = new Vector2(183,-40 - (1-fade)*47);
            orbHit.color = orbMultiplier.color = new Color(1,1,1,fade);
            orbMultiplier.rectTransform.localScale = Vector3.one * (.72f + fade*.28f + hit*.24f);
        }

        private void AdvanceOrbs(float dt)
        {
            OrbFeedback(dt);
            if (orbPhase is OrbPhase.Idle or OrbPhase.Settle)
            {
                for (int i = 0; i < orbTiles.Length; i++)
                {
                    if (i == orbHeld) continue;
                    var rect = orbTiles[i].root;
                    rect.anchoredPosition = Vector2.MoveTowards(rect.anchoredPosition,OrbPoint(i),dt*2050);
                }
                if (orbHeld >= 0)
                {
                    bool held = playInput.IsHeld(orbPointer);
                    if (held)
                    {
                        orbSeconds = Mathf.Max(0,orbSeconds - dt);
                        DrawOrbTime();
                    }
                    if (orbSeconds <= 0 || !held) ReleaseOrb();
                }
                if (orbPhase == OrbPhase.Idle) return;
            }
            orbElapsed += dt;
            switch (orbPhase)
            {
                case OrbPhase.Settle:
                    if (orbElapsed >= .07f) NextOrbEvent();
                    break;
                case OrbPhase.Burst:
                    float u = Mathf.Clamp01(orbElapsed / .26f);
                    DrawOrbBurst(orbSteps.Peek(),u);
                    if (u < 1) break;
                    var step = orbSteps.Dequeue();
                    orbHit.text = step.damage.ToString();
                    orbMultiplier.text = "×" + step.combo;
                    orbFeedback = .52f;
                    foreach (var trail in orbTrails) trail.enabled = false;
                    NextOrbEvent();
                    break;
                case OrbPhase.Fall:
                    float t = Mathf.Clamp01(orbElapsed / .29f);
                    for (int i = 0; i < orbTiles.Length; i++)
                    {
                        var tile = orbTiles[i];
                        tile.root.anchoredPosition = Vector2.LerpUnclamped(tile.start,OrbPoint(i),
                            t < .86f ? Mathf.Pow(t / .86f,1.7f) : 1 - .035f * Mathf.Sin((t-.86f)/.14f*Mathf.PI));
                    }
                    if (t >= 1) NextOrbEvent();
                    break;
                case OrbPhase.Defeat:
                    float size = Mathf.Abs(1 - Mathf.Clamp01(orbElapsed / .42f)*2);
                    if (orbElapsed >= .21f && orbDefeated)
                    {
                        DrawOrbOpponent();
                        orbDefeated = false;
                    }
                    orbEnemy.rectTransform.localScale = Vector3.one * size;
                    if (orbElapsed >= .42f) NextOrbEvent();
                    break;
            }
        }

        private void NextOrbEvent()
        {
            orbElapsed = 0;
            if (orbSteps.Count > 0)
            {
                var next = orbSteps.Peek();
                if (next.refill == null)
                {
                    orbPhase = OrbPhase.Burst;
                    PlayGameSound("pop", .7f, 1f + (next.combo - 1) * .15f);
                    while (orbTrails.Count < next.cells.Length*5)
                        orbTrails.Add(Art(orbRoot,"UI/circle_96"));
                }
                else
                {
                    orbPhase = OrbPhase.Fall;
                    PrepareOrbFall(orbSteps.Dequeue().refill);
                }
                return;
            }
            if (orbDefeated)
            {
                orbPhase = OrbPhase.Defeat;
                orbHealthLabel.text = "0";
                orbHealthBar.rectTransform.sizeDelta = new Vector2(0,18);
                status.text = score.ToString();
                PlayGameSound("shatter");
                return;
            }
            orbPhase = OrbPhase.Idle;
            DrawOrbOpponent();
            if (orbSeconds > 0) return;
            Finish("Time up",revive:() => {
                orbSeconds = OrbBudget / 2;
                gamePauseButton.interactable = true;
                controls.gameObject.SetActive(false);
                DrawOrbOpponent();
                DrawOrbTime();
                SaveOrbRound();
            });
        }

        private void DrawOrbBurst(OrbEvent step,float t)
        {
            float flight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,1,t));
            for (int j = 0; j < step.cells.Length; j++)
            {
                int cell = step.cells[j];
                orbTiles[cell].cleared = true;
                var tile = orbTiles[cell].root;
                tile.localScale = Vector3.one * Mathf.Max(0,1-t*3.6f);
                var start = orbGrid.anchoredPosition + OrbPoint(cell);
                var end = orbEnemy.rectTransform.anchoredPosition;
                for (int k = 0; k < 5; k++)
                {
                    var dot = orbTrails[j*5+k];
                    float angle = cell + k * Mathf.PI * .5f;
                    Vector2 offset = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    float spread = Mathf.Sin(Mathf.PI*t);
                    var center = Vector2.Lerp(start,end,flight) + offset * (k == 0 ? 0 : 57*spread);
                    center.x += (start.x-348) * spread * .34f;
                    OrbPlace(dot.rectTransform,center,(k == 0 ? 45 : 15)*spread);
                    dot.color = OrbColors[step.kind];
                    dot.enabled = t < 1;
                }
            }
        }

        private void PrepareOrbFall(int[] refill)
        {
            // Compact the visible survivors without replacing their views. The
            // collapsed discs are recycled just above the grid in their column.
            for (int x = 0; x < OrbCols; x++)
            {
                int dest = board.Length - OrbCols + x;
                for (int i = dest; i >= 0; i -= OrbCols)
                {
                    if (orbTiles[i].cleared) continue;
                    (orbTiles[i],orbTiles[dest]) = (orbTiles[dest],orbTiles[i]);
                    dest -= OrbCols;
                }
                int holes = (dest - x) / OrbCols + 1;
                for (int i = x; i <= dest; i += OrbCols)
                {
                    var tile = orbTiles[i];
                    tile.cleared = false;
                    SetOrb(tile,refill[i]);
                    tile.root.localScale = Vector3.one;
                    tile.root.anchoredPosition = OrbPoint(i) + Vector2.up * (holes * OrbStep);
                }
            }
            foreach (var tile in orbTiles) tile.start = tile.root.anchoredPosition;
        }
    }
}
