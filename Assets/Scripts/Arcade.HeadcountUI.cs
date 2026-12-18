using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private RectTransform headHouse,headActors,headResponse,headPad,headOptions;
        private Text headScore,headPrevious,headBest,headEntry;
        private readonly RectTransform[] headKeys=new RectTransform[12];
        private static readonly int[] HeadDigits={7,8,9,4,5,6,1,2,3,0,10,11};
        private float headHouseTop;

        private void BuildHeadcount(bool picker)
        {
            screenBackdrop.color=DotBackground;
            gameViewport.gameObject.SetActive(false);
            if (!picker) gameStatusPanel.gameObject.SetActive(false);
            foreach (var b in gameToolbar.GetComponentsInChildren<Button>())
                Size((RectTransform)b.transform,72,72);

            actionField=Element("Headcount",page);
            actionField.SetAsFirstSibling();
            actionField.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            Stretch(actionField);
            headActors=Element("Visitors",actionField);
            // Fill the transparent windows and doorway above the moving layer.
            headHouse=Element("House facade",actionField);
            var wall=Element("Interior",headHouse);
            wall.sizeDelta=new Vector2(288,152);
            wall.anchoredPosition=Vector2.down*64;
            var backing=wall.gameObject.AddComponent<Image>();
            backing.raycastTarget=false;
            backing.color=DotBackground;
            var house=Art(headHouse,"Pocket/House");
            house.color=Color.white;
            house.rectTransform.sizeDelta=Vector2.one*416;
            headScore=Label(actionField,"0",54,-1,DinoInk);
            headScore.rectTransform.sizeDelta=new Vector2(400,74);
            headBest=Label(actionField,"Best "+(picker?0:PlayerPrefs.GetInt(LevelScoreKey())),24,-1,DinoInk);
            headBest.rectTransform.sizeDelta=new Vector2(360,44);
            headPrevious=Label(actionField,"0",54,-1,DinoInk);
            headPrevious.rectTransform.sizeDelta=new Vector2(280,72);
            if (!picker) BuildHeadPad();
            FitHeadcount();
        }

        private void FitHeadcount()
        {
            if (actionField==null || actionField.parent!=page) return;
            float height=page.rect.height;
            float room=height-page.GetComponent<VerticalLayoutGroup>().padding.bottom;
            float scale=Mathf.Clamp(Mathf.Min(page.rect.width/720,room/1320),.1f,1);
            float middle=Mathf.Min(height*.5f,room-588*scale);
            headHouseTop=middle/scale;
            headHouse.anchoredPosition=headActors.anchoredPosition=Vector2.up*(height*.5f-middle);
            headHouse.localScale=headActors.localScale=Vector3.one*scale;
            headScore.rectTransform.anchoredPosition=Vector2.up*(height*.5f-186);
            headBest.rectTransform.anchoredPosition=Vector2.up*(height*.5f-241);
            headPrevious.rectTransform.anchoredPosition=headHouse.anchoredPosition+Vector2.up*(260*scale);
            if (level==null)
            {
                if (headOptions!=null) headOptions.localScale=Vector3.one*scale;
                return;
            }
            headResponse.localScale=Vector3.one*scale;
            float top=Mathf.Min(room-426*scale,middle+282*scale);
            headResponse.anchoredPosition=Vector2.up*(height*.5f-top);
        }

        private void ShowHeadcountOptions()
        {
            BuildHeadcount(true);
            var dim=Element("Dim house",actionField);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color=new Color(0,0,0,.5f);
            headOptions=BeatBox(actionField,"Headcount mode",0,0,480,273,DotBackground).rectTransform;
            headOptions.anchorMin=headOptions.anchorMax=headOptions.pivot=Vector2.one*.5f;
            headOptions.anchoredPosition=Vector2.zero;
            headOptions.GetComponent<Image>().pixelsPerUnitMultiplier=.75f;
            BeatText(headOptions,"Headcount",0,0,480,74,38);
            var slider=BeatRange(headOptions,"Difficulty",88,340,0,2,headDifficulty,n=>headDifficulty=n);
            var fill=BeatBox(slider.transform,"Fill",0,0,0,68,BeatCyan).rectTransform;
            fill.SetAsFirstSibling();
            void Refresh(float n)
            {
                fill.sizeDelta=new Vector2(n*170,68);
                headBest.text="Best "+PlayerPrefs.GetInt("score.Headcount.level."+(int)n);
            }
            slider.onValueChanged.AddListener(Refresh);
            Refresh(headDifficulty);
            var start=SetupAction(headOptions,185,66,33);
            HeadShadow(start);
            BeatClick(start,()=>BeginLevel(Game.Headcount,headDifficulty,seedSource.Next()));
            FitHeadcount();
            FadeIn(headOptions);
        }

        private static void HeadShadow(Image image)
        {
            var shadow=image.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color32(10,98,148,255);
            shadow.effectDistance=Vector2.down*6;
        }

        private void BuildHeadPad()
        {
            headResponse=Element("How many humans?",actionField);
            headResponse.pivot=new Vector2(.5f,1);
            headResponse.sizeDelta=new Vector2(660,416);
            BeatText(headResponse,"How many humans are inside?",0,0,660,46,30).color=DinoInk;
            headEntry=BeatText(headResponse,"",0,48,660,42,32);
            headEntry.color=DinoInk;
            headPad=Element("Number pad",headResponse);
            BeatPlace(headPad,214,104,232,312);
            for(int i=0;i<HeadDigits.Length;i++)
            {
                int digit=HeadDigits[i];
                var key=BeatBox(headPad,"Key "+digit,(i%3)*80,(i/3)*80,72,66,BeatCyan);
                HeadShadow(key);
                headKeys[i]=key.rectTransform;
                if (digit<10) BeatText(key.transform,digit.ToString(),0,0,72,66,34);
                else
                {
                    var icon=Art(key.transform,digit==10?"UI/backspace_48":"UI/tick_48");
                    BeatPlace(icon.rectTransform,16,13,40,40);
                }
            }
            BindPlayInput(headPad,TapHeadPad);
            headResponse.gameObject.SetActive(false);
        }

        private void TapHeadPad(Vector2 point)
        {
            if (!headOpen || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                headPad,point,canvas.worldCamera,out var local)) return;
            int x=Mathf.FloorToInt((local.x+4)/80),y=Mathf.FloorToInt((-local.y+4)/80);
            if (x<0 || x>=3 || y<0 || y>=4) return;
            int index=y*3+x;
            PlayScaleFeedback(headKeys[index],.93f,.09f);
            PlayGameSound("click",.35f);
            PressHeadKey(HeadDigits[index]);
        }
    }
}
