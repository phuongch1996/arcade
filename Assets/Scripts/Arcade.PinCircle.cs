using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const float PinRadius = 252, PinHub = 102, PinCenter = 112;
        private const float PinLength = PinRadius - PinHub, PinSpacing = 53;
        private const float PinFlight = .30f;
        private sealed class MovingPin
        {
            public RectTransform root, stem;
            public Image tip;
            public float elapsed;
        }
        private readonly Queue<MovingPin> movingPins = new();
        private const float PinDiameter = 40, PinImpactDuration = .75f;
        private static readonly Color PinYellow = new Color32(252,248,0,255);
        private static readonly Color PinCyan = new Color32(0,226,245,255);
        private readonly List<(float angle, Image tip)> wheelPins = new();
        private readonly RectTransform[] pinQueue = new RectTransform[4];
        private RectTransform pinRotor;
        private readonly Stack<MovingPin> readyPins = new();
        private Text pinValue;
        private float pinReady = -310;
        private float pinImpactTime;
        private Image struckTip, shotTip;

        private void StartCoreball()
        {
            gameBodyWidth = gameContentWidth = 660;
            // Simultaneous shots push the spare tips down. Clip the rail above the bottom margin.
            gameViewport.gameObject.AddComponent<RectMask2D>();
            actionField = Element("Pin Circle",body);
            Size(actionField,660,1000);
            BindPlayInput(FullTapArea(),_ => FirePin());
            wheelPins.Clear();
            movingPins.Clear();
            wheelAngle = 0;
            pinImpactTime = -1;
            pinRotor = Element("Rotating pins",actionField);
            pinRotor.anchoredPosition = Vector2.up * PinCenter;
            Shape("Hub",new Color32(252,24,8,255),PinHub*2,PinHub*2,0,PinCenter,"Pocket/Hub");
            pinValue = Label(actionField,"0",74,-1,Color.white);
            pinValue.rectTransform.sizeDelta = new Vector2(200,140);
            pinValue.rectTransform.anchoredPosition = Vector2.up * PinCenter;
            for (int i=0;i<level.initial;i++) AttachPin(CreatePin(),i*360f/level.initial);
            readyPins.Clear();
            for (int i=0;i<8;i++) PreparePin();
            for(int i=0;i<pinQueue.Length;i++) pinQueue[i] = PinTip();
            UpdatePinScore();
            DrawWheel();
            tick = TickPinCircle;
        }

        private RectTransform PinTip() => Shape("Pin",PinYellow,PinDiameter,PinDiameter,0,0,"Pocket/Stone");

        private void FitPinCircle()
        {
            float extra = Mathf.Max(0,(gameViewport.rect.height / body.localScale.y - 1000)*.5f);
            float next = -310 - extra*.88f;
            if (Mathf.Approximately(pinReady,next)) return;
            pinReady = next;
            DrawWheel();
        }

        private MovingPin CreatePin()
        {
            var pin = Element("Pin shaft",actionField);
            var stem = Shape("Stem",PinCyan,7,PinLength+2,0,PinRadius-PinLength*.5f);
            stem.SetParent(pin,false);
            var tip = PinTip();
            tip.SetParent(pin,false);
            tip.anchoredPosition = Vector2.up * PinRadius;
            return new MovingPin { root = pin, stem = stem, tip = tip.GetComponent<Image>() };
        }

        private void PreparePin()
        {
            var pin = CreatePin();
            pin.root.gameObject.SetActive(false);
            pin.stem.gameObject.SetActive(false);
            readyPins.Push(pin);
        }

        private void AttachPin(MovingPin pin, float degrees)
        {
            pin.stem.gameObject.SetActive(true);
            pin.root.SetParent(pinRotor,false);
            pin.root.anchoredPosition = Vector2.zero;
            pin.root.localEulerAngles = Vector3.forward * (degrees - 90);
            wheelPins.Add((degrees,pin.tip));
        }

        private void FirePin()
        {
            if (ended || tick == null || GameplayPaused || pinImpactTime >= 0) return;
            // The pool is only an allocation optimization, never a firing limit.
            var shot = readyPins.Count > 0 ? readyPins.Pop() : CreatePin();
            shot.stem.gameObject.SetActive(false);
            shot.root.gameObject.SetActive(true);
            shot.root.localEulerAngles = Vector3.forward * 180;
            movingPins.Enqueue(shot);
            DrawWheel();
        }

        private void LandPin(MovingPin shot)
        {
            struckTip = null;
            foreach (var pin in wheelPins)
            {
                var offset = Around(pin.angle+wheelAngle,PinRadius) - Vector2.down*PinRadius;
                if (offset.sqrMagnitude > PinDiameter*PinDiameter) continue;
                struckTip = pin.tip;
                break;
            }

            AttachPin(shot,Mathf.Repeat(270-wheelAngle,360));
            if (struckTip != null)
            {
                shotTip = shot.tip;
                // Leave later shots visible at the instant the wheel freezes.
                pinImpactTime = 0;
                HighlightPinImpact();
                return;
            }
            PlayGameSound("fill");
            score++;
            UpdatePinScore();
        }

        private void TickPinCircle()
        {
            AdvancePin(Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Space)) FirePin();
            if (readyPins.Count<8 && pinImpactTime<0 && !ended) PreparePin();
        }

        private void AdvancePin(float dt)
        {
            if (pinImpactTime >= 0)
            {
                pinImpactTime += dt;
                HighlightPinImpact();
                if (pinImpactTime >= PinImpactDuration) Finish($"Pins collided. {score} placed");
                return;
            }
            // Advance to each impact in launch order, including simultaneous taps.
            while (movingPins.Count > 0)
            {
                float untilHit = Mathf.Max(0,PinFlight-movingPins.Peek().elapsed);
                if (untilHit > dt) break;
                MovePins(untilHit);
                dt -= untilHit;
                LandPin(movingPins.Dequeue());
                if (pinImpactTime >= 0) break;
            }
            if (pinImpactTime < 0) MovePins(dt);
            DrawWheel();
        }

        private void MovePins(float dt)
        {
            wheelAngle = Mathf.Repeat(wheelAngle + dt*level.speed,360);
            foreach (var shot in movingPins) shot.elapsed += dt;
        }

        private void HighlightPinImpact()
        {
            float pulse = Mathf.Sin(Mathf.PI * 2 * Mathf.Clamp01(pinImpactTime/PinImpactDuration));
            struckTip.color = shotTip.color = new Color32(255,65,61,255);
            struckTip.transform.localScale = shotTip.transform.localScale = Vector3.one*(1+.35f*pulse*pulse);
        }

        private void UpdatePinScore()
        {
            pinValue.text = score.ToString();
            int next = (score / level.goal + 1) * level.goal;
            string reward = "";
            if (score > 0 && score % level.goal == 0)
            {
                int amount = GoldReward(false) - goldPaidThisRun;
                if (wallet.Earn(ArcadeWallet.Currency.Gold,amount))
                {
                    goldPaidThisRun += amount;
                    reward = $"+{amount} Gold";
                }
                else reward = "Gold wallet full";
            }
            SetGameStatus($"{score} / {next}",reward);
        }

        private void DrawWheel()
        {
            pinRotor.localEulerAngles = Vector3.forward * wheelAngle;
            float reload = 1;
            float previousY = float.PositiveInfinity;
            foreach (var shot in movingPins)
            {
                // Show movement on pointer down, even when Update already ran this frame.
                float progress = Mathf.Lerp(.055f,1f,shot.elapsed/PinFlight);
                float y = Mathf.Lerp(pinReady+PinRadius,PinCenter,progress);
                // Keep rapid launches visible on the rail without changing hit times.
                y = Mathf.Min(y,previousY-PinDiameter);
                previousY = y;
                shot.root.anchoredPosition = Vector2.up*y;
                reload = Mathf.SmoothStep(0,1,shot.elapsed/.05f);
            }
            float front = Mathf.Min(pinReady-PinSpacing*(1-reload),previousY-PinRadius-PinSpacing);
            for (int i=0;i<pinQueue.Length;i++)
                pinQueue[i].anchoredPosition = Vector2.up * (front-i*PinSpacing);
            pinQueue[^1].localScale = Vector3.one*reload;
        }
    }
}
