using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static readonly Color DinoInk = new Color32(223,223,223,255);
        private readonly List<(float x, float top, float bottom, RectTransform view, bool flock)> desertObstacles = new();
        private readonly RectTransform[] desertClouds = new RectTransform[4], desertGround = new RectTransform[3];
        private static readonly Vector2[] CloudOrigins = {
            new(.18f,.30f), new(.375f,.15f), new(.70f,.48f), new(.965f,.22f)
        };
        private RectTransform desertRunner;
        private float desertY, desertVelocity, desertSpawn, desertDistance, desertCrouch, desertScroll;
        private const float DesertImpactDuration = .75f;
        private const float DesertTrackWidth = 13f;
        private float desertGap;
        private int obstaclesUntilFlock;
        private float desertImpact;
        private Image desertHit;
        private readonly Dictionary<Texture2D,Color32[]> desertPixels = new();
        private const float DinoX = 2.75f, DinoFloor = 6.5f;
        // The crouched runner occupies 60/94 of a standing unit.
        private const float FlockBase = DinoFloor-.86f;

        private void StartDino()
        {
            screenBackdrop.color = new Color32(23,23,23,255);
            actionField = Element("Desert",page);
            actionField.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(actionField);
            actionField.SetAsFirstSibling();
            desertImpact = -1;
            desertHit = null;
            retroRunning = false;
            desertObstacles.Clear();
            desertY = desertVelocity = desertDistance = desertCrouch = desertScroll = 0;
            desertSpawn = 1.96f;
            obstaclesUntilFlock = 3;
            desertGap = 0;

            for (int i=0;i<desertClouds.Length;i++)
                desertClouds[i] = Shape("Cloud",i%2==0 ? DinoInk : new Color32(148,148,148,255),1,1,0,0,"Pocket/Cloud");
            for (int i=0;i<desertGround.Length;i++)
                desertGround[i] = Shape("Road",DinoInk,1,1,0,0,"Pocket/Sand");
            desertRunner = Shape("Dino",Color.white,1,1,0,0,"Pocket/DinoIdle");
            gameToolbar.GetComponent<HorizontalLayoutGroup>().spacing = 10;
            foreach (var button in gameToolbar.GetComponentsInChildren<Button>())
            {
                Size((RectTransform)button.transform,56,HeaderButtonSize);
                var face = button.image.rectTransform;
                face.offsetMin = new Vector2(2,12);
                face.offsetMax = new Vector2(-2,-8);
                ((RectTransform)button.transform.Find("Button icon")).sizeDelta = Vector2.one*31;
            }
            status.fontStyle = FontStyle.Normal;
            status.color = statusDetail.color = DinoInk;
            status.GetComponent<Outline>().enabled = false;
            status.resizeTextMaxSize = 39;
            statusDetail.resizeTextMaxSize = 19;
            SetGameStatus("0",$"Best {PlayerPrefs.GetInt(LevelScoreKey())}");
            DrawDino();
            tick = TickDino;
        }

        private void JumpDino()
        {
            if (ended || desertImpact >= 0 || desertY > .01f) return;
            retroRunning = true;
            desertVelocity = 10.1f;
            PlayGameSound("slide_up",.45f);
        }

        private float DesertBottom => Mathf.Max(actionField.rect.height * ScreenBottomMargin,
            page.GetComponent<VerticalLayoutGroup>().padding.bottom);

        private void TickDino()
        {
            bool left = false, jump = false;
            if (Input.GetMouseButton(0) && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                actionField,Input.mousePosition,canvas.worldCamera,out Vector2 point) &&
                actionField.rect.Contains(point) && point.y > actionField.rect.yMin + DesertBottom &&
                !RectTransformUtility.RectangleContainsScreenPoint(gameToolbar,Input.mousePosition,canvas.worldCamera))
            {
                left = point.x < 0;
                jump = Input.GetMouseButtonDown(0) && !left;
            }
            if (jump || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) JumpDino();
            AdvanceDino(Mathf.Min(.06f,Time.unscaledDeltaTime),left || Input.GetKey(KeyCode.DownArrow));
        }

        private float DesertSpeed => level.speed+Mathf.Min(4,desertDistance*.0027f);

        private void AdvanceDino(float dt, bool duck)
        {
            if (desertImpact >= 0)
            {
                desertImpact += dt;
                float pulse = Mathf.Sin(Mathf.PI*Mathf.Clamp01(desertImpact/DesertImpactDuration));
                desertHit.color = Color.Lerp(DinoInk,Coral,pulse);
                if (desertImpact >= DesertImpactDuration) Finish("Game over",revive:ReviveDino);
                return;
            }
            if (!retroRunning) { DrawDino(); return; }
            desertY = Mathf.Max(0,desertY+desertVelocity*dt);
            desertVelocity = desertY == 0 ? 0 : desertVelocity-22*dt;
            desertCrouch = duck && desertY<.02f ? 1 : 0;
            desertDistance += dt*7;
            int distance = Mathf.FloorToInt(desertDistance);
            if (distance != score)
            {
                score = distance;
                status.text = score.ToString();
            }
            float step = dt*DesertSpeed;
            desertScroll += step;
            desertSpawn -= dt;
            desertGap -= step;
            if (desertSpawn<=0 && desertGap<=0)
            {
                if (--obstaclesUntilFlock == 0)
                {
                    SpawnDinoFlock();
                    obstaclesUntilFlock = random.Next(3,6);
                }
                else
                {
                    bool flying = desertDistance>32 && random.Next(4)==0;
                    bool small = random.Next(1,3)==1;
                    float top = flying ? 5.10f : small ? 5.75f : 5.44f;
                    float bottom = flying ? 5.82f : DinoFloor;
                    string art = flying ? "DinoWingUp" : small ? "DinoPair" : "CactusLarge";
                    var view = Shape(flying ? "Pterosaur" : "Cactus",Color.white,1,1,0,0,"Pocket/"+art);
                    desertObstacles.Add((DesertTrackWidth,top,bottom,view,false));
                }
                // Space obstacles by travel distance, with recovery time at higher speeds.
                float variation = (float)random.NextDouble();
                desertGap = DesertTrackWidth*Mathf.Lerp(.48f,.65f,variation);
                desertSpawn = Mathf.Lerp(1.55f,1.95f,variation);
            }
            for (int i=desertObstacles.Count-1;i>=0;i--)
            {
                var obstacle = desertObstacles[i];
                obstacle.x -= step;
                if (obstacle.x < -1)
                {
                    Destroy(obstacle.view.gameObject);
                    desertObstacles.RemoveAt(i);
                    continue;
                }
                desertObstacles[i] = obstacle;
            }
            DrawDino();
            foreach (var obstacle in desertObstacles)
            {
                if (!DinoTouches(obstacle.view)) continue;
                desertHit = obstacle.view.GetComponent<Image>();
                desertImpact = 0;
                gamePauseButton.interactable = false;
                break;
            }
        }

        private void SpawnDinoFlock()
        {
            // One obstacle slot. The lower bird clears the crouched sprite,
            // and the upper birds cover the full jump arc, including the apex.
            for (int row=0;row<3;row++)
            {
                float bottom = FlockBase-row*.86f;
                var view = Shape("Flock",Color.white,1,1,0,0,"Pocket/DinoWingUp");
                desertObstacles.Add((DesertTrackWidth,bottom-.84f,bottom,view,true));
            }
        }

        // All runner sprites use full textures in the same unscaled playfield.
        // Compare opaque pixels only in the intersection of the two drawn rectangles.
        private bool DinoTouches(RectTransform obstacle)
        {
            Rect a = desertRunner.rect, b = obstacle.rect;
            a.position += desertRunner.anchoredPosition;
            b.position += obstacle.anchoredPosition;
            if (a.width<=0 || a.height<=0 || b.width<=0 || b.height<=0 || !a.Overlaps(b)) return false;
            var runner = desertRunner.GetComponent<Image>().sprite.texture;
            var hazard = obstacle.GetComponent<Image>().sprite.texture;
            var bodyPixels = Pixels(runner);
            var hazardPixels = Pixels(hazard);
            float dx = Mathf.Min(a.width/runner.width,b.width/hazard.width);
            float dy = Mathf.Min(a.height/runner.height,b.height/hazard.height);
            float right = Mathf.Min(a.xMax,b.xMax), top = Mathf.Min(a.yMax,b.yMax);
            for (float y=Mathf.Max(a.yMin,b.yMin)+dy*.5f;y<top;y+=dy)
            {
                int rowA = (int)((y-a.yMin)*runner.height/a.height)*runner.width;
                int rowB = (int)((y-b.yMin)*hazard.height/b.height)*hazard.width;
                for (float x=Mathf.Max(a.xMin,b.xMin)+dx*.5f;x<right;x+=dx)
                {
                    int columnA = (int)((x-a.xMin)*runner.width/a.width);
                    int columnB = (int)((x-b.xMin)*hazard.width/b.width);
                    if (bodyPixels[rowA+columnA].a>=128 && hazardPixels[rowB+columnB].a>=128) return true;
                }
            }
            return false;

            Color32[] Pixels(Texture2D texture)
            {
                if (!desertPixels.TryGetValue(texture,out var pixels))
                    desertPixels[texture] = pixels = texture.GetPixels32();
                return pixels;
            }
        }

        private void ReviveDino()
        {
            foreach (var obstacle in desertObstacles) Destroy(obstacle.view.gameObject);
            desertObstacles.Clear();
            desertY = desertVelocity = desertCrouch = 0;
            desertSpawn = 1.15f;
            desertGap = 0;
            desertImpact = -1;
            desertHit = null;
            retroRunning = false;
            gamePauseButton.interactable = true;
            gameStatusPanel.gameObject.SetActive(true);

            SetGameStatus(score.ToString(),$"Best {PlayerPrefs.GetInt(LevelScoreKey())}");
            DrawDino();
        }

        private void DrawDino()
        {
            if (desertImpact >= 0) return;
            var rect = actionField.rect;
            float w=rect.width, h=rect.height;
            if (w<=0 || h<=0) return;
            float unit = Mathf.Min(h*.092f,w*.054f);
            float floor = Mathf.Max(-h*.35f, -h*.5f + DesertBottom + unit*.25f);
            float flockLift = 5f/canvas.scaleFactor;
            float road = Mathf.Max(w*.51f,unit*2400/94);
            float offset = Mathf.Repeat(desertScroll*w/DesertTrackWidth,road);
            for (int i=0;i<desertGround.Length;i++)
            {
                desertGround[i].sizeDelta = new Vector2(road+1,unit*24/94);
                desertGround[i].anchoredPosition = new Vector2((i+.5f)*road-w*.5f-offset,floor+unit*.10f);
            }
            for (int i=0;i<desertClouds.Length;i++)
            {
                float width = unit*(i%2==0 ? 1 : .8f);
                desertClouds[i].sizeDelta = new Vector2(width,width*27/92);
                float x = Mathf.Repeat(CloudOrigins[i].x*w-desertScroll*w*.004f+width*.5f,w+width)-width*.5f;
                desertClouds[i].anchoredPosition = new Vector2(x-w*.5f,(.5f-CloudOrigins[i].y)*h);
            }
            bool stride = Mathf.FloorToInt(desertDistance*2)%2==0;
            bool crouched = desertCrouch>.5f && desertY<.02f;
            string frame = !retroRunning ? (gameplayTime%3.5f>3.36f ? "DinoBlink" : "DinoIdle") :
                desertY>.02f ? "DinoAir" : crouched ? (stride ? "DinoDuckLeft" : "DinoDuckRight") :
                stride ? "DinoLeft" : "DinoRight";
            SetArt(desertRunner.GetComponent<Image>(),"Pocket/"+frame,Color.white);
            desertRunner.sizeDelta = new Vector2(unit*(crouched ? 118 : 88)/94,unit);
            desertRunner.anchoredPosition = new Vector2(-w*.25f,floor+(.5f+desertY)*unit);
            foreach (var obstacle in desertObstacles)
            {
                bool flying = obstacle.bottom<DinoFloor;
                var image = obstacle.view.GetComponent<Image>();
                if (flying)
                {
                    float phase = desertDistance + DinoFloor-obstacle.bottom;
                    if (obstacle.flock)
                    {
                        // Align the low bird's downstroke with the runner's head.
                        float toHead = obstacle.x-DinoX-.30f*unit*DesertTrackWidth/w;
                        phase = 1.5f - toHead*7f/DesertSpeed + FlockBase-obstacle.bottom;
                    }
                    bool wingsUp = Mathf.FloorToInt(phase)%2==0;
                    SetArt(image,wingsUp ? "Pocket/DinoWingUp" : "Pocket/DinoWingDown",Color.white);
                }
                float height = (obstacle.bottom-obstacle.top)*unit;
                obstacle.view.sizeDelta = new Vector2(height*image.sprite.rect.width/image.sprite.rect.height,height);
                float y = floor+(DinoFloor-obstacle.bottom)*unit+height*.5f;
                if (obstacle.flock) y += flockLift;
                obstacle.view.anchoredPosition = new Vector2((obstacle.x-DinoX)*w/DesertTrackWidth-w*.25f,y);
            }

        }
    }
}
