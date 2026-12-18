using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketArcade
{
    internal sealed class ArcadeSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float SwipeDistance = 26;
        private int? pointer;
        private bool moved;
        public Action<PointerEventData, int, int> Move { private get; set; }

        public void OnBeginDrag(PointerEventData data)
        {
            if (pointer.HasValue || data.button != PointerEventData.InputButton.Left) return;
            pointer = data.pointerId;
            moved = false;
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId || moved) return;
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.pressPosition, data.pressEventCamera, out var start) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out var end)) return;

            var delta = end - start;
            if (delta.sqrMagnitude < SwipeDistance * SwipeDistance) return;
            moved = true;
            data.eligibleForClick = false;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) Move?.Invoke(data, Math.Sign(delta.x), 0);
            else Move?.Invoke(data, 0, -Math.Sign(delta.y));
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            OnDrag(data);
            pointer = null;
        }

        private void OnDisable() => pointer = null;
    }
}
