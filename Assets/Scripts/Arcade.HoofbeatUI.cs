using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private RectTransform horseStage, horsePads, horseDot, horseOptions;
        private RawImage horseSprite;
        private Text horseScore, horseBest;
        private Image horseTime;
        private readonly Image[] horseFaces = new Image[4];
        private readonly Shadow[] horseEdges = new Shadow[4];
        private readonly RectTransform[] horseTrack = new RectTransform[4];

        private void ShowHoofbeatOptions()
        {
            BuildHoofbeat(true);
            var dim = Element("Shade", actionField);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0,0,0,.5f);
            horseOptions = BeatBox(actionField,"Hoofbeat mode",0,0,480,282,DotBackground).rectTransform;
            horseOptions.anchorMin = horseOptions.anchorMax = horseOptions.pivot = Vector2.one * .5f;
            horseOptions.anchoredPosition = Vector2.zero;
            horseOptions.GetComponent<Image>().pixelsPerUnitMultiplier = .75f;
            BeatText(horseOptions,"Hoofbeat",0,0,480,74,38);
            BeatText(horseOptions,"Endless",16,89,270,66,33,TextAnchor.MiddleLeft);
            var toggle = BeatBox(horseOptions,"Endless",328,89,136,66,BeatCyan);
            HeadShadow(toggle);
            var mark = Art(toggle.transform,"UI/checkbox_off_l_48");
            BeatPlace(mark.rectTransform,8,9,48,48);
            var state = BeatText(toggle.transform,"",56,0,72,66,32);
            void Refresh()
            {
                state.text = horseEndless ? "On" : "Off";
                mark.sprite = LoadArt(horseEndless ? "UI/checkbox_on_48" : "UI/checkbox_off_l_48");
                horseBest.text = "Best " + PlayerPrefs.GetInt("score.Horse.level." + (horseEndless ? 1 : 0));
            }
            BeatClick(toggle, () => { horseEndless = !horseEndless; Refresh(); });
            Refresh();
            var start = SetupAction(horseOptions,193,66,33);
            HeadShadow(start);
            BeatClick(start, () => BeginLevel(Game.Horse, horseEndless ? 1 : 0, seedSource.Next()));
            FitHoofbeat();
            FadeIn(horseOptions);
        }

        private void BuildHoofbeat(bool picker)
        {
            screenBackdrop.color = DotBackground;
            gameViewport.gameObject.SetActive(false);
            if (!picker) gameStatusPanel.gameObject.SetActive(false);
            foreach (var b in gameToolbar.GetComponentsInChildren<Button>())
                Size((RectTransform)b.transform,72,72);
            horseOptions = null;
            actionField = Element("Hoofbeat",page);
            actionField.SetAsFirstSibling();
            actionField.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(actionField);

            horseStage = Element("Trail",actionField);
            for (int i = 0; i < horseTrack.Length; i++)
            {
                var ground = Art(horseStage,"Pocket/Road");
                ground.color = Color.white;
                horseTrack[i] = ground.rectTransform;
                horseTrack[i].sizeDelta = new Vector2(397,54);
            }
            horseSprite = Element("Gallop",horseStage).gameObject.AddComponent<RawImage>();
            horseSprite.texture = Resources.Load<Texture2D>(ArtRoot + "Pocket/Race");
            horseSprite.color = Color.white;
            horseSprite.raycastTarget = false;
            horseSprite.rectTransform.sizeDelta = new Vector2(320,320);
            horseSprite.enabled = !picker;

            horseScore = Label(actionField,"0",54,-1,DinoInk);
            horseScore.rectTransform.sizeDelta = new Vector2(400,74);
            horseBest = Label(actionField,"Best " + (picker ? 0 : PlayerPrefs.GetInt(LevelScoreKey())),24,-1,DinoInk);
            horseBest.rectTransform.sizeDelta = new Vector2(360,44);

            horsePads = Element("Beat pads",actionField);
            horsePads.pivot = new Vector2(.5f,1);
            horsePads.sizeDelta = new Vector2(720,160);
            for (int i = 0; i < 4; i++)
            {
                var pad = BeatBox(horsePads,"Pad " + (i+1),16+i*176,0,160,154,BeatCyan);
                horseFaces[i] = pad;
                var edge = horseEdges[i] = pad.gameObject.AddComponent<Shadow>();
                edge.effectDistance = Vector2.down * 6;
                var arrow = Art(pad.transform,"Pocket/Hoof");
                arrow.rectTransform.sizeDelta = Vector2.one * 64;
            }
            var dot = Art(horsePads,"UI/circle_192");
            dot.enabled = !picker;
            dot.color = DotRed;
            horseDot = dot.rectTransform;
            horseTime = BeatBox(actionField,"Time left",0,0,0,36,BeatCyan);
            horseTime.rectTransform.anchorMin = horseTime.rectTransform.anchorMax = horseTime.rectTransform.pivot = Vector2.zero;
            horseTime.enabled = false;
            DrawHoofbeatStep();
            FitHoofbeat();
        }

        private void FitHoofbeat()
        {
            if (actionField == null || actionField.parent != page) return;
            float height = page.rect.height;
            float bottom = page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            float room = height - bottom;
            float scale = Mathf.Clamp(Mathf.Min(page.rect.width / 720, (room-270) / 820), .1f, 1);
            float middle = Mathf.Min(height * .5f, room - 490 * scale);
            horseScore.rectTransform.anchoredPosition = Vector2.up * (height*.5f - 186);
            horseBest.rectTransform.anchoredPosition = Vector2.up * (height*.5f - 241);
            horseStage.anchoredPosition = Vector2.up * (height*.5f - middle);
            horseStage.localScale = horsePads.localScale = Vector3.one * scale;
            horsePads.anchoredPosition = Vector2.up * (height*.5f - room + 248*scale + 36);
            horseTime.rectTransform.anchoredPosition = Vector2.up * bottom;
            if (horseOptions != null) horseOptions.localScale = Vector3.one * scale;
        }

        private void DrawHoofbeatStep()
        {
            horseScore.text = score.ToString();
            int frame = score % 12;
            horseSprite.uvRect = new Rect((frame%3)/3f, (3-frame/3)*.25f, 1f/3, .25f);
            int distance = score * 20;
            float shift = distance % 396;
            for (int i = 0; i < horseTrack.Length; i++)
            {
                horseTrack[i].anchoredPosition = new Vector2(i*396 - 360 - shift, -123);
                bool mirrored = ((distance / 396 + i) % 4) < 2;
                horseTrack[i].localScale = new Vector3(mirrored ? -1 : 1,1,1);
            }
            for (int i = 0; i < horseFaces.Length; i++)
            {
                bool active = level != null && i == horsePrompt;
                horseFaces[i].color = active ? DotRed : BeatCyan;
                horseEdges[i].effectColor = active ? DotYellow : DotBlue;
            }
            BeatPlace(horseDot,76+176*horseNext,176,40,40);
        }

        private void DrawHoofbeatTime()
        {
            horseTime.enabled = horseRunning;
            if (!horseRunning) return;
            float left = Mathf.Clamp01(horseBeat / horseLimit);
            horseTime.rectTransform.anchorMax = new Vector2(left,0);
            horseTime.color = left < .5f ? Color.Lerp(DotRed,DotYellow,2*left)
                                         : Color.Lerp(DotYellow,BeatCyan,2*left-1);
        }
    }
}
