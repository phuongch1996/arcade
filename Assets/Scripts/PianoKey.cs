using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Keep the touch area fixed while the colored face sinks into its base.
    internal sealed class PianoKey : Button
    {
        public const float Depth = 22f;
        private const float Down = .065f, Hold = .145f, End = .29f;
        private Image face;
        private Color restColor;
        private float elapsed = End;
        private int? heldPointer, contact;
        private bool missed;

        public void Bind(Image surface)
        {
            face = surface;
            restColor = face.color;
            transition = Transition.None;
        }

        public override void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || !IsInteractable()) return;
            base.OnPointerDown(data);
            contact = data.pointerId;
            try { onClick.Invoke(); }
            finally { contact = null; }
        }

        public override void OnPointerUp(PointerEventData data)
        {
            base.OnPointerUp(data);
            if (heldPointer == data.pointerId) heldPointer = null;
        }

        // The note already sounded on contact. Keep Button.OnSubmit for keyboard input.
        public override void OnPointerClick(PointerEventData data) { }

        public void Press(bool wrong)
        {
            heldPointer = wrong ? null : contact;
            missed = wrong;
            elapsed = 0;
            Move(.25f);
        }

        public void Advance(float dt)
        {
            if (elapsed >= End) return;
            elapsed = Mathf.Min(heldPointer.HasValue ? Hold : End, elapsed + dt);
            float depth = elapsed < Down ? Mathf.SmoothStep(.25f,1,elapsed/Down)
                : Mathf.SmoothStep(1,0,(elapsed-Hold)/(End-Hold));
            Move(depth);
        }

        private void Move(float depth)
        {
            face.rectTransform.anchoredPosition = Vector2.down * ((Depth-2) * depth);
            face.color = Color.Lerp(restColor, missed ? new Color(1,.08f,.06f) : Color.black,
                depth * (missed ? .9f : .19f));
        }
    }
}
