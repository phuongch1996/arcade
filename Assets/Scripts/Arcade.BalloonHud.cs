using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private Text balloonRecord;

        private void BuildBalloonPlayfield()
        {
            body = Element("Balloon playfield", page);
            Size(body, -1, 0);
            body.GetComponent<LayoutElement>().flexibleHeight = 1;
            actionField = body;
            actionField.gameObject.AddComponent<Image>().color = Color.black;
            actionField.gameObject.AddComponent<RectMask2D>();
        }

        private void AddBalloonHud()
        {
            controls = AddGameToolbar(actionField);
            PlaceBalloonHud(controls, new Vector2(.5f, 1), new Vector2(-14, HeaderButtonSize), new Vector2(0, -7));
            controls.anchorMin = Vector2.up;
            controls.anchorMax = Vector2.one;

            var scoreCard = Stack(actionField, null, 0);
            PlaceBalloonHud(scoreCard, new Vector2(.5f, 1), new Vector2(380, 124), new Vector2(0, -HeaderButtonSize - 24));
            status = GameStatusLabel(scoreCard, 72, 80);
            var record = Row(scoreCard, 40);
            var recordLayout = record.GetComponent<HorizontalLayoutGroup>();
            recordLayout.childAlignment = TextAnchor.MiddleCenter;
            recordLayout.childForceExpandWidth = false;
            recordLayout.spacing = 7;
            var star = Art(record, "UI/star_48");
            star.color = Gold;
            Size(star.rectTransform, 24, 24);
            balloonRecord = Label(record, "", 32, -1, Muted);
            AddControlShadow(balloonRecord.gameObject, true);
            controls.SetAsLastSibling();
        }

        private static void PlaceBalloonHud(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
        }
    }
}
