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

        private RectTransform ShowBalloonResult(bool won, int best, out RectTransform actions, out Text reward)
        {
            gamePauseButton.interactable = false;
            var veil = Element("Balloon result", actionField);
            veil.gameObject.AddComponent<Image>().color = new Color32(31, 15, 35, 191);
            Stretch(veil);
            controls.SetAsLastSibling();
            var panel = resultPanel = GamePopup(veil, 510);
            var panelLayout = panel.GetComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(28, 28, 30, 30);
            panelLayout.spacing = 14;
            Label(panel, won ? "Victory" : "Goal missed", 40, 58, Ink).fontStyle = FontStyle.Bold;
            Label(panel, $"{score}/{level.count}", 64, 84, Ink).fontStyle = FontStyle.Bold;
            Label(panel, $"Best {best}/{level.count}", 28, 36, Muted);
            reward = Label(panel, "", 26, 40, Gold);
            actions = Stack(panel, null, 10);
            var actionLayout = actions.GetComponent<VerticalLayoutGroup>();
            actionLayout.childForceExpandWidth = false;
            actionLayout.childAlignment = TextAnchor.UpperCenter;
            return veil;
        }
    }
}
