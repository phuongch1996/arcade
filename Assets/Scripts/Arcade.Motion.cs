using System.Collections;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private void PlayScaleFeedback(RectTransform target, float scale, float duration, bool horizontalOnly = false)
        {
            if (target != null) StartCoroutine(ScaleFeedback(target, scale, duration, horizontalOnly));
        }

        private static IEnumerator ScaleFeedback(RectTransform target, float scale, float duration, bool horizontalOnly)
        {
            float elapsed = 0;
            while (target != null && target.gameObject.activeInHierarchy)
            {
                float value = Mathf.Lerp(scale, 1, Mathf.SmoothStep(0, 1, elapsed / duration));
                target.localScale = new Vector3(value, horizontalOnly ? 1 : value, 1);
                if (elapsed >= duration) yield break;
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        private void FadeIn(RectTransform target, float duration = .16f)
        {
            var group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.gameObject.AddComponent<CanvasGroup>();
            StartCoroutine(FadeIn(group, duration));
        }

        private static IEnumerator FadeIn(CanvasGroup group, float duration)
        {
            float elapsed = 0;
            while (group != null && group.gameObject.activeInHierarchy)
            {
                group.alpha = Mathf.Lerp(.6f, 1, Mathf.SmoothStep(0, 1, elapsed / duration));
                if (elapsed >= duration) yield break;
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        private void AnimatePop(RectTransform target)
        {
            if (!target.gameObject.activeInHierarchy)
            {
                Destroy(target.gameObject);
                return;
            }
            var group = target.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            StartCoroutine(Pop(group));
        }

        private static IEnumerator Pop(CanvasGroup group)
        {
            float elapsed = 0;
            const float duration = .13f;
            while (group != null && elapsed < duration)
            {
                float progress = Mathf.Clamp01(elapsed / duration);
                group.alpha = 1 - progress;
                group.transform.localScale = Vector3.one * (1 + progress * .48f);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            if (group != null) Destroy(group.gameObject);
        }
    }
}
