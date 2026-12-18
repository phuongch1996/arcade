using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private RectTransform Marble(string name, Color color, float diameter, float x, float y) =>
            Shape(name, color, diameter, diameter, x, y, "Pieces/Bubble");

        private const int BubbleW = 10, BubbleH = 14;
        private const float BubbleCeiling = 428, BubbleLaunchY = -428, BubbleLimitY = -288;
        private ArrowStroke bubbleGuide;
        private const string BubbleSaveKey = "bubble.round.v1";
        private static readonly Color[] BubblePalette = {
            new Color32(252,9,0,255), new Color32(252,248,0,255), new Color32(20,43,255,255),
            new Color32(0,226,245,255), new Color32(0,195,0,255), new Color32(156,0,255,255)
        };
        [Serializable]
        private sealed class BubbleRound
        {
            public int[] cells;
            public int score, misses, current, next, parity;
            public float rowTime, slideTime;
            public BubbleShot[] shots;
        }

        [Serializable]
        private sealed class BubbleShot
        {
            public int color;
            public Vector2 position, velocity;
            [NonSerialized] public RectTransform view;
        }

        private RectTransform[] fixedBubbles;
        private Image[] bubbleMissIndicators;
        private RectTransform[] bubbleRings;
        private readonly List<BubbleShot> bubbleShots = new();
        private RectTransform bubbleLauncher, bubbleReserve;
        private float bubbleReloadTime;
        private const float BubbleReloadDuration = .23f;
        private int bubbleColor, bubbleNext, bubbleMisses, bubbleParity;
        private BubbleRound bubbleResume;
        private const float BubblePitch = 55.43f, BubbleRadius = 33f, BubbleSlideDuration = .28f;
        private float bubbleRowTime, bubbleSlideTime;
        private float BubbleSlideOffset => Mathf.SmoothStep(0, BubblePitch, bubbleSlideTime / BubbleSlideDuration);

        // Alternate 10 and 9 slots. Flip parity when the top row advances.
        private bool ShortBubbleRow(int row) => ((row + bubbleParity) & 1) != 0;
        private bool BubbleSlot(int cell) => cell % BubbleW < 9 || !ShortBubbleRow(cell / BubbleW);
        private Vector2 BubblePoint(int cell) =>
            new((cell % BubbleW - 4.5f) * 64 + (ShortBubbleRow(cell / BubbleW) ? 32 : 0),
                BubbleCeiling - cell / BubbleW * BubblePitch + BubbleSlideOffset);

        private static string BubbleKey(int index) => BubbleSaveKey + "." + index;

        private BubbleRound ReadBubbleRound(int index)
        {
            var json = PlayerPrefs.GetString(BubbleKey(index));
            if (string.IsNullOrEmpty(json)) return null;
            BubbleRound data;
            try { data = JsonUtility.FromJson<BubbleRound>(json); }
            catch (ArgumentException) { return null; }
            var preset = levelSets[Game.BubbleShooter][index];
            if (data?.cells == null || data.cells.Length != BubbleW * BubbleH ||
                data.parity < 0 || data.parity > 1 || data.misses < 0 || data.misses >= preset.goal ||
                data.current < 1 || data.next < 1 || data.current > preset.count || data.next > preset.count ||
                !data.cells.Any(c => c > 0) || data.cells.Any(c => c < 0 || c > preset.count)) return null;
            if (data.shots != null && data.shots.Any(shot => shot == null || shot.color < 1 ||
                shot.color > preset.count || !(shot.velocity.y > 0))) return null;
            return data;
        }

        private void SaveBubbleRound()
        {
            if (!inGame || current != Game.BubbleShooter || level == null || ended) return;
            var data = new BubbleRound { cells = board, score = score, misses = bubbleMisses,
                rowTime = bubbleRowTime, slideTime = bubbleSlideTime, shots = bubbleShots.ToArray(),
                current = bubbleColor, next = bubbleNext, parity = bubbleParity };
            PlayerPrefs.SetString(BubbleKey(levelIndex), JsonUtility.ToJson(data));
            PlayerPrefs.SetInt("bubble.difficulty", levelIndex);
            PlayerPrefs.Save();
        }

        private RectTransform BubbleBall(string name, int value, float diameter, float x, float y)
        {
            var ball = Shape(name, BubblePalette[value-1], diameter, diameter, x, y, "Pocket/Bubble");
            var shine = Art(ball,"UI/circle_96");
            shine.color = new Color(1,1,1,.55f);
            shine.rectTransform.sizeDelta = Vector2.one * (diameter * .19f);
            shine.rectTransform.anchoredPosition = new Vector2(-.18f,.19f) * diameter;
            return ball;
        }

        private void BuildBubbleField(int attempts)
        {
            gameViewport.gameObject.SetActive(false);
            actionField = Element("Bubble playfield",page);
            actionField.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            actionField.anchorMin = actionField.anchorMax = new Vector2(.5f,.445f);
            actionField.sizeDelta = new Vector2(660,960);
            var line = new Color(1,1,1,.53f);
            foreach (int x in new[]{-328,328}) Shape("Wall",line,2.5f,920,x,0);
            for (int x = -312; x <= 312; x += 24) Shape("Limit",line,13,2.5f,x,BubbleLimitY);
            bubbleMissIndicators = new Image[attempts];
            bubbleRings = new RectTransform[attempts];
            for (int i=0; i<attempts; i++)
            {
                bubbleRings[i] = Shape("Attempt ring",Ink,17,17,-300+i*26,-334,"UI/circle_96");
                bubbleMissIndicators[i] = Shape("Attempt",Color.black,13,13,-300+i*26,-334,"UI/circle_96").GetComponent<Image>();
            }
            Shape("Launcher rim",Ink,96,96,0,BubbleLaunchY,"UI/circle_192");
            Shape("Launcher inset",Color.black,89,89,0,BubbleLaunchY,"UI/circle_192");
            for(int i=0;i<16;i++)
            {
                float angle = i * 22.5f;
                var mark = Shape("Rim notch",Ink,2,7,0,0);
                mark.localRotation = Quaternion.Euler(0,0,angle);
                mark.anchoredPosition = new Vector2(0,BubbleLaunchY) + (Vector2)(mark.localRotation * Vector3.up * 42);
            }
            bubbleLauncher = BubbleBall("Launcher bubble",1,66,0,BubbleLaunchY);
            bubbleReserve = BubbleBall("Next bubble",1,37,-56,BubbleLaunchY-28);
            FitBubbleField();
        }

        private void FitBubbleField()
        {
            float height = page.rect.height;
            float bottom = page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            float scale = Mathf.Min(page.rect.width / 720f, (.445f * height - bottom) / 480f);
            actionField.localScale = Vector3.one * Mathf.Max(.01f,scale);
        }

        private void ShowBubbleOptions()
        {
            body.gameObject.SetActive(false);
            int index = Mathf.Clamp(PlayerPrefs.GetInt("bubble.difficulty"),0,2);
            var presets = levelSets[Game.BubbleShooter];
            BuildBubbleField(5);
            var preview = Element("Bubble score",page);
            preview.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            preview.anchorMin = preview.anchorMax = new Vector2(.5f,1);
            preview.pivot = new Vector2(.5f,1);
            preview.anchoredPosition = Vector2.down * 114;
            preview.sizeDelta = new Vector2(320,106);
            BeatText(preview,"0",0,0,320,60,48);
            var best = BeatText(preview,"",0,60,320,36,24);
            var veil = Element("Bubble options",page);
            veil.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(veil);
            var dim = veil.gameObject.AddComponent<Image>();
            dim.color = new Color(0,0,0,.62f);
            dim.raycastTarget = false;
            veil.offsetMax = new Vector2(0,-102);
            var panel = BeatBox(veil,"Bubble panel",0,0,480,242,BeatDark).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one*.5f;
            panel.anchoredPosition = new Vector2(0,51);
            BeatText(panel,"Bubble Shooter",12,6,456,58,37);
            var resume = SetupAction(panel,153,70,32,"Continue",paired:true);
            var start = SetupAction(panel,153,70,32,paired:true);
            foreach (var face in new[] { resume, start })
            {
                var depth = face.gameObject.AddComponent<Shadow>();
                depth.effectColor = new Color32(10,98,148,255);
                depth.effectDistance = new Vector2(0,-6);
            }
            BubbleRound saved = null;
            var button = BeatClick(resume,()=>{bubbleResume = saved; BeginLevel(Game.BubbleShooter,index,seedSource.Next());});
            BeatClick(start,()=>BeginLevel(Game.BubbleShooter,index,seedSource.Next()));
            void Select(int difficulty)
            {
                index = difficulty;
                saved = ReadBubbleRound(index);
                button.interactable = saved != null;
                best.text = "Best " + PlayerPrefs.GetInt("score.BubbleShooter.level."+index);
                for(int i=0;i<5;i++)
                {
                    bool visible = i<presets[index].goal;
                    bubbleMissIndicators[i].gameObject.SetActive(visible);
                    bubbleRings[i].gameObject.SetActive(visible);
                }
            }
            BeatRange(panel,"Difficulty",72,340,0,2,index,Select);
            Select(index);
        }

        private void StartBubbleShooter()
        {
            BuildBubbleField(level.goal);
            BindBubbleAim();
            status.fontStyle = FontStyle.Normal;
            var saved = bubbleResume;
            bubbleResume = null;
            bubbleParity = saved?.parity ?? 0;
            bubbleRowTime = Mathf.Clamp(saved?.rowTime ?? 0, 0, level.seconds);
            bubbleSlideTime = Mathf.Clamp(saved?.slideTime ?? 0, 0, BubbleSlideDuration);
            board = saved?.cells ?? new int[BubbleW*BubbleH];
            fixedBubbles = new RectTransform[board.Length];
            if (saved == null)
                for (int i = 0; i < level.rows * BubbleW; i++)
                    if (BubbleSlot(i)) board[i] = 1 + random.Next(level.count);
            bubbleShots.Clear();
            bubbleReloadTime = BubbleReloadDuration;
            score = saved?.score ?? 0;
            bubbleMisses = saved?.misses ?? 0;
            bubbleColor = saved?.current ?? ChooseBubbleColor();
            bubbleNext = saved?.next ?? ChooseBubbleColor();
            DrawBubbles();
            if (saved?.shots != null)
                foreach (var shot in saved.shots) AddBubbleShot(shot);
            SaveBubbleRound();
            tick = TickBubbles;
            if (bubbleSlideTime > 0) PositionBubbleRows();
        }

        private int ChooseBubbleColor()
        {
            var colors = board.Where(value => value > 0).Distinct().ToArray();
            return colors.Length == 0 ? 1 : colors[random.Next(colors.Length)];
        }

        private void BindBubbleAim()
        {
            var rect = Element("Aim arrow", actionField);
            Stretch(rect);
            bubbleGuide = rect.gameObject.AddComponent<ArrowStroke>();
            bubbleGuide.raycastTarget = false;
            bubbleGuide.weight = 7;
            bubbleGuide.tipWidth = 30;
            bubbleGuide.tipLength = 32;
            bubbleGuide.points = new List<Vector2> { Vector2.zero, Vector2.zero };
            rect.gameObject.SetActive(false);

            BindPlayInput(actionField,point =>
            {
                if (bubbleReloadTime < BubbleReloadDuration) UpdateBubbleReload(BubbleReloadDuration);
                HandleBubbleAim(point,false);
            },point => HandleBubbleAim(point,false),point => HandleBubbleAim(point,true));
        }

        private void CancelBubbleAim()
        {
            if (playInput != null) playInput.Cancel();
            if (bubbleGuide != null) bubbleGuide.gameObject.SetActive(false);
        }

        private void HandleBubbleAim(Vector2 screenPoint,bool release)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(actionField,screenPoint,
                    canvas.worldCamera,out var point)) return;
            if (release)
            {
                if (!playInput.Holding) bubbleGuide.gameObject.SetActive(false);
                FireBubble(point);
                return;
            }

            var origin = new Vector2(0, BubbleLaunchY);
            var direction = BubbleDirection(point);
            const float distance = BubbleLimitY - BubbleLaunchY;
            bubbleGuide.points[0] = origin + direction * (distance - bubbleGuide.tipLength * .5f);
            bubbleGuide.points[1] = origin + direction * 37;
            bubbleGuide.gameObject.SetActive(true);
            bubbleGuide.SetVerticesDirty();
        }

        private static Vector2 BubbleDirection(Vector2 point)
        {
            // Keep the first wall reflection above the guide so the tip matches the shot.
            float rise = Mathf.Max(1, point.y - BubbleLaunchY);
            float slope = Mathf.Clamp(point.x / rise, -295f / (BubbleLimitY - BubbleLaunchY),
                295f / (BubbleLimitY - BubbleLaunchY));
            return new Vector2(slope, 1).normalized;
        }

        private void AddBubbleShot(BubbleShot shot)
        {
            shot.view = BubbleBall("Flying bubble", shot.color, 66, shot.position.x, shot.position.y);
            bubbleShots.Add(shot);
        }

        private void FireBubble(Vector2 aim)
        {
            if (ended || GameplayPaused) return;
            AddBubbleShot(new BubbleShot {
                color = bubbleColor, position = new Vector2(0, BubbleLaunchY),
                velocity = BubbleDirection(aim) * 840f
            });
            bubbleColor = bubbleNext;
            bubbleNext = ChooseBubbleColor();
            RefreshBubbleAmmo();
            bubbleReloadTime = 0;
            UpdateBubbleReload(0);
            PlayGameSound("gunshot", .25f);
        }

        private void UpdateBubbleReload(float delta)
        {
            bubbleReloadTime = Mathf.Min(BubbleReloadDuration, bubbleReloadTime + delta);
            float t = bubbleReloadTime / BubbleReloadDuration;
            bubbleReserve.gameObject.SetActive(t >= 1);
            float slide = Mathf.SmoothStep(0, 1, t);
            var center = new Vector2(0, BubbleLaunchY);
            bubbleLauncher.anchoredPosition = Vector2.Lerp(bubbleReserve.anchoredPosition, center, slide);
            float size = Mathf.Lerp(bubbleReserve.rect.width / bubbleLauncher.rect.width, 1, slide);
            bubbleLauncher.localScale = Vector3.one * size;
        }

        private void PushBubbleRow()
        {
            int[] colors = board.Where(value => value > 0).Distinct().ToArray();
            if (colors.Length == 0 || bubbleSlideTime > 0) return;
            // Flip row parity to keep every existing ball on its original x coordinate.
            Array.Copy(board, 0, board, BubbleW, board.Length - BubbleW);
            Array.Copy(fixedBubbles, 0, fixedBubbles, BubbleW, fixedBubbles.Length - BubbleW);
            Array.Clear(fixedBubbles, 0, BubbleW);
            bubbleParity ^= 1;
            for (int i = 0; i < BubbleW; i++)
                board[i] = BubbleSlot(i) ? colors[random.Next(colors.Length)] : 0;
            bubbleRowTime = 0;
            bubbleSlideTime = BubbleSlideDuration;
            DrawBubbles();
            PositionBubbleRows();
        }

        private void PositionBubbleRows()
        {
            float reveal = 1 - BubbleSlideOffset / BubblePitch;
            for (int i = 0; i < fixedBubbles.Length; i++)
            {
                var ball = fixedBubbles[i];
                if (ball == null) continue;
                ball.anchoredPosition = BubblePoint(i);
                if (i < BubbleW) ball.localScale = Vector3.one * reveal;
            }
        }

        private bool BubbleAtLimit()
        {
            // Only attached bubbles can end a round. The launcher and projectile start below the line.
            for (int i = board.Length - 1; i >= 0; --i)
            {
                if (BubblePoint(i).y - BubbleRadius > BubbleLimitY) break;
                if (board[i] > 0) return true;
            }
            return false;
        }

        private void ClearBubbleShots()
        {
            CancelBubbleAim();
            foreach (var shot in bubbleShots) Destroy(shot.view.gameObject);
            bubbleShots.Clear();
            UpdateBubbleReload(BubbleReloadDuration);
        }

        private void LoseBubbleRound()
        {
            Finish($"Wall too low. Score {score}", revive: ReviveBubble);
        }

        private void AdvanceBubbleRows(float delta)
        {
            if (ended || GameplayPaused) return;
            bubbleRowTime += delta;
            if (bubbleRowTime >= level.seconds)
            {
                float overflow = bubbleRowTime - level.seconds;
                PushBubbleRow();
                bubbleRowTime = overflow;
                delta = overflow;
                SaveBubbleRound();
            }
            if (bubbleSlideTime <= 0) return;
            bubbleSlideTime = Mathf.Max(0, bubbleSlideTime - delta);
            PositionBubbleRows();
            if (BubbleAtLimit()) LoseBubbleRound();
        }

        private void TickBubbles()
        {
            AdvanceBubbleRows(Time.unscaledDeltaTime);
            if (ended) return;
            if (!playInput.Holding && Input.GetKeyDown(KeyCode.Space)) FireBubble(new Vector2(0,200));
            AdvanceBubbleShots(Mathf.Min(.035f, Time.unscaledDeltaTime));
        }

        private void AdvanceBubbleShots(float delta)
        {
            if (ended || GameplayPaused) return;
            if (bubbleReloadTime < BubbleReloadDuration) UpdateBubbleReload(delta);
            // Resolve in launch order against the updated board, even on simultaneous hits.
            for (int i = 0; i < bubbleShots.Count && !ended;)
            {
                var shot = bubbleShots[i];
                shot.position += shot.velocity * delta;
                if (Mathf.Abs(shot.position.x) > 295)
                {
                    shot.velocity.x *= -1;
                    shot.position.x = Mathf.Clamp(shot.position.x, -295, 295);
                }
                shot.view.anchoredPosition = shot.position;
                bool hit = shot.position.y >= BubbleCeiling;
                for (int cell = 0; !hit && cell < board.Length; cell++)
                    hit = board[cell] != 0 && (BubblePoint(cell) - shot.position).sqrMagnitude <= 63 * 63;
                if (!hit) { i++; continue; }
                bubbleShots.RemoveAt(i);
                Destroy(shot.view.gameObject);
                LandBubble(shot);
            }
        }

        private IEnumerable<int> BubbleNeighbors(int cell)
        {
            var pos = BubblePoint(cell);
            int row = cell / BubbleW;
            for (int y = Math.Max(0, row - 1); y <= Math.Min(BubbleH - 1, row + 1); y++)
            for (int x = Math.Max(0, cell % BubbleW - 1); x <= Math.Min(BubbleW - 1, cell % BubbleW + 1); x++)
            {
                int other = y * BubbleW + x;
                if (other != cell && BubbleSlot(other) && (BubblePoint(other) - pos).sqrMagnitude < 65 * 65) yield return other;
            }
        }

        private void LandBubble(BubbleShot shot)
        {
            var attached = Enumerable.Range(0, board.Length).Where(index => BubbleSlot(index) && board[index] == 0 &&
                    (index < BubbleW || BubbleNeighbors(index).Any(other => board[other] != 0)))
                .OrderBy(index => (BubblePoint(index) - shot.position).sqrMagnitude).ToArray();
            if (attached.Length == 0 || (BubblePoint(attached[0]) - shot.position).sqrMagnitude > 110 * 110)
            {
                Finish("The bubble wall reached the launcher", revive: ReviveBubble);
                return;
            }
            int at = attached[0];
            int previousScore = score;
            board[at] = shot.color;
            if (BubbleAtLimit())
            {
                DrawBubbles();
                LoseBubbleRound();
                return;
            }
            var cluster = FloodBubbles(new[] { at }, i => board[i] == shot.color);
            if (cluster.Count >= 3)
            {
                PlayGameSound("pop");
                foreach (int i in cluster) { board[i] = 0; score += 10; }
                var hanging = FloodBubbles(Enumerable.Range(0, BubbleW).Where(i => board[i] > 0), i => board[i] > 0);
                for (int i = 0; i < board.Length; i++)
                    if (board[i] != 0 && !hanging.Contains(i)) { board[i] = 0; score += 15; }
                bubbleMisses = 0;
            }
            else if (++bubbleMisses == level.goal)
            {
                bubbleMisses = 0;
                PushBubbleRow();
            }
            DrawBubbles();
            if (board.All(v => v == 0)) Finish($"Board cleared. Score {score}", won: true);
            else SaveBubbleRound();
            if (score > previousScore)
            {
                var center = Vector2.zero;
                foreach (int cell in cluster) center += BubblePoint(cell);
                ShowBubblePoints(center / cluster.Count, score - previousScore);
            }
        }

        private void ShowBubblePoints(Vector2 center, int earned)
        {
            var label = Label(actionField, $"+{earned}", 45, -1, Gold);
            label.fontStyle = FontStyle.Bold;
            AddControlShadow(label.gameObject, true);
            var rect = label.rectTransform;
            rect.sizeDelta = new Vector2(190, 72);
            center.x = Mathf.Clamp(center.x, -238, 238);
            rect.anchoredPosition = center;
            if (ended)
            {
                rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                rect.SetParent(page, true);
            }
            StartCoroutine(FloatBubblePoints(label));
        }

        private IEnumerator FloatBubblePoints(Text label)
        {
            var rect = label.rectTransform;
            var origin = rect.anchoredPosition;
            var scale = rect.localScale;
            float elapsed = 0;
            while (label != null && elapsed < .82f)
            {
                float t = elapsed / .82f;
                rect.anchoredPosition = origin + Vector2.up * (84 * t * (2 - t));
                float pop = t < .18f ? Mathf.SmoothStep(.65f, 1.22f, t / .18f)
                    : Mathf.SmoothStep(1.22f, 1, (t - .18f) / .24f);
                rect.localScale = scale * pop;
                label.color = Color.Lerp(Gold, new Color(Gold.r, Gold.g, Gold.b, 0), Mathf.InverseLerp(.5f, 1, t));
                yield return null;
                if (!GameplayPaused) elapsed += Time.unscaledDeltaTime;
            }
            if (label != null) Destroy(label.gameObject);
        }

        private void ReviveBubble()
        {
            bubbleRowTime = bubbleSlideTime = 0;
            int keep = (BubbleH - 2) * BubbleW;
            Array.Clear(board, keep, board.Length - keep);
            if (!board.Any(value => value != 0)) board[BubbleW / 2] = bubbleColor;
            bubbleMisses = 0;
            DrawBubbles();
            PositionBubbleRows();
            SaveBubbleRound();
        }

        private HashSet<int> FloodBubbles(IEnumerable<int> seeds, Func<int,bool> include)
        {
            var seen = new HashSet<int>();
            var queue = new Queue<int>(seeds);
            while (queue.Count > 0)
            {
                int at = queue.Dequeue();
                if (!include(at) || !seen.Add(at)) continue;
                foreach (int next in BubbleNeighbors(at)) queue.Enqueue(next);
            }
            return seen;
        }

        private void RefreshBubbleAmmo()
        {
            bubbleGuide.color = bubbleLauncher.GetComponent<Image>().color = BubblePalette[bubbleColor - 1];
            bubbleReserve.GetComponent<Image>().color = BubblePalette[bubbleNext - 1];
        }

        private void DrawBubbles()
        {
            for (int i = 0; i < fixedBubbles.Length; i++)
            {
                int value = board[i];
                if (fixedBubbles[i] != null && value == 0)
                {
                    AnimatePop(fixedBubbles[i]);
                    fixedBubbles[i] = null;
                }
                if (value == 0) continue;
                if (fixedBubbles[i] == null)
                {
                    Vector2 pos = BubblePoint(i);
                    fixedBubbles[i] = BubbleBall("Bubble", value, 66, pos.x, pos.y);
                }
                else
                {
                    fixedBubbles[i].anchoredPosition = BubblePoint(i);
                    fixedBubbles[i].GetComponent<Image>().color = BubblePalette[value - 1];
                }
            }
            RefreshBubbleAmmo();
            for (int i = 0; i < bubbleMissIndicators.Length; i++)
                bubbleMissIndicators[i].color = i < bubbleMisses ? Ink : Color.black;
            SetGameStatus(score.ToString(), $"Best {PlayerPrefs.GetInt(LevelScoreKey())}");
        }

        private sealed class TrailMarble
        {
            public int Color;
            public RectTransform Rect;
        }

        private Vector2[] marbleTrail;
        private readonly List<TrailMarble> trailMarbles = new();
        private float trailLead, trailLength, trailCooldown;
        private int trailStage, trailShot, trailQueued;
        private RectTransform trailLauncher, trailReserve, trailGuide;

        private void StartZuma()
        {
            trailStage = 1;
            BeginTrail();
        }

        private void BeginTrail()
        {
            Clear(body);
            Clear(controls);
            MakeActionField(548);
            trailMarbles.Clear();
            int route = level.content;
            marbleTrail = levelBook.zumaRoutes[route].points;
            trailLength = 0;
            for (int i = 1; i < marbleTrail.Length; i++)
            {
                Vector2 a = marbleTrail[i-1], b = marbleTrail[i], center = (a+b) / 2;
                float length = Vector2.Distance(a,b);
                trailLength += length;
                var segment = Shape("Marble path", Tile, length + 19, 19, center.x, center.y);
                Vector2 direction = b - a;
                segment.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            }
            Vector2 exit = marbleTrail[^1];
            Shape("Exit", Coral, 41, 55, exit.x, exit.y, "UI/hole_96");
            trailLead = 350;
            trailCooldown = 0;
            for (int i = 0; i < level.initial + Math.Min(trailStage - 1, 4) * 3; i++)
            {
                int color = trailMarbles.Count > 0 && i % 2 == 1 ? trailMarbles[^1].Color : random.Next(level.count);
                trailMarbles.Add(CreateTrailMarble(color));
            }
            trailShot = random.Next(level.count);
            trailQueued = random.Next(level.count);
            Shape("Marble launcher", Accent, 111, 96, -25, -211, "Pieces/Shooters/" + (route + 1));
            trailLauncher = Marble("Shooter", GameColors[trailShot], 40, -25, -222);
            trailReserve = Marble("Next", GameColors[trailQueued], 30, 38, -222);
            trailGuide = level.aim ? Shape("Aim guide", new Color(1, 1, 1, .35f), 0, 3, 0, 0) : null;
            if (trailGuide != null) trailGuide.gameObject.SetActive(false);
            Button(Row(controls, 68), "Swap current and next", () =>
            {
                (trailShot, trailQueued) = (trailQueued, trailShot);
                PaintTrailLauncher();
            }, Tile, 24, icon: "UI/redo_48");
            DrawTrail();
            tick = TickTrail;
        }

        private TrailMarble CreateTrailMarble(int color)
        {
            var key = Button(actionField, "", null, GameColors[color], kind: ButtonKind.Piece);
            key.image.sprite = LoadArt("Pieces/Bubble");
            var rect = (RectTransform)key.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.sizeDelta = Vector2.one * 38;
            var marble = new TrailMarble { Color = color, Rect = rect };
            key.onClick.AddListener(() => ShootTrail(marble));
            return marble;
        }

        private void TickTrail()
        {
            trailLead += Time.unscaledDeltaTime * (level.speed + (level.endless ? 0 : score / 50 * 10));
            trailCooldown = Mathf.Max(0, trailCooldown - Time.unscaledDeltaTime);
            if (trailLead >= trailLength)
            {
                Finish($"Marbles reached the exit. Score {score}", revive: () =>
                {
                    trailLead = Mathf.Max(350, trailLength - 300);
                    trailCooldown = 0;
                    DrawTrail();
                });
                return;
            }
            if (trailGuide != null)
            {
                bool active = RectTransformUtility.ScreenPointToLocalPointInRectangle(actionField, Input.mousePosition,
                    canvas.worldCamera, out var aim) && actionField.rect.Contains(aim) && Input.GetMouseButton(0);
                trailGuide.gameObject.SetActive(active);
                if (active)
                {
                    Vector2 from = trailLauncher.anchoredPosition;
                    Vector2 direction = aim - from;
                    trailGuide.anchoredPosition = (aim + from) * .5f;
                    trailGuide.sizeDelta = new Vector2(direction.magnitude, 3);
                    trailGuide.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                }
            }
            DrawTrail();
        }

        private void ShootTrail(TrailMarble target)
        {
            if (ended || trailCooldown > 0 || tick == null) return;
            int at = trailMarbles.IndexOf(target);
            if (at < 0) return;
            var marble = CreateTrailMarble(trailShot);
            trailMarbles.Insert(at + 1, marble);
            int combo = 1;
            int count = RemoveTrailRun(at + 1, out int gap, combo);
            if (count > 0)
            {
                while (gap > 0 && gap < trailMarbles.Count &&
                       trailMarbles[gap - 1].Color == trailMarbles[gap].Color)
                {
                    int cascade = RemoveTrailRun(gap, out int nextGap, ++combo);
                    if (cascade == 0) break;
                    count += cascade;
                    gap = nextGap;
                }
                trailLead = Mathf.Max(80, trailLead - 24 - count * 8);
            }
            trailShot = trailMarbles.Any(m => m.Color == trailQueued) ? trailQueued : NewTrailColor();
            trailQueued = NewTrailColor();
            PaintTrailLauncher();
            trailCooldown = .19f;
            DrawTrail();
            if (trailMarbles.Count != 0) return;
            tick = null;
            Clear(controls);
            Button(Row(controls, 66), "Next wave", () => { trailStage++; BeginTrail(); }, Accent, icon: "UI/right_48");
        }

        private int RemoveTrailRun(int at, out int gap, int combo)
        {
            gap = at;
            if (at < 0 || at >= trailMarbles.Count) return 0;
            int color = trailMarbles[at].Color;
            int first = at, last = at;
            while (first > 0 && trailMarbles[first-1].Color == color) first--;
            while (last < trailMarbles.Count - 1 && trailMarbles[last+1].Color == color) last++;
            int count = last - first + 1;
            if (count < 3) return 0;
            for (int i = first; i <= last; i++) Destroy(trailMarbles[i].Rect.gameObject);
            trailMarbles.RemoveRange(first,count);
            score += count * combo;
            PlayGameSound("pop");
            gap = first;
            return count;
        }

        private int NewTrailColor() => trailMarbles.Count == 0 ? 0 : trailMarbles[random.Next(trailMarbles.Count)].Color;

        private void PaintTrailLauncher()
        {
            trailLauncher.GetComponent<Image>().color = GameColors[trailShot];
            trailReserve.GetComponent<Image>().color = GameColors[trailQueued];
        }

        private void DrawTrail()
        {
            SetGameStatus($"Score {score}", $"Wave {trailStage}   ·   Marbles {trailMarbles.Count}");
            for (int i = 0; i < trailMarbles.Count; i++)
            {
                var marble = trailMarbles[i];
                float offset = trailLead - i * 40;
                marble.Rect.gameObject.SetActive(offset >= 0);
                if (offset < 0) continue;
                for (int segment = 1; segment < marbleTrail.Length; segment++)
                {
                    var a = marbleTrail[segment-1];
                    var b = marbleTrail[segment];
                    float distance = Vector2.Distance(a,b);
                    if (offset <= distance || segment == marbleTrail.Length - 1)
                    {
                        marble.Rect.anchoredPosition = Vector2.Lerp(a,b,offset / distance);
                        break;
                    }
                    offset -= distance;
                }
            }
        }
    }
}
