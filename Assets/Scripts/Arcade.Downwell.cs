using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        // Physics uses a 720-wide field, with y increasing down the screen.
        private const float WellWidth = 720, WellSpacing = 80, WellHalf = 18;
        private const float WellGravity = 900, WellKeySpeed = 400;
        // Leave room for the corners even when the square is spinning.
        private static readonly float WellSideInset = WellHalf * Mathf.Sqrt(2);
        private sealed class WellLedge
        {
            public RectTransform view;
            public float x, y, width;
            public bool visited;
        }

        private struct WellSpark
        {
            public Image image;
            public Vector2 origin, velocity;
            public float age, life;
        }

        private readonly List<WellLedge> wellLedges = new();
        private readonly WellSpark[] wellSparks = new WellSpark[60];
        private int wellSparkIndex;
        private RectTransform wellPlayer;
        private WellLedge wellSupport;
        private int? wellPointer;
        private float wellPointerX, wellTargetX;
        private double wellElapsed;
        private float wellX, wellY, wellHeight, wellVelocity, wellAngle, wellSpin;
        private float WellSpeed => WellSpacing / level.speed * (level.endless ? 1 : 1 + (float)wellElapsed * .05f);

        private void ShowWellOptions((string score, string best) previous)
        {
            screenBackdrop.color = new Color32(14,14,14,255);
            if (previous.score != null)
            {
                var preview = Element("Previous run",page);
                preview.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                preview.SetAsFirstSibling();
                Stretch(preview);
                preview.offsetMin = Vector2.up * page.GetComponent<VerticalLayoutGroup>().padding.bottom;
                preview.gameObject.AddComponent<RectMask2D>();
                preview.gameObject.AddComponent<CanvasGroup>().alpha = .45f;
                foreach (var ledge in wellLedges)
                    BeatBox(preview,"Platform",ledge.x-ledge.width*.5f,ledge.y-8,ledge.width,16,
                        ledge.visited ? DotBlue : DotRed);
                BeatText(preview,previous.score,0,154,WellWidth,54,48);
                BeatText(preview,previous.best,0,208,WellWidth,32,23);
            }
            foreach (var button in gameToolbar.GetComponentsInChildren<Button>())
                Size((RectTransform)button.transform,72,72);
            gameBodyWidth = gameContentWidth = 480;
            DotTile(body.GetComponent<Image>(),DotBackground,.7f);
            var layout = body.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16,16,8,20);
            layout.spacing = 25;
            status.text = "Downwell";
            status.fontStyle = FontStyle.Normal;
            status.resizeTextMaxSize = 36;
            status.GetComponent<Outline>().enabled = false;
            bool endless = PlayerPrefs.GetInt("downwell.endless") == 1;
            var mode = Row(body,68);
            mode.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var title = Label(mode,"Endless",31,68,DinoInk,TextAnchor.MiddleLeft);
            title.GetComponent<LayoutElement>().flexibleWidth = 1;
            var toggle = Button(mode,"Enable",null,SkyTheme,27,icon:"UI/checkbox_off_l_48");
            Size((RectTransform)toggle.transform,168,68);
            DotActionStyle(toggle);
            var checkbox = (RectTransform)toggle.transform.Find("Button icon");
            checkbox.sizeDelta = Vector2.one*43;
            checkbox.anchoredPosition = new Vector2(9,1);
            void Refresh() => SetButtonIcon(toggle,endless ? "UI/checkbox_on_48" : "UI/checkbox_off_l_48");
            toggle.onClick.AddListener(() => { PlayGameSound("click", .35f); endless = !endless; Refresh(); });
            Refresh();
            DotActionStyle(Button(Row(body,68),"Start",() =>
            {
                PlayerPrefs.SetInt("downwell.endless",endless ? 1 : 0);
                BeginLevel(Game.FallDown,endless ? 1 : 0,seedSource.Next());
            },SkyTheme,30));
            FadeIn(body);
        }

        private void StartFallDown()
        {
            screenBackdrop.color = DotBackground;
            actionField = Element("Downwell playfield",page);
            actionField.SetAsFirstSibling();
            actionField.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(actionField);
            actionField.offsetMin = Vector2.up * page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            actionField.gameObject.AddComponent<RectMask2D>();
            foreach (var button in gameToolbar.GetComponentsInChildren<Button>())
                Size((RectTransform)button.transform,72,72);
            status.fontStyle = FontStyle.Normal;
            status.color = statusDetail.color = DinoInk;
            status.GetComponent<Outline>().enabled = false;
            statusDetail.resizeTextMaxSize = 23;
            gameStatusPanel.GetComponent<VerticalLayoutGroup>().padding.top = 42;
            Size(gameStatusPanel,-1,134);
            wellLedges.Clear();
            wellPlayer = SpringShape("Falling square",DotYellow);
            var diver = wellPlayer.GetComponent<Image>();
            diver.type = Image.Type.Simple;
            SetArt(diver,"Pocket/Down",Color.white);
            wellElapsed = 0;
            ResetWellDrop();
            BindPlayInput(FullTapArea(), BeginWellDrag, DragWell, EndWellDrag);
            tick = TickWell;
        }

        private void ResetWellDrop()
        {
            gamePauseButton.interactable = true;
            gameStatusPanel.gameObject.SetActive(true);
            SetGameStatus(score.ToString(),$"Best {PlayerPrefs.GetInt(LevelScoreKey())}");
            wellHeight = WellWidth * actionField.rect.height / Mathf.Max(1,actionField.rect.width);
            wellPointer = null;
            wellTargetX = wellX = WellWidth * .5f;
            wellY = wellHeight * .328f;
            wellAngle = 45;
            wellSpin = wellVelocity = 0;
            wellSupport = null;
            for (int i = 0; i < wellSparks.Length; i++)
            {
                ref var spark = ref wellSparks[i];
                if (spark.image != null) spark.image.enabled = false;
                spark.life = 0;
            }
            float first = wellHeight * .59f;
            for (int i = 0; i < wellLedges.Count; i++)
                PlaceWellLedge(wellLedges[i],first+i*WellSpacing,i == 0);
            if (wellLedges.Count == 0) AppendWellLedge(first);
            while (wellLedges[^1].y < wellHeight+8) AppendWellLedge(wellLedges[^1].y+WellSpacing);
            DrawWell();
        }

        private void AppendWellLedge(float y)
        {
            var ledge = new WellLedge { view = SpringShape("Platform",DotRed) };
            ledge.view.SetAsFirstSibling();
            PlaceWellLedge(ledge,y,wellLedges.Count == 0);
            wellLedges.Add(ledge);
        }

        private void PlaceWellLedge(WellLedge ledge, float y, bool centered)
        {
            ledge.x = centered ? WellWidth*.5f : random.Next(0,(int)WellWidth);
            ledge.width = random.Next(80,161);
            ledge.y = y;
            ledge.visited = false;
            ledge.view.GetComponent<Image>().color = DotRed;
        }

        private static float LimitWellX(float x) => Mathf.Clamp(x, WellSideInset, WellWidth - WellSideInset);

        private float WellTouchX(Vector2 position)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(actionField, position, canvas.worldCamera, out var local);
            return local.x * WellWidth / Mathf.Max(1, actionField.rect.width);
        }

        private void BeginWellDrag(Vector2 position)
        {
            if (wellPointer is int id)
            {
                if (id != playInput.PointerId && playInput.IsHeld(id)) return;
                // A canceled touch can be followed by a new press with the same ID.
                wellTargetX = wellX;
            }
            wellPointer = playInput.PointerId;
            wellPointerX = WellTouchX(position);
        }

        private void DragWell(Vector2 position)
        {
            if (wellPointer != playInput.PointerId) return;
            float x = WellTouchX(position);
            // Discard overshoot on each sample so reversing at a wall works immediately.
            wellTargetX = LimitWellX(wellTargetX + (x - wellPointerX));
            wellPointerX = x;
        }

        private void EndWellDrag(Vector2 position)
        {
            if (wellPointer != playInput.PointerId) return;
            DragWell(position);
            wellPointer = null;
        }

        private void TickWell()
        {
            int direction = 0;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) direction = -1;
            else if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) direction = 1;
            AdvanceWell(Time.unscaledDeltaTime,direction);
        }

        private void AdvanceWell(float dt, int direction)
        {
            float height = WellWidth * actionField.rect.height / Mathf.Max(1,actionField.rect.width);
            if (height <= 0) return;
            if (!Mathf.Approximately(height,wellHeight))
            {
                // Preserve contact with the supporting ledge when the safe area changes.
                float offset = (height-wellHeight)*Mathf.Clamp01(wellY/Mathf.Max(1,wellHeight));
                wellY += offset;
                foreach (var ledge in wellLedges) ledge.y += offset;
                wellHeight = height;
            }
            if (wellPointer is int id && !playInput.IsHeld(id))
            {
                wellPointer = null;
                wellTargetX = wellX;
            }
            if (!wellPointer.HasValue && direction != 0)
                wellTargetX = LimitWellX(wellTargetX + direction * WellKeySpeed * dt);

            float startX = wellX;
            int previous = score;
            // Short steps keep fast platforms from tunnelling through the square.
            int steps = Mathf.Max(1,Mathf.CeilToInt(dt*120));
            float step = dt/steps;
            for (int i = 0; i < steps; i++)
            {
                score += (int)(wellElapsed+step) - (int)wellElapsed;
                wellElapsed += step;
                float speed = WellSpeed;
                float scroll = speed*step;
                // The finger already supplied a distance. Apply it once across the physics steps.
                wellX = Mathf.Lerp(startX, wellTargetX, (i + 1f) / steps);
                if (wellSupport != null && !OnWellLedge(wellSupport))
                {
                    wellSupport = null;
                    wellVelocity = -speed;
                    wellSpin = wellTargetX < startX ? 190 : -190;
                }
                if (wellSupport != null) wellY -= scroll;
                else
                {
                    float before = wellY + WellHalf;
                    wellY += (wellVelocity + .5f*WellGravity*step)*step;
                    wellVelocity += WellGravity*step;
                    wellAngle += wellSpin*step;
                    foreach (var ledge in wellLedges)
                    {
                        float top = ledge.y - 8;
                        if (before > top || wellY + WellHalf < top-scroll || !OnWellLedge(ledge)) continue;
                        wellY = top-scroll-WellHalf;
                        LandWell(ledge,speed);
                        break;
                    }
                }
                foreach (var ledge in wellLedges) ledge.y -= scroll;
                if (wellY < -WellHalf || wellY > wellHeight+WellHalf)
                {
                    DrawWell();
                    Finish($"Score {score}",revive:ResetWellDrop);
                    return;
                }
                // Keep the list sorted so collision checks always take the first surface crossed.
                while (wellLedges[0].y < -WellSpacing)
                {
                    var recycled = wellLedges[0];
                    wellLedges.RemoveAt(0);
                    PlaceWellLedge(recycled,wellLedges[^1].y+WellSpacing,false);
                    wellLedges.Add(recycled);
                }
                while (wellLedges[^1].y < wellHeight+8) AppendWellLedge(wellLedges[^1].y+WellSpacing);
            }
            if (score != previous) status.text = score.ToString();
            DrawWell(dt);
        }

        private bool OnWellLedge(WellLedge ledge) => Mathf.Abs(wellX-ledge.x) < ledge.width*.5f + WellHalf;

        private void LandWell(WellLedge ledge, float speed)
        {
            float rebound = (wellVelocity+speed)*.45f;
            if (!ledge.visited)
            {
                ledge.visited = true;
                ledge.view.GetComponent<Image>().color = DotBlue;
                score++;
                PlayGameSound("pop",.55f);
                BurstWell();
            }
            if (rebound < 76)
            {
                wellSupport = ledge;
                wellSpin = wellVelocity = wellAngle = 0;
                return;
            }
            wellVelocity = -speed-rebound;
            wellSpin = (wellX < ledge.x ? 1 : -1)*Mathf.Min(350,rebound);
        }

        private void BurstWell()
        {
            for (int i = 0; i < 20; i++)
            {
                ref var spark = ref wellSparks[wellSparkIndex++%wellSparks.Length];
                if (spark.image == null)
                    spark.image = SpringShape("Landing spark",DotYellow).GetComponent<Image>();
                spark.image.enabled = true;
                spark.origin = new Vector2(wellX,wellY+WellHalf);
                float angle = (i + UnityEngine.Random.value)*Mathf.PI/10;
                spark.velocity = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*UnityEngine.Random.Range(175f,300f);
                spark.age = 0;
                spark.life = UnityEngine.Random.Range(.42f,.8f);
            }
        }

        private void DrawWell(float dt = 0)
        {
            float scale = actionField.rect.width / WellWidth;
            void Place(RectTransform view, float x, float y, float width, float height)
            {
                view.sizeDelta = new Vector2(width,height)*scale;
                view.anchoredPosition = new Vector2(x-WellWidth*.5f,wellHeight*.5f-y)*scale;
            }
            foreach (var ledge in wellLedges) Place(ledge.view,ledge.x,ledge.y,ledge.width,16);
            Place(wellPlayer,wellX,wellY,WellHalf*2,WellHalf*2);
            wellPlayer.localRotation = Quaternion.Euler(0,0,wellAngle);
            for (int i = 0; i < wellSparks.Length; i++)
            {
                ref var spark = ref wellSparks[i];
                if (spark.life <= 0) continue;
                spark.age += dt;
                if (spark.age >= spark.life)
                {
                    spark.image.enabled = false;
                    spark.life = 0;
                    continue;
                }
                var point = spark.origin + spark.velocity*spark.age;
                float size = 10*(1-spark.age/spark.life);
                Place(spark.image.rectTransform,point.x,point.y,size,size);
            }
        }
    }
}
