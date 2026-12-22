using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const float SnakeUnit = 36, SnakeIntro = .72f, SnakeOut = .33f;
        private static readonly Color32 SnakeBlue = new(24,110,174,255);
        private static readonly Color32 SnakeCyan = new(42,173,193,255);
        private const string SnakeModeKey = "snake.difficulty";
        private enum SnakePhase { Appearing, Playing, Hit, Complete }
        private SnakePhase snakePhase;
        private readonly List<int> snake = new();
        private readonly Dictionary<int,Vector2> snakePresses = new();
        private int snakeFood, snakeBiteCell;
        private Vector2Int snakeVector;
        private float snakeElapsed, snakeEntry, snakeBite;
        private RectTransform snakeCourt, snakePanel;
        private SnakeGraphic snakeView;

        private string SnakeRecord(int index) => "score.Snake" + levelSets[Game.Snake][index].record;

        private void BuildSnakeCourt(LevelPreset preset)
        {
            body.gameObject.SetActive(false);
            controls.gameObject.SetActive(false);
            Size(gameStatusPanel,-1,150);
            var layout=gameStatusPanel.GetComponent<VerticalLayoutGroup>();
            layout.padding=new RectOffset(0,0,36,0);
            layout.spacing=5;
            Size(status.rectTransform,-1,66);
            Size(statusDetail.rectTransform,-1,36);
            status.fontStyle=FontStyle.Normal;
            status.fontSize=status.resizeTextMaxSize=56;
            status.color=statusDetail.color=level==null ? new Color32(96,99,106,255) : new Color32(238,240,244,255);
            snakeCourt = Element("Snake court",gameViewport);
            snakeCourt.anchorMin = snakeCourt.anchorMax = snakeCourt.pivot = Vector2.one*.5f;
            var size = new Vector2(preset.columns,preset.rows)*SnakeUnit;
            snakeCourt.sizeDelta = size + Vector2.one*12;
            var rim = BeatBox(snakeCourt,"Wall",0,0,size.x+12,size.y+12,SnakeBlue);
            rim.pixelsPerUnitMultiplier = .78f;
            var field = BeatBox(snakeCourt,"Field",6,6,size.x,size.y,Color.black);
            field.pixelsPerUnitMultiplier = 1.15f;
            var dots = Element("Grid dots",field.transform);
            Stretch(dots);
            dots.gameObject.AddComponent<SnakeGraphic>().Init(preset.columns,preset.rows,SnakeUnit,null);
        }

        private void FitSnake()
        {
            FitCenteredBoard(snakeCourt);
            if (level == null) FitCenteredBoard(snakePanel);
        }

        private void ShowSnakeOptions(LevelPreset[] presets)
        {
            int index = Mathf.Clamp(PlayerPrefs.GetInt(SnakeModeKey,1),0,presets.Length-1);
            BuildSnakeCourt(presets[index]);
            // Dim the finished board together so the blue rim cannot bleed through the black field.
            var shade = Element("Setup shade",snakeCourt);
            Stretch(shade);
            var veil = shade.gameObject.AddComponent<Image>();
            veil.color = new Color32(0,0,0,140);
            veil.raycastTarget = false;
            snakePanel = BeatBox(gameViewport,"Snake options",0,0,486,258,DotBackground).rectTransform;
            snakePanel.anchorMin = snakePanel.anchorMax = snakePanel.pivot = Vector2.one*.5f;
            BeatText(snakePanel,"Snake",0,4,486,58,38);
            void Select(int value)
            {
                index = value;
                SetGameStatus("0","Best " + PlayerPrefs.GetInt(SnakeRecord(index)));
            }
            var slider = BeatRange(snakePanel,"Difficulty",74,346,0,presets.Length-1,index,Select);
            slider.GetComponent<Image>().color=SnakeBlue;
            var fill = BeatBox(slider.transform,"Difficulty fill",0,0,0,0,SnakeCyan).rectTransform;
            Stretch(fill);
            fill.SetAsFirstSibling();
            slider.fillRect = fill;
            Select(index);
            var start=SetupAction(snakePanel,164,66,33,shadow:true);
            start.color=SnakeCyan;
            snakePanel.Find("Start shadow").GetComponent<Image>().color=SnakeBlue;
            BeatClick(start,() => {
                PlayerPrefs.SetInt(SnakeModeKey,index);
                BeginLevel(Game.Snake,index,seedSource.Next());
            });
        }

        private void StartSnake()
        {
            BuildSnakeCourt(level);
            var layer = Element("Snake and food",snakeCourt);
            layer.sizeDelta = snakeCourt.sizeDelta - Vector2.one*12;
            layer.anchorMin = layer.anchorMax = layer.pivot = Vector2.one*.5f;
            snakeView = layer.gameObject.AddComponent<SnakeGraphic>();
            snakeView.Init(level.columns,level.rows,SnakeUnit,snake);
            ResetSnake();
            BindPlayInput(FullTapArea(),p => {
                if (snakePhase != SnakePhase.Hit) snakePresses[playInput.PointerId] = p;
            },CheckSnakeSwipe,p => {
                CheckSnakeSwipe(p);
                snakePresses.Remove(playInput.PointerId);
            });
            tick = () => {
                ReadDirections(OrientSnake);
                TickSnake(Time.unscaledDeltaTime);
            };
        }

        private void ResetSnake()
        {
            snake.Clear();
            snakePresses.Clear();
            int head = level.rows/2*level.columns + level.columns/2;
            for (int i=0; i<5; i++) snake.Add(head-i);
            snakeVector = Vector2Int.right;
            snakePhase = SnakePhase.Appearing;
            PlayGameSound("pop", .4f);
            gamePauseButton.interactable = false;
            snakeBiteCell = -1;
            snakeEntry = SnakeIntro;
            snakeElapsed = snakeBite = 0;
            SpawnSnakeFood();
            SetGameStatus(score.ToString(),"Best " + PlayerPrefs.GetInt(LevelScoreKey()));
            DrawSnake();
        }

        private void CheckSnakeSwipe(Vector2 point)
        {
            int id = playInput.PointerId;
            if (!snakePresses.TryGetValue(id,out var from)) return;
            var delta = point - from;
            float threshold = 24 * canvas.scaleFactor;
            if (delta.sqrMagnitude < threshold*threshold) return;
            snakePresses.Remove(id);
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) OrientSnake(Math.Sign(delta.x),0);
            else OrientSnake(0,-Math.Sign(delta.y));
        }

        // A valid turn moves the head now and starts a fresh interval. Even two
        // perpendicular swipes in one frame must both visit their corner cells.
        private void OrientSnake(int dx,int dy)
        {
            if (ended || GameplayPaused || snakePhase != SnakePhase.Playing) return;
            var next = new Vector2Int(dx,dy);
            if (next == snakeVector || next == -snakeVector) return;
            PlayGameSound("pop", .5f);
            snakeVector = next;
            snakeElapsed = 0;
            AdvanceSnake();
            DrawSnake();
        }

        private void SpawnSnakeFood()
        {
            int count = level.columns * level.rows;
            if (snake.Count == count)
            {
                snakeFood = -1;
                snakePhase = SnakePhase.Complete;
                return;
            }
            int free = random.Next(count-snake.Count);
            for (int i=0; i<count; i++)
                if (!snake.Contains(i) && free-- == 0) { snakeFood = i; break; }
        }

        private void AdvanceSnake()
        {
            int at = Neighbor(snake[0],level.columns,level.rows,snakeVector.x,snakeVector.y);
            bool grow = at == snakeFood;
            // The last cell is vacated on the same step unless this is a bite.
            if (at < 0 || snake.IndexOf(at,0,snake.Count - (grow ? 0 : 1)) >= 0)
            {
                snakePhase = SnakePhase.Hit;
                PlayGameSound("pop", .4f);
                gamePauseButton.interactable = false;
                snakeElapsed = 0;
                snakeBite = 0;
                snakePresses.Clear();
                return;
            }
            if (!grow) snake.RemoveAt(snake.Count-1);
            snake.Insert(0,at);
            if (!grow) return;
            status.text = (++score).ToString();
            // The old head becomes the new neck. Keep the pulse at this cell
            // even if another turn is received before its animation ends.
            snakeBiteCell = snake[1];
            snakeBite = Mathf.Max(0,SnakeGraphic.PopDuration-snakeElapsed);
            PlayGameSound("crunch");
            SpawnSnakeFood();
        }

        private void TickSnake(float dt)
        {
            if (ended || GameplayPaused) return;
            snakeEntry = Mathf.Max(-SnakeGraphic.EntryTail,snakeEntry-dt);
            snakeBite = Mathf.Max(0,snakeBite-dt);
            if (snakePhase is SnakePhase.Appearing or SnakePhase.Hit)
            {
                float duration = snakePhase == SnakePhase.Hit ? SnakeOut : SnakeIntro;
                float spacing = Mathf.Max(.04f, duration / snake.Count);
                if (snakeElapsed + dt < duration &&
                    (int)((snakeElapsed + dt) / spacing) > (int)(snakeElapsed / spacing))
                    PlayGameSound("pop", .4f);
            }
            snakeElapsed += dt;
            if (snakePhase == SnakePhase.Appearing && snakeElapsed >= SnakeIntro)
            {
                snakePhase = SnakePhase.Playing;
                gamePauseButton.interactable = true;
                snakeElapsed -= SnakeIntro;
            }
            while (snakePhase == SnakePhase.Playing && snakeElapsed >= level.speed)
            {
                snakeElapsed -= level.speed;
                AdvanceSnake();
            }
            DrawSnake();
            if (snakePhase == SnakePhase.Complete) Finish("Board filled",won:true);
            else if (snakePhase == SnakePhase.Hit && snakeElapsed >= SnakeOut)
                Finish("Game over",revive:() => {
                    controls.gameObject.SetActive(false);
                    ResetSnake();
                });
        }

        private void DrawSnake()
        {
            // Each step changes the displayed cells immediately, including on a swipe.
            bool hit = snakePhase == SnakePhase.Hit;
            snakeView.Render(snakeFood,snakeEntry,snakeBiteCell,snakeBite,hit ? Mathf.Clamp01(snakeElapsed/SnakeOut) : -1);
        }
    }
}
