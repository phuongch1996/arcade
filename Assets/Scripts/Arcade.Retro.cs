using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private CellView[] retroCells;
        private int retroWidth, retroHeight;
        private Vector2 retroUnit;
        private float retroClock;
        private bool retroRunning;

        private void MakeRetro(int width, int height, float unit, Color color) =>
            MakeRetro(width, height, new Vector2(unit, unit), color);

        private void MakeRetro(int width, int height, Vector2 unit, Color color)
        {
            retroWidth = width;
            retroHeight = height;
            retroUnit = unit;
            retroClock = 0;
            retroRunning = false;
            retroCells = null;
            MakeActionField(height * unit.y, color, width * unit.x);
        }

        private Vector2 RetroPoint(float x, float y) =>
            new((x - (retroWidth - 1) * .5f) * retroUnit.x, ((retroHeight - 1) * .5f - y) * retroUnit.y);

        private RectTransform RetroShape(string name, Color color, float width, float height,
            float x, float y, string artwork = null)
        {
            var position = RetroPoint(x, y);
            return Shape(name, color, width * retroUnit.x, height * retroUnit.y, position.x, position.y, artwork);
        }

        private bool RetroPointer(out Vector2 position) => RetroPointer(Input.mousePosition, out position);

        private bool RetroPointer(Vector2 screenPoint, out Vector2 position)
        {
            bool inside = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                actionField, screenPoint, canvas.worldCamera, out Vector2 point) && actionField.rect.Contains(point);
            position = new Vector2(point.x / retroUnit.x, -point.y / retroUnit.y) +
                new Vector2((retroWidth - 1) * .5f, (retroHeight - 1) * .5f);
            return inside;
        }

        private bool StepRetro(float interval)
        {
            retroClock += Time.unscaledDeltaTime;
            if (retroClock < interval) return false;
            retroClock -= interval;
            return true;
        }

        private readonly List<int> snake = new();
        private int snakeFood;
        private Vector2Int snakeVector, snakeNext;

        private void StartSnake()
        {
            MakeRetro(level.columns, level.rows, 35, new Color32(23, 60, 46, 255));
            retroCells = MakeFieldCells(retroWidth, retroHeight, retroUnit.x, 0);
            snake.Clear();
            int head = retroHeight / 2 * retroWidth + retroWidth / 2;
            snake.AddRange(new[] { head, head - 1, head - 2 });
            snakeVector = snakeNext = Vector2Int.right;
            SpawnSnakeFood();
            actionField.gameObject.AddComponent<ArcadeSwipe>().Move = (_, x, y) => OrientSnake(x, y);
            SetGameStatus("Swipe to begin");
            DrawSnake();
            tick = () =>
            {
                ReadDirections(OrientSnake);
                if (retroRunning && StepRetro(level.speed)) AdvanceSnake();
            };
        }

        private void OrientSnake(int dx, int dy)
        {
            if (ended) return;
            var next = new Vector2Int(dx, dy);
            if (next == -snakeVector) return;
            snakeNext = next;
            retroRunning = true;
        }

        private void SpawnSnakeFood()
        {
            var free = Enumerable.Range(0, retroWidth * retroHeight).Where(at => !snake.Contains(at)).ToArray();
            if (free.Length == 0) Finish("Board filled");
            else snakeFood = free[random.Next(free.Length)];
        }

        private void AdvanceSnake()
        {
            snakeVector = snakeNext;
            int at = Neighbor(snake[0], retroWidth, retroHeight, snakeVector.x, snakeVector.y);
            bool grow = at == snakeFood;
            if (at < 0 || snake.Take(snake.Count - (grow ? 0 : 1)).Contains(at))
            {
                Finish($"Run ended. {score} eaten", revive: ReviveSnake);
                return;
            }
            if (!grow) snake.RemoveAt(snake.Count - 1);
            snake.Insert(0, at);
            if (grow) { score++; PlayGameSound("crunch"); SpawnSnakeFood(); }
            DrawSnake();
            if (!ended) SetGameStatus($"Food eaten {score}");
        }

        private void ReviveSnake()
        {
            snake.Clear();
            int head = retroHeight / 2 * retroWidth + retroWidth / 2;
            snake.AddRange(new[] { head, head - 1, head - 2 });
            snakeVector = snakeNext = Vector2Int.right;
            if (snake.Contains(snakeFood)) SpawnSnakeFood();
            retroRunning = false;
            retroClock = 0;
            SetGameStatus("Swipe to continue");
            DrawSnake();
        }

        private void DrawSnake()
        {
            for (int i = 0; i < retroCells.Length; i++)
            {
                int position = snake.IndexOf(i);
                string key = null;
                float angle = 0;
                Color color = Accent;
                if (position == 0)
                {
                    key = "Pieces/SnakeHead";
                    angle = GridAngle(snakeVector.x, snakeVector.y);
                }
                else if (position > 0)
                {
                    int next = snake[position - 1], dx = next % retroWidth - i % retroWidth,
                        dy = next / retroWidth - i / retroWidth;
                    key = position == snake.Count - 1 ? "Pieces/SnakeTail" : "Pieces/SnakeStraight";
                    angle = GridAngle(dx, dy);
                    if (position + 1 < snake.Count)
                    {
                        int other = snake[position + 1];
                        int ox = other % retroWidth - i % retroWidth, oy = other / retroWidth - i / retroWidth;
                        if (dx != 0 && oy != 0 || dy != 0 && ox != 0)
                        {
                            int horizontal = dx + ox, vertical = dy + oy;
                            key = horizontal == vertical ? "Pieces/SnakeLeft" : "Pieces/SnakeRight";
                            angle = horizontal > 0 ? 180 : 0;
                        }
                    }
                }
                else if (!ended && i == snakeFood) { key = "Pieces/SnakeFruit"; color = Gold; }
                Paint(retroCells[i], Color.clear);
                var cell = retroCells[i];
                PaintIcon(cell, key, color, angle);
                if (cell.Icon != null)
                {
                    cell.Icon.rectTransform.offsetMin = Vector2.zero;
                    cell.Icon.rectTransform.offsetMax = Vector2.zero;
                }
            }
        }

        private static float GridAngle(int x, int y) => x == 1 ? 0 : x == -1 ? 180 : y == -1 ? 90 : -90;

        private Vector2 pongBall, pongVelocity;
        private float pongPlayer, pongCpu;
        private int pongRival;
        private RectTransform pongLeft, pongRight, pongGraphic;
        private bool PongHumanRight => !level.local && level.second;

        private void StartPong()
        {
            var court = new Color32(20, 51, 69, 255);
            MakeRetro(14, 14, new Vector2(78, 23), court);
            var marking = new Color32(93, 154, 173, 165);
            RetroShape("Top line", marking, 14, .07f, 6.5f, -.44f);
            RetroShape("Bottom line", marking, 14, .07f, 6.5f, 13.44f);
            Shape("Center circle", marking, 84, 84, 0, 0, "UI/circle_96");
            Shape("Circle interior", court, 80, 80, 0, 0, "UI/circle_96");
            for (int y = 0; y < 14; y++)
                RetroShape("Center dash", marking, .08f, .48f, 6.5f, y);
            pongLeft = Shape("Left paddle", Accent, 18, 3 * retroUnit.y, 0, 0, "Pieces/PongPaddle");
            pongRight = Shape("Right paddle", Coral, 18, 3 * retroUnit.y, 0, 0, "Pieces/PongPaddle");
            pongGraphic = Shape("Ball", Ink, 17, 17, 0, 0, "UI/circle_96");
            pongPlayer = pongCpu = 6.5f;
            pongRival = 0;
            ServePong(1);
            DrawPong();
            tick = TickPong;
        }

        private void ShiftPaddle(float amount)
        {
            if (ended) return;
            SetPongPaddle(PongHumanRight, (PongHumanRight ? pongCpu : pongPlayer) + amount);
            DrawPong();
        }

        private void SetPongPaddle(bool right, float position)
        {
            if (right) pongCpu = Mathf.Clamp(position, 1, retroHeight - 2);
            else pongPlayer = Mathf.Clamp(position, 1, retroHeight - 2);
            retroRunning = true;
        }

        private void ServePong(int direction)
        {
            pongBall = new Vector2((retroWidth - 1) * .5f, (retroHeight - 1) * .5f);
            pongVelocity = new Vector2(direction * 6.2f, random.Next(2) == 0 ? -2.25f : 2.25f);
            retroRunning = false;
        }

        private void TickPong()
        {
            float delta = Mathf.Min(.05f, Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Space)) retroRunning = true;
            if (Input.GetKey(KeyCode.UpArrow)) ShiftPaddle(-delta * 10);
            else if (Input.GetKey(KeyCode.DownArrow)) ShiftPaddle(delta * 10);
            if (level.local)
            {
                if (Input.GetKey(KeyCode.W)) SetPongPaddle(true, pongCpu - delta * 10);
                else if (Input.GetKey(KeyCode.S)) SetPongPaddle(true, pongCpu + delta * 10);
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var touch = Input.GetTouch(i);
                    if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled ||
                        !RetroPointer(touch.position, out var touchPoint)) continue;
                    SetPongPaddle(touchPoint.x > (retroWidth - 1) * .5f, touchPoint.y);
                }
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0) && RetroPointer(out Vector2 pointer))
                SetPongPaddle(PongHumanRight || level.local && pointer.x > (retroWidth - 1) * .5f, pointer.y);
            else if (!level.local && Input.GetMouseButton(0) && RetroPointer(out pointer))
                SetPongPaddle(PongHumanRight, pointer.y);
            if (!retroRunning) return;
            if (!level.local)
            {
                float target = Mathf.Clamp(pongBall.y, 1, retroHeight - 2);
                float weight = 1 - Mathf.Pow(1 - level.speed, delta * 60);
                if (PongHumanRight) pongPlayer = Mathf.Lerp(pongPlayer, target, weight);
                else pongCpu = Mathf.Lerp(pongCpu, target, weight);
            }
            Vector2 before = pongBall;
            pongBall += pongVelocity * delta;
            if (pongBall.y < 0 || pongBall.y > retroHeight - 1)
            {
                pongBall.y = Mathf.Clamp(pongBall.y, 0, retroHeight - 1);
                pongVelocity.y *= -1;
            }
            if (pongVelocity.x < 0 && before.x > .55f && pongBall.x <= .55f && Mathf.Abs(pongBall.y - pongPlayer) <= 1.65f)
                BouncePong(1, pongPlayer);
            if (pongVelocity.x > 0 && before.x < retroWidth - 1.55f && pongBall.x >= retroWidth - 1.55f &&
                Mathf.Abs(pongBall.y - pongCpu) <= 1.55f)
                BouncePong(-1, pongCpu);
            if (pongBall.x < -.4f || pongBall.x > retroWidth - .6f)
            {
                bool point = pongBall.x > 0;
                if (point) score++; else pongRival++;
                if (score == level.goal || pongRival == level.goal)
                {
                    bool won = level.local || (score == level.goal) != PongHumanRight;
                    string winner = level.local ? (score > pongRival ? "P1 wins" : "P2 wins") : (won ? "You win" : "CPU wins");
                    string result = $"{winner}   {score}–{pongRival}";
                    if (PongHumanRight) score = pongRival;
                    Finish(result, won);
                    return;
                }
                ServePong(point ? -1 : 1);
            }
            DrawPong();
        }

        private void BouncePong(int dir, float paddle)
        {
            PlayGameSound("click", .6f);
            pongVelocity.x = dir * Mathf.Min(14, Mathf.Abs(pongVelocity.x) + .55f);
            pongVelocity.y = Mathf.Clamp((pongBall.y - paddle) * 4.6f, -7, 7);
        }

        private void DrawPong()
        {
            string left = level.local ? "P1" : PongHumanRight ? "CPU" : "You";
            string right = level.local ? "P2" : PongHumanRight ? "You" : "CPU";
            SetGameStatus($"{left} {score} – {pongRival} {right}", retroRunning ? "" : "Drag to serve");
            pongLeft.anchoredPosition = RetroPoint(.33f, pongPlayer);
            pongRight.anchoredPosition = RetroPoint(retroWidth - 1.33f, pongCpu);
            pongGraphic.anchoredPosition = RetroPoint(pongBall.x, pongBall.y);
        }

        private static readonly Vector2Int[][] Tetrominos =
        {
            new[] { new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(2,0) },
            new[] { new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(0,1), new Vector2Int(1,1) },
            new[] { new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(0,1) },
            new[] { new Vector2Int(-1,1), new Vector2Int(0,1), new Vector2Int(0,0), new Vector2Int(1,0) },
            new[] { new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(0,1), new Vector2Int(1,1) },
            new[] { new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(1,1) },
            new[] { new Vector2Int(-1,1), new Vector2Int(-1,0), new Vector2Int(0,0), new Vector2Int(1,0) }
        };
        private readonly Queue<int> tetrisBag = new();
        private Vector2Int[] fallingShape;
        private int tetrisPiece, tetrisX, tetrisY, tetrisLines;

        private void StartTetris()
        {
            MakeRetro(level.columns, level.rows, 31, Background);
            retroCells = MakeFieldCells(retroWidth, retroHeight, retroUnit.x, 2, kind: ButtonKind.Tile);
            board = new int[retroWidth * retroHeight];
            tetrisBag.Clear();
            tetrisLines = 0;
            tetrisTouch = tetrisSoftDrop = false;
            AddUndoRow();
            NextTetrisPiece();
            DrawTetris();
            tick = () =>
            {
                ReadDirections((x,y) =>
                {
                    if (y == -1) RotateTetris();
                    else MoveTetris(x,y);
                });
                ReadBlockTouch();
                if (Input.GetKeyDown(KeyCode.Space)) DropTetris();
                float interval = level.endless ? level.speed : Mathf.Max(.01f, level.speed * Mathf.Pow(.8f, score / 1000));
                if (!ended && retroRunning && StepRetro(tetrisSoftDrop ? Mathf.Min(.055f, interval) : interval)) MoveTetris(0,1);
            };
        }

        private bool tetrisTouch, tetrisSoftDrop;
        private Vector2 blockPress;
        private int blockShift;

        private void ReadBlockTouch()
        {
            if (Input.GetMouseButtonDown(0))
            {
                tetrisTouch = RetroPointer(out blockPress);
                blockShift = 0;
                tetrisSoftDrop = false;
            }
            if (!tetrisTouch) return;
            if (!Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0))
            {
                tetrisTouch = tetrisSoftDrop = false;
                return;
            }
            RetroPointer(out var point);
            Vector2 delta = point - blockPress;
            int shift = Mathf.Clamp((int)delta.x, -retroWidth, retroWidth);
            while (blockShift != shift)
            {
                int step = Math.Sign(shift - blockShift);
                MoveTetris(step, 0);
                blockShift += step;
            }
            if (delta.y > .8f) retroRunning = tetrisSoftDrop = true;
            if (!Input.GetMouseButtonUp(0)) return;
            tetrisTouch = false;
            if (tetrisSoftDrop) DropTetris();
            else if (shift == 0) RotateTetris();
            tetrisSoftDrop = false;
        }

        private void NextTetrisPiece()
        {
            tetrisTouch = tetrisSoftDrop = false;
            retroClock = 0;
            if (tetrisBag.Count == 0)
                foreach (int value in Order(Tetrominos.Length)) tetrisBag.Enqueue(value);
            tetrisPiece = tetrisBag.Dequeue();
            fallingShape = (Vector2Int[])Tetrominos[tetrisPiece].Clone();
            tetrisX = 4;
            tetrisY = 0;
            if (!FitsTetris(fallingShape, tetrisX, tetrisY)) Finish($"Stack reached the top. {tetrisLines} lines", revive: ReviveTetris);
        }

        private bool FitsTetris(Vector2Int[] shape, int x, int y)
        {
            foreach (Vector2Int part in shape)
            {
                int cx = x + part.x, cy = y + part.y;
                if (cx < 0 || cx >= retroWidth || cy >= retroHeight || cy >= 0 && board[cy * retroWidth + cx] != 0)
                    return false;
            }
            return true;
        }

        private void MoveTetris(int dx, int dy)
        {
            if (ended) return;
            retroRunning = true;
            if (FitsTetris(fallingShape, tetrisX + dx, tetrisY + dy)) { tetrisX += dx; tetrisY += dy; }
            else if (dy == 1)
            {
                RememberTetrisPiece();
                LockTetris();
            }
            DrawTetris();
        }

        private void RotateTetris()
        {
            if (ended) return;
            retroRunning = true;
            if (tetrisPiece == 1) return;
            var rotated = fallingShape.Select(p => new Vector2Int(-p.y, p.x)).ToArray();
            foreach (int offset in new[] { 0, -1, 1, -2, 2 })
            {
                if (!FitsTetris(rotated, tetrisX + offset, tetrisY)) continue;
                fallingShape = rotated;
                tetrisX += offset;
                DrawTetris();
                return;
            }
        }

        private void DropTetris()
        {
            if (ended) return;
            retroRunning = true;
            RememberTetrisPiece();
            while (FitsTetris(fallingShape, tetrisX, tetrisY + 1)) tetrisY++;
            LockTetris();
            DrawTetris();
        }

        private void RememberTetrisPiece()
        {
            var previous = (int[])board.Clone();
            var shape = (Vector2Int[])fallingShape.Clone();
            var bag = tetrisBag.ToArray();
            int x = tetrisX, y = tetrisY, piece = tetrisPiece, points = score, lines = tetrisLines;
            RememberMove(() =>
            {
                board = previous;
                fallingShape = shape;
                tetrisBag.Clear();
                foreach (int next in bag) tetrisBag.Enqueue(next);
                (tetrisX, tetrisY, tetrisPiece, score, tetrisLines) = (x, y, piece, points, lines);
                retroClock = 0;
                DrawTetris();
            });
        }

        private void ReviveTetris()
        {
            Array.Clear(board, 0, retroWidth * 5);
            tetrisX = 4;
            tetrisY = 0;
            fallingShape = (Vector2Int[])Tetrominos[tetrisPiece].Clone();
            retroClock = 0;
            DrawTetris();
        }

        private void LockTetris()
        {
            if (fallingShape.Any(p => p.y + tetrisY < 0))
            {
                Finish($"Stack reached the top. {tetrisLines} lines", revive: ReviveTetris);
                return;
            }
            foreach (var p in fallingShape) board[(tetrisY + p.y) * retroWidth + tetrisX + p.x] = tetrisPiece + 1;
            int write = retroHeight - 1, cleared = 0;
            for (int read = retroHeight - 1; read >= 0; read--)
            {
                bool full = true;
                for (int x = 0; x < retroWidth; x++) full &= board[read * retroWidth + x] != 0;
                if (full) { cleared++; continue; }
                if (write != read) Array.Copy(board, read * retroWidth, board, write * retroWidth, retroWidth);
                write--;
            }
            if (write >= 0) Array.Clear(board, 0, (write + 1) * retroWidth);
            if (cleared > 0) PlayGameSound("shatter");
            tetrisLines += cleared;
            score += 5 * cleared * (cleared + 1);
            NextTetrisPiece();
        }

        private void DrawTetris()
        {
            if (!ended) SetGameStatus($"Score {score}", retroRunning ? $"{tetrisLines} rows" : "Swipe to start");
            for (int i = 0; i < retroCells.Length; i++)
            {
                int x = i % retroWidth, y = i / retroWidth;
                int piece = board[i];
                if (!ended && fallingShape.Any(p => p.x + tetrisX == x && p.y + tetrisY == y))
                    piece = tetrisPiece + 1;
                Paint(retroCells[i], piece > 0 ? GameColors[piece - 1] : Panel);
            }
        }

        private sealed class SpringColumn
        {
            public float Left, Width;
            public RectTransform Body;
            public float Right => Left + Width;
        }

        private const float SpringUnits = 42f, SpringSpan = 720f / SpringUnits;
        private const float SpringOrigin = SpringSpan * .25f, SpringFloor = .129f;
        private const float SpringHalfFoot = 18f / SpringUnits, SpringMaxJump = 10.5f;
        private static readonly Color SpringBlue = new Color32(28, 66, 245, 255);
        private readonly List<SpringColumn> springColumns = new();
        private SpringColumn springCurrent;
        private float bounceCharge, bounceTime, bounceDistance, bounceLandedAt, bounceStartTime;
        private float springScroll, springScrollDistance;
        private bool bounceHeld, bounceAirborne, springFalling;
        private RectTransform springPower, springBody;

        private RectTransform SpringShape(string name, Color color)
        {
            var rect = Element(name, actionField);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadArt("UI/Tile");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private void StartBounce()
        {
            actionField = Element("Spring playfield", page);
            actionField.SetAsFirstSibling();
            actionField.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(actionField);
            // This playfield bypasses the page layout, including its reserved bottom strip.
            actionField.offsetMin = Vector2.up * page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            actionField.gameObject.AddComponent<RectMask2D>();
            actionField.gameObject.AddComponent<Image>().color = Color.clear;
            springColumns.Clear();
            springScroll = springScrollDistance = 0;
            bounceCharge = bounceTime = bounceDistance = bounceLandedAt = 0;
            bounceHeld = bounceAirborne = springFalling = false;
            springCurrent = CreateSpringColumn();
            springCurrent.Width = 3.4f;
            springCurrent.Left = SpringOrigin - springCurrent.Width * .5f;
            springColumns.Add(springCurrent);
            while (springColumns[^1].Left < SpringSpan + SpringMaxJump) AppendSpringColumn(CreateSpringColumn());
            springBody = SpringShape("Jumper", new Color32(255,30,15,255));
            springBody.sizeDelta = new Vector2(0,64);
            springBody.pivot = new Vector2(.5f,0);
            var jumper = springBody.GetComponent<Image>();
            jumper.type = Image.Type.Simple;
            SetArt(jumper,"Pocket/Jump",Color.white,false);
            var gauge = SpringShape("Power track",SpringBlue);
            gauge.anchorMin = new Vector2(.9f,.345f);
            gauge.anchorMax = new Vector2(.955f,.655f);
            gauge.sizeDelta = Vector2.zero;
            springPower = SpringShape("Power",Gold);
            springPower.SetParent(gauge,false);
            springPower.anchorMin = Vector2.zero;
            springPower.anchorMax = Vector2.right;
            springPower.sizeDelta = Vector2.zero;
            status.fontStyle = FontStyle.Normal;
            gameStatusPanel.GetComponent<VerticalLayoutGroup>().padding.top = 42;
            Size(gameStatusPanel, -1, 134);
            RefreshSpringScore();
            var triggers = actionField.gameObject.AddComponent<EventTrigger>();
            actionField.GetComponent<Image>().raycastTarget = true;
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => ChargeBounce());
            triggers.triggers.Add(down);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => LaunchBounce());
            triggers.triggers.Add(up);
            RefreshSpringScore();
            DrawBounce();
            tick = TickBounce;
        }

        private SpringColumn CreateSpringColumn()
        {
            var pillar = SpringShape("Pillar",SpringBlue);
            pillar.SetAsFirstSibling();
            return new SpringColumn { Body = pillar };
        }

        private void AppendSpringColumn(SpringColumn column)
        {
            var previous = springColumns[^1];
            float distance = Mathf.Lerp(level.initial, level.goal, (float)random.NextDouble()) / SpringUnits;
            column.Width = Mathf.Lerp(level.columns, level.rows, (float)random.NextDouble()) / SpringUnits;
            column.Left = Mathf.Max(previous.Right + .95f, previous.Left + previous.Width * .5f + distance - .25f);
            springColumns.Add(column);
        }

        private void RefreshSpringScore() =>
            SetGameStatus(score.ToString(), $"Best {PlayerPrefs.GetInt(LevelScoreKey())}");

        private void ChargeBounce()
        {
            if (ended || GameplayPaused || bounceAirborne || springFalling || bounceHeld) return;
            bounceCharge = 0;
            bounceStartTime = gameplayTime;
            bounceHeld = true;
        }

        private void LaunchBounce()
        {
            if (ended || !bounceHeld || bounceAirborne) return;
            bounceHeld = false;
            bounceAirborne = true;
            PlayGameSound("whoosh", .45f);
            bounceTime = 0;
            bounceDistance = bounceCharge * SpringMaxJump;
            springPower.anchorMax = Vector2.right;
        }

        private void TickBounce()
        {
            if (Input.GetKeyDown(KeyCode.Space)) ChargeBounce();
            if (Input.GetKeyUp(KeyCode.Space)) LaunchBounce();
            AdvanceBounce(Time.unscaledDeltaTime);
        }

        private void AdvanceBounce(float delta)
        {
            if (springFalling)
            {
                const float fallDuration = .36f;
                bounceTime += delta;
                float t = Mathf.Clamp01(bounceTime / fallDuration);
                float depth = actionField.rect.height * SpringFloor + springBody.rect.height;
                springBody.anchoredPosition = Vector2.down * (depth * t * (.55f + .45f * t));
                if (bounceTime < fallDuration + .1f) return;
                springFalling = false;
                Finish($"Missed the platform. Score {score}", revive: () =>
                {
                    bounceLandedAt = gameplayTime;
                    DrawBounce();
                });
                return;
            }
            if (bounceHeld)
            {
                bounceCharge = Mathf.PingPong((gameplayTime - bounceStartTime) / level.seconds, 1);
                springPower.anchorMax = new Vector2(1, bounceCharge);
            }
            if (!bounceAirborne && springScroll <= 0) return;
            springScroll = Mathf.Max(0, springScroll - delta / .36f);
            if (bounceAirborne) bounceTime += delta / .85f;
            DrawBounce();
            if (!bounceAirborne || bounceTime < 1) return;
            bounceAirborne = false;
            float end = SpringOrigin + bounceDistance;
            // Any overlap between the feet and a pillar supports the jumper.
            var landed = springColumns.Find(c => end + SpringHalfFoot >= c.Left && end - SpringHalfFoot <= c.Right);
            if (landed == null)
            {
                // Keep the last jump position over the gap while falling below the ledge.
                springFalling = true;
                bounceTime = 0;
                return;
            }

            float delay = bounceStartTime - bounceLandedAt;
            int quickBonus = delay < .5f ? Mathf.FloorToInt((.5f - delay) * 20) + 1 : 0;
            if (landed != springCurrent)
                score += 10 + quickBonus + Mathf.FloorToInt(bounceDistance * SpringUnits / 10);
            bounceLandedAt = gameplayTime;
            springCurrent = landed;
            foreach (var column in springColumns) column.Left -= bounceDistance;
            springScrollDistance = bounceDistance;
            springScroll = 1;
            // Only recycle pillars that were fully outside the viewport before scrolling.
            while (springColumns[0].Right + bounceDistance < -.5f)
            {
                var old = springColumns[0];
                springColumns.RemoveAt(0);
                AppendSpringColumn(old);
            }
            while (springColumns[^1].Left < SpringSpan + SpringMaxJump) AppendSpringColumn(CreateSpringColumn());
            RefreshSpringScore();
            DrawBounce();
        }

        private void DrawBounce()
        {
            float offset = springScrollDistance * Mathf.SmoothStep(0, 1, springScroll);
            foreach (var column in springColumns)
            {
                column.Body.anchorMin = new Vector2((column.Left + offset) / SpringSpan, 0);
                column.Body.anchorMax = new Vector2((column.Right + offset) / SpringSpan, SpringFloor);
                column.Body.sizeDelta = Vector2.zero;
                column.Body.anchoredPosition = Vector2.zero;
            }
            float t = bounceAirborne ? Mathf.Clamp01(bounceTime) : 0;
            float x = (SpringOrigin + offset + t * bounceDistance) / SpringSpan;
            float y = SpringFloor + 4 * t * (1 - t) * (.07f + .35f * bounceCharge);
            springBody.anchorMin = new Vector2(x - SpringHalfFoot / SpringSpan, y);
            springBody.anchorMax = new Vector2(x + SpringHalfFoot / SpringSpan, y);
            springBody.anchoredPosition = Vector2.zero;
        }

        private readonly List<int> stairs = new();
        private RectTransform[] stairViews;
        private RectTransform stairPlayer;

        private void StartStepUp()
        {
            MakeRetro(11, 10, 52, Panel);
            stairs.Clear();
            for (int i = 0; i < 8; i++) stairs.Add(random.Next(2) == 0 ? -1 : 1);
            stairViews = new RectTransform[stairs.Count + 1];
            for (int i = 0; i < stairViews.Length; i++)
            {
                var color = i == 0 ? Accent : i == 1 ? Gold : Color.Lerp(Tile, Gold, .33f);
                stairViews[i] = RetroShape(i == 1 ? "Next stair" : "Stair", color, 1.24f, .28f, 0, 0);
            }
            stairPlayer = RetroShape("Climber", Ink, .65f, .85f, 5, 8.47f, "Pieces/Step");
            timeLeft = level.seconds;
            BindPlayInput(actionField,screenPoint =>
            {
                if (RetroPointer(screenPoint,out var point)) Climb(point.x < (retroWidth - 1) * .5f ? -1 : 1);
            });
            DrawStairs();
            SetGameStatus("Follow the next step to begin");
            tick = () =>
            {
                ReadDirections((x,_) => { if (x != 0) Climb(x); });
                if (!retroRunning || ended) return;
                timeLeft -= Time.unscaledDeltaTime;
                if (timeLeft <= 0) Finish($"Time up. {score} steps", revive: () => timeLeft = level.seconds);
                else SetGameStatus($"Steps {score}", $"{timeLeft:0.0}s");
            };
        }

        private void Climb(int side)
        {
            if (ended) return;
            retroRunning = true;
            if (stairs[0] != side) { Finish($"Missed a step. {score} climbed", revive: () => timeLeft = level.seconds); return; }
            stairs.RemoveAt(0);
            stairs.Add(random.Next(2) == 0 ? -1 : 1);
            score++;
            timeLeft = level.endless ? level.seconds : Mathf.Max(.1f, level.seconds * Mathf.Pow(.99f, score));
            DrawStairs();
        }

        private void DrawStairs()
        {
            float x = 5;
            for (int depth = 0; depth < stairViews.Length; depth++)
            {
                if (depth > 0) x += stairs[depth - 1] * .53f;
                stairViews[depth].anchoredPosition = RetroPoint(x, 9 - depth);
            }
            stairPlayer.anchoredPosition = RetroPoint(5, 8.47f);
        }
    }
}
