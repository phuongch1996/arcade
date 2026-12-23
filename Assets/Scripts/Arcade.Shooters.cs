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
            public int score, misses, current, next, parity, paid;
            public bool revived;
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
                revived = usedRevive, paid = goldPaidThisRun,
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
            usedRevive = saved?.revived ?? false;
            goldPaidThisRun = Math.Max(0, saved?.paid ?? 0);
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
            PlayGameSound("slide_down", .55f, .7f);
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
                    PlayGameSound("pop", .48f, 1.3f);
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
            PlayGameSound("pop", .46f, .75f);
            if (BubbleAtLimit())
            {
                DrawBubbles();
                LoseBubbleRound();
                return;
            }
            var cluster = FloodBubbles(new[] { at }, i => board[i] == shot.color);
            if (cluster.Count >= 3)
            {
                PlayGameSound("pop", .7f, Mathf.Clamp(.8f + cluster.Count * .08f, .8f, 1.6f));
                foreach (int i in cluster) { board[i] = 0; score += 10; }
                int beforeDrop = score;
                var hanging = FloodBubbles(Enumerable.Range(0, BubbleW).Where(i => board[i] > 0), i => board[i] > 0);
                for (int i = 0; i < board.Length; i++)
                    if (board[i] != 0 && !hanging.Contains(i)) { board[i] = 0; score += 15; }
                if (score > beforeDrop) PlayGameSound("slide_down", .55f, 1.2f);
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

        private const float MarbleSize=44;
        private sealed class TrailMarble
        {
            public int Color,Combo;
            public float Distance;
            public RectTransform Rect;
        }
        private sealed class TrailBall
        {
            public Vector2 position,velocity;
            public int color;
            public RectTransform view;
        }
        [Serializable] private class TrailRound
        {
            public int wave,shot,reserve;
            public int[] colors,combo;
            public float[] distance;
            public Vector2[] flying,velocity;
            public int[] ammunition;
        }

        private Vector2[] marbleTrail;
        private float[] trailOffsets;
        private readonly List<TrailMarble> trailMarbles=new();
        private readonly List<TrailBall> trailBalls=new();
        private float trailLength,trailWaveDelay,trailLost;
        private int trailStage,trailShot,trailQueued;
        private RectTransform trailGuide,trailBarrel;
        private MarbleGraphic trailLauncher,trailReserve,trailTunnel;
        private float trailReload;
        private Vector2 trailDirection;
        private Text trailCombo;
        private float trailComboUntil;
        private static readonly Color[] MarbleColors={
            new Color32(255,93,158,255),new Color32(255,211,25,255),
            new Color32(42,141,238,255),new Color32(28,205,213,255),
            new Color32(93,218,81,255),new Color32(178,97,255,255)
        };

        private static MarbleGraphic TrailArt(Transform parent,string name,MarbleGraphic.Part part,
            Color tint,float w,float h)
        {
            var r=Element(name,parent);
            r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
            r.sizeDelta=new Vector2(w,h);
            var art=r.gameObject.AddComponent<MarbleGraphic>();
            art.part=part;
            art.color=tint;
            art.raycastTarget=false;
            return art;
        }

        private static MarbleGraphic TrailRail(RectTransform holder,Vector2[] path,float scale,float thickness,Color tint)
        {
            var size=holder.sizeDelta;
            var rail=TrailArt(holder,"Marble track",MarbleGraphic.Part.Rail,tint,size.x,size.y);
            rail.points=scale==1 ? path : Array.ConvertAll(path,p=>p*scale);
            rail.width=thickness;
            return rail;
        }

        private Vector2[] RoutePoints(int route,int divisions=10)
        {
            // Rounded corners on the outer and inner loops. Both lanes stay clear of the launcher.
            Vector2[] bends=levelBook.zumaRoutes[route].points;
            var path=new List<Vector2>{bends[0]};
            for(int i=1;i<bends.Length-1;i++)
            {
                var a=(bends[i-1]+bends[i])*.5f;
                var b=(bends[i+1]+bends[i])*.5f;
                for(int j=0;j<=divisions;j++)
                {
                    float t=(float)j/divisions;
                    path.Add(Vector2.Lerp(Vector2.Lerp(a,bends[i],t),Vector2.Lerp(bends[i],b,t),t));
                }
            }
            path.Add(bends[^1]);
            return path.ToArray();
        }

        private void StartZuma()
        {
            ArcadeBoard(644,868);
            gameViewport.gameObject.AddComponent<RectMask2D>();
            gameStatusPanel.GetComponent<LayoutElement>().preferredHeight=126;
            status.fontStyle=FontStyle.Normal;
            status.resizeTextMaxSize=status.fontSize=52;
            status.GetComponent<LayoutElement>().preferredHeight=64;
            statusDetail.color=new Color32(207,211,220,255);
            trailStage=1;
            trailLost=trailWaveDelay=trailComboUntil=0;
            trailMarbles.Clear();
            trailBalls.Clear();
            marbleTrail=RoutePoints(level.content);
            trailOffsets=new float[marbleTrail.Length];
            for(int i=1;i<marbleTrail.Length;i++)
                trailOffsets[i]=trailOffsets[i-1]+Vector2.Distance(marbleTrail[i-1],marbleTrail[i]);
            trailLength=trailOffsets[^1];
            var railColor=new Color32(45,49,58,255);
            TrailRail(actionField,RoutePoints(level.content,32),1,22,railColor);
            trailTunnel=TrailArt(actionField,"Tunnel",MarbleGraphic.Part.Tunnel,railColor,54,54);
            trailTunnel.rectTransform.anchoredPosition=marbleTrail[^1];
            trailGuide=null;
            if(level.aim)
            {
                var guide=TrailArt(actionField,"Sight",MarbleGraphic.Part.Sight,new Color32(118,134,151,219),7,1);
                guide.width=5;
                trailGuide=guide.rectTransform;
                trailGuide.pivot=new Vector2(.5f,0);
            }
            trailBarrel=TrailArt(actionField,"Tree frog",MarbleGraphic.Part.Launcher,Color.white,126,122).rectTransform;
            trailLauncher=TrailOrb("Current",0,MarbleSize);
            trailReserve=TrailOrb("Reserve",0,26);
            trailReload=0;
            trailCombo=BeatText(actionField,"",194,315,256,60,34);
            trailCombo.color=SunYellow;
            trailCombo.enabled=false;
            trailDirection=Vector2.up;
            if(restoringBoard==null) NewWave();
            else
            {
                var data=JsonUtility.FromJson<TrailRound>(restoringBoard.payload);
                score=restoringBoard.score;
                trailStage=data.wave;
                trailShot=data.shot;
                trailQueued=data.reserve;
                for(int i=0;i<data.colors.Length;i++)
                    trailMarbles.Add(CreateMarble(data.colors[i],data.distance[i],data.combo[i]));
                for(int i=0;i<data.flying.Length;i++) LaunchTrail(data.flying[i],data.velocity[i],data.ammunition[i]);
                if(trailMarbles.Count==0) trailWaveDelay=.5f;
            }
            captureBoard=()=>JsonUtility.ToJson(new TrailRound {
                wave=trailStage, shot=trailShot, reserve=trailQueued,
                colors=trailMarbles.Select(m=>m.Color).ToArray(), combo=trailMarbles.Select(m=>m.Combo).ToArray(),
                distance=trailMarbles.Select(m=>m.Distance).ToArray(),
                flying=trailBalls.Select(b=>b.position).ToArray(), velocity=trailBalls.Select(b=>b.velocity).ToArray(),
                ammunition=trailBalls.Select(b=>b.color).ToArray()
            });
            AimTrail(Vector2.up*150,false);
            BindPlayInput(FullTapArea(),p=>AimTrail(BoardPoint(p),true),p=>AimTrail(BoardPoint(p),true),p=>FireTrail(BoardPoint(p)));
            BoardScore();
            DrawTrail();
            tick=()=>AdvanceTrail(Time.unscaledDeltaTime);
        }

        private void NewWave()
        {
            PlayGameSound("slide_up", .45f);
            for(int i=0;i<level.initial+Math.Min(12,(trailStage-1)*3);i++)
            {
                int color=random.Next(level.count);
                if(i>1 && trailMarbles[i-1].Color==color && trailMarbles[i-2].Color==color)
                    color=(color+1)%level.count;
                trailMarbles.Add(CreateMarble(color,260-i*MarbleSize,1));
            }
            trailShot=NewTrailColor();
            trailQueued=NewTrailColor();
        }

        private MarbleGraphic TrailOrb(string name,int color,float size) =>
            TrailArt(actionField,name,MarbleGraphic.Part.Orb,MarbleColors[color],size,size);

        private TrailMarble CreateMarble(int color,float distance,int combo) =>
            new() { Color=color,Distance=distance,Combo=combo,Rect=TrailOrb("Marble",color,MarbleSize).rectTransform };

        private int NewTrailColor()=>trailMarbles.Count==0 ? 0 : trailMarbles[random.Next(trailMarbles.Count)].Color;

        private Vector2 TrailPoint(float distance)
        {
            if(distance<=0) return marbleTrail[0];
            if(distance>=trailLength) return marbleTrail[^1];
            int n=Array.BinarySearch(trailOffsets,distance);
            if(n>=0) return marbleTrail[n];
            n=~n;
            return Vector2.Lerp(marbleTrail[n-1],marbleTrail[n],Mathf.InverseLerp(trailOffsets[n-1],trailOffsets[n],distance));
        }

        private void AimTrail(Vector2 target,bool aiming)
        {
            if(target.magnitude>53) trailDirection=target.normalized;
            float angle=Mathf.Atan2(trailDirection.y,trailDirection.x)*Mathf.Rad2Deg-90;
            trailBarrel.localEulerAngles=Vector3.forward*angle;
            trailLauncher.color=MarbleColors[trailShot];
            trailReserve.color=MarbleColors[trailQueued];
            PositionAmmunition();
            if(!trailGuide) return;
            bool visible=aiming && target.magnitude>53;
            trailGuide.gameObject.SetActive(visible);
            if(visible) DrawSight();
        }

        private void PositionAmmunition()
        {
            float load=Mathf.SmoothStep(0,1,1-trailReload/.115f);
            trailLauncher.rectTransform.anchoredPosition=trailDirection*Mathf.Lerp(-10,55,load);
            trailLauncher.rectTransform.localScale=Vector3.one*Mathf.Lerp(.58f,1,load);
            trailReserve.rectTransform.anchoredPosition=-trailDirection*10;
            trailReserve.rectTransform.localScale=Vector3.one*Mathf.Clamp01(load*1.7f);
        }

        private void DrawSight()
        {
            // End at the visible rim of the first hit. Shots start at the center
            // of the loaded ball, but the line begins just outside its face.
            const float muzzle=55+MarbleSize*.5f;
            float length=950;
            foreach(var marble in trailMarbles)
            {
                if(marble.Distance<0) break;
                Vector2 point=TrailPoint(marble.Distance);
                float along=Vector2.Dot(point,trailDirection);
                float side=(point-trailDirection*along).sqrMagnitude;
                if(along<=55 || side>MarbleSize*MarbleSize*.92f) continue;
                length=Mathf.Min(length,along-Mathf.Sqrt(Mathf.Max(0,MarbleSize*MarbleSize*.25f-side)));
            }
            trailGuide.sizeDelta=new Vector2(7,Mathf.Max(0,length-muzzle));
            trailGuide.anchoredPosition=trailDirection*muzzle;
            trailGuide.localRotation=trailBarrel.localRotation;
        }

        private void FireTrail(Vector2 target)
        {
            if(trailGuide) trailGuide.gameObject.SetActive(false);
            if(ended || trailLost>0 || trailMarbles.Count==0) return;
            AimTrail(target,false);
            if(target.magnitude<=53) (trailShot,trailQueued)=(trailQueued,trailShot);
            else
            {
                LaunchTrail(trailDirection*55,trailDirection*1120,trailShot);
                trailShot=trailQueued;
                trailQueued=NewTrailColor();
                PlayGameSound("slide_up");
            }
            trailReload=.115f;
            AimTrail(target,false);
        }

        private void LaunchTrail(Vector2 position,Vector2 velocity,int color)
        {
            var r=TrailOrb("Shot",color,MarbleSize).rectTransform;
            r.anchoredPosition=position;
            trailBalls.Add(new TrailBall { position=position,velocity=velocity,color=color,view=r });
        }

        private void AdvanceTrail(float dt)
        {
            if(ended) return;
            if(trailReload>0)
            {
                trailReload=Mathf.Max(0,trailReload-dt);
                PositionAmmunition();
            }
            if(trailLost>0)
            {
                trailLost+=dt;
                if(trailLost>.45f) Finish("Tunnel reached",revive:()=>{
                    foreach(var m in trailMarbles) m.Distance-=trailLength*.32f;
                    trailLost=0;
                    DrawTrail();
                });
                return;
            }
            if(trailWaveDelay>0)
            {
                trailWaveDelay-=dt;
                if(trailWaveDelay>0) return;
                trailStage++;
                NewWave();
                AimTrail(Vector2.zero,false);
            }
            // Substep so two fast shots cannot tunnel through a moving marble on a slow frame.
            while(dt>0 && trailMarbles.Count>0)
            {
                float step=Mathf.Min(dt,.009f);
                dt-=step;
                AdvanceChain(step);
                for(int i=0;i<trailBalls.Count && trailMarbles.Count>0;i++)
                {
                    var ball=trailBalls[i];
                    ball.position+=ball.velocity*step;
                    ball.view.anchoredPosition=ball.position;
                    int hit=-1;
                    float nearest=MarbleSize*MarbleSize*.92f;
                    for(int j=0;j<trailMarbles.Count;j++)
                    {
                        var m=trailMarbles[j];
                        if(m.Distance<0) break;
                        float sqr=(TrailPoint(m.Distance)-ball.position).sqrMagnitude;
                        if(sqr<nearest) { nearest=sqr; hit=j; }
                    }
                    if(hit>=0) InsertMarble(hit,ball.position,ball.color);
                    else if(Mathf.Abs(ball.position.x)<380 && Mathf.Abs(ball.position.y)<535) continue;
                    Destroy(ball.view.gameObject);
                    trailBalls.RemoveAt(i--);
                }
                if(trailMarbles.Count>0 && trailMarbles[0].Distance>=trailLength)
                {
                    trailLost=.001f;
                    if(trailGuide) trailGuide.gameObject.SetActive(false);
                    break;
                }
            }
            if(trailMarbles.Count==0)
            {
                trailWaveDelay=.65f;
                if(trailGuide) trailGuide.gameObject.SetActive(false);
                foreach(var ball in trailBalls) Destroy(ball.view.gameObject);
                trailBalls.Clear();
            }
            DrawTrail();
        }

        private void AdvanceChain(float dt)
        {
            float speed=level.speed*(level.endless?1:1+.08f*(trailStage-1));
            int gap=-1;
            for(int i=1;i<trailMarbles.Count;i++)
                if(trailMarbles[i-1].Distance-trailMarbles[i].Distance>MarbleSize+.1f) { gap=i; break; }
            bool attract=gap>0 && trailMarbles[gap-1].Color==trailMarbles[gap].Color;
            float forward=speed*dt;
            float retreat=0;
            if(gap>0) retreat=Mathf.Max(attract ? -350*dt : 0,
                trailMarbles[gap].Distance+forward+MarbleSize-trailMarbles[gap-1].Distance);
            for(int i=0;i<trailMarbles.Count;i++)
            {
                var marble = trailMarbles[i];
                float previous = marble.Distance;
                marble.Distance += i<gap ? retreat : forward;
                if (previous < 0 && marble.Distance >= 0) PlayGameSound("slide_up", .4f);
            }
            if(gap>0 && trailMarbles[gap-1].Distance-trailMarbles[gap].Distance<=MarbleSize+.1f)
            {
                int combo=trailMarbles[gap].Combo;
                trailMarbles[gap].Combo=1;
                if(attract) ResolveMarbles(gap,combo);
            }
        }

        private void InsertMarble(int hit,Vector2 contact,int color)
        {
            float s=trailMarbles[hit].Distance;
            bool ahead=Vector2.Dot(contact-TrailPoint(s),TrailPoint(s+3)-TrailPoint(s-3))>=0;
            int n=ahead?hit:hit+1;
            float target=ahead ? s+MarbleSize : s;
            if(n<trailMarbles.Count) target=Mathf.Max(target,trailMarbles[n].Distance+MarbleSize);
            trailMarbles.Insert(n,CreateMarble(color,target,1));
            for(int i=n-1;i>=0;i--)
                trailMarbles[i].Distance=Mathf.Max(trailMarbles[i].Distance,trailMarbles[i+1].Distance+MarbleSize);
            PlayScaleFeedback(trailMarbles[n].Rect,.72f,.12f);
            ResolveMarbles(n,1);
        }

        private void ResolveMarbles(int at,int combo)
        {
            int a=at,b=at,color=trailMarbles[at].Color;
            bool Linked(int i,int j)=>trailMarbles[j].Color==color &&
                Mathf.Abs(trailMarbles[i].Distance-trailMarbles[j].Distance)<=MarbleSize+.1f;
            while(a>0 && Linked(a,a-1)) a--;
            while(b+1<trailMarbles.Count && Linked(b,b+1)) b++;
            if(b-a<2) return;
            for(int i=a;i<=b;i++)
            {
                var m=trailMarbles[i];
                if(m.Distance>=0) Spark(TrailPoint(m.Distance),MarbleColors[color],6);
                Destroy(m.Rect.gameObject);
            }
            int points=(b-a+1)*combo;
            trailMarbles.RemoveRange(a,b-a+1);
            if(a>0 && a<trailMarbles.Count) trailMarbles[a].Combo=combo+1;
            score+=points;
            trailCombo.text=combo>1 ? $"+{points}   ×{combo}" : "+"+points;
            trailComboUntil=gameplayTime+.75f;
            PlayGameSound("pop", .7f, 1f + (combo - 1) * .05f);
            BoardScore();
            if(trailMarbles.Count==0) return;
            if(!trailMarbles.Any(m=>m.Color==trailShot)) trailShot=NewTrailColor();
            if(!trailMarbles.Any(m=>m.Color==trailQueued)) trailQueued=NewTrailColor();
            AimTrail(trailDirection*100,trailGuide && trailGuide.gameObject.activeSelf);
        }

        private void DrawTrail()
        {
            if(trailGuide && trailGuide.gameObject.activeSelf) DrawSight();
            bool danger=trailMarbles.Count>0 && trailMarbles[0].Distance>trailLength-MarbleSize*5;
            trailTunnel.color=danger ? new Color32(205,58,83,255) : new Color32(45,49,58,255);
            trailTunnel.rectTransform.localEulerAngles=Vector3.back*(gameplayTime*32);
            trailCombo.enabled=gameplayTime<trailComboUntil;
            foreach(var m in trailMarbles)
            {
                bool shown=m.Distance>=0;
                if(m.Rect.gameObject.activeSelf!=shown) m.Rect.gameObject.SetActive(shown);
                if(shown) m.Rect.anchoredPosition=TrailPoint(m.Distance);
            }
        }
    }
}
