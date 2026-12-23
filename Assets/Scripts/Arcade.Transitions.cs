using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private ScrollRect libraryScroll;
        private bool centerLibraryRow;
        private Vector2 libraryBounds;
        private RectTransform libraryCover;
        private Game librarySelection;
        private Image travelShade;
        private CanvasGroup travelIcon;
        private Vector2 travelOrigin;
        private float travelTime;
        private bool returning, switched;
        private RectTransform touchShield, movingPanel;
        private CanvasGroup movingVeil;
        private float popupTime, popupScale = 1;
        private bool dismissing;
        private float dialogBaseScale;
        private bool UiMoving => travelShade != null || movingVeil != null;

        // Use a top-level hit target because the toolbar and modal groups ignore parent raycasts.
        private void ShieldTouches()
        {
            if (touchShield == null)
            {
                touchShield = Element("Transition input guard", canvas.transform);
                Stretch(touchShield);
                touchShield.gameObject.AddComponent<Image>().color = Color.clear;
            }
            touchShield.gameObject.SetActive(true);
            touchShield.SetAsLastSibling();
        }

        private void EnterFromLibrary(Game game, RectTransform cover)
        {
            if (UiMoving || inGame) return;
            libraryScroll.StopMovement();
            librarySelection = game;
            travelOrigin = canvas.transform.InverseTransformPoint(cover.TransformPoint(cover.rect.center));
            BeginTravel(false);
        }

        private void ReturnToLibrary()
        {
            if (UiMoving || !inGame) return;
            librarySelection = current;
            playInput?.Cancel();
            PauseRhythm();
            BeginTravel(true);
        }

        private void CenterLibraryRow(bool force = false)
        {
            if (!centerLibraryRow || libraryCover == null || inGame) return;
            // Keep tracking layout changes during rotation, but never fight a manual scroll.
            if (!UiMoving && (Input.GetMouseButton(0) || Input.touchCount > 0 || Input.mouseScrollDelta.y != 0))
            {
                centerLibraryRow = false;
                return;
            }
            var viewport = libraryScroll.viewport;
            var root = (RectTransform)canvas.transform;
            float center = viewport.InverseTransformPoint(root.TransformPoint(root.rect.center)).y;
            var bounds = new Vector2(viewport.rect.yMax - center, center - viewport.rect.yMin);
            if (!force && bounds == libraryBounds) return;
            libraryBounds = bounds;

            var content = libraryScroll.content;
            var grid = content.GetComponent<GridLayoutGroup>();
            int row = libraryCover.parent.GetSiblingIndex() / grid.constraintCount;
            int last = (content.childCount - 1) / grid.constraintCount;
            float stride = grid.cellSize.y + grid.spacing.y;
            float above = row * stride + grid.cellSize.y * .5f;
            float below = (last - row) * stride + grid.cellSize.y * .5f;
            // Add just enough room for the first or last rows to reach the screen center.
            int top = Mathf.Max(0, Mathf.CeilToInt(bounds.x - above));
            int bottom = Mathf.Max(0, Mathf.CeilToInt(bounds.y - below));
            if (grid.padding.top != top || grid.padding.bottom != bottom)
            {
                grid.padding = new RectOffset(0, 0, top, bottom);
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            }
            libraryScroll.StopMovement();
            content.anchoredPosition = Vector2.up * (top + above - bounds.x);
        }

        private void BeginTravel(bool back)
        {
            returning = back;
            switched = false;
            travelTime = 0;
            EventSystem.current?.SetSelectedGameObject(null);
            var shade = Element("Library transition", canvas.transform);
            Stretch(shade);
            travelShade = shade.gameObject.AddComponent<Image>();
            travelShade.color = Color.clear;
            var icon = GameCover(shade, librarySelection, ActivePalette.Card);
            icon.rectTransform.sizeDelta = Vector2.one * 208;
            icon.rectTransform.anchoredPosition = back ? Vector2.zero : travelOrigin;
            travelIcon = icon.gameObject.AddComponent<CanvasGroup>();
            travelIcon.alpha = 0;
            ShieldTouches();
        }

        // Screen builders stop gameplay coroutines, so this runs from Update across the swap.
        private void StepTravel(float dt)
        {
            travelTime += dt;
            float t = Mathf.Clamp01(travelTime / .34f);
            float phase = returning ? 1 - t : t;
            const float swap = .55f;
            if (!switched && (returning ? phase <= swap : phase >= swap))
            {
                switched = true;
                if (returning)
                {
                    Home();
                    // Keep the first two rows in their normal Home position. Only
                    // games after the first six use the return-to-center animation.
                    int selectedIndex = libraryCover == null || libraryCover.parent == null
                        ? int.MaxValue : libraryCover.parent.GetSiblingIndex();
                    centerLibraryRow = selectedIndex >= 6;
                    Canvas.ForceUpdateCanvases();
                    if (centerLibraryRow) CenterLibraryRow(true);
                    else
                    {
                        libraryScroll.StopMovement();
                        libraryScroll.verticalNormalizedPosition = 1;
                    }
                }
                else StartGame(librarySelection);
                travelShade.transform.SetAsLastSibling();
                ShieldTouches();
            }

            if (returning && switched && libraryCover != null)
                travelOrigin = canvas.transform.InverseTransformPoint(libraryCover.TransformPoint(libraryCover.rect.center));
            float approach = Mathf.Clamp01(phase / swap);
            float reveal = Mathf.InverseLerp(swap, 1, phase);
            float ease = Mathf.SmoothStep(0, 1, approach);
            var rect = (RectTransform)travelIcon.transform;
            rect.anchoredPosition = Vector2.Lerp(travelOrigin, Vector2.zero, ease);
            rect.localScale = Vector3.one * (1 + .26f * ease + .64f * reveal * reveal);
            travelShade.color = new Color(.025f, .035f, .08f, ease * (1 - Mathf.SmoothStep(0, 1, reveal)));
            travelIcon.alpha = Mathf.SmoothStep(0, 1, approach * 5) * (1 - reveal);
            if (t < 1) return;
            travelShade.gameObject.SetActive(false);
            Destroy(travelShade.gameObject);
            travelShade = null;
            travelIcon = null;
        }

        private void AnimateDialog(RectTransform veil, RectTransform panel, bool close = false)
        {
            if (movingVeil != null && movingVeil.transform != veil) FinishDialog();
            if (!veil.TryGetComponent(out movingVeil)) movingVeil = veil.gameObject.AddComponent<CanvasGroup>();
            movingPanel = panel;
            dialogBaseScale = close ? panel.localScale.x : 1;
            dismissing = close;
            popupTime = 0;
            if (close) EventSystem.current?.SetSelectedGameObject(null);
            ShieldTouches();
            StepDialog(0);
        }

        private void StepDialog(float dt)
        {
            popupTime += dt;
            float t = Mathf.Clamp01(popupTime / (dismissing ? .145f : .225f));
            float fade = Mathf.SmoothStep(0, 1, t);
            movingVeil.alpha = dismissing ? 1 - fade : Mathf.Min(1, fade * 1.6f);
            float u = 1 - t;
            popupScale = dismissing ? 1 - .14f * t * t : 1 + .16f * u * u * (1.6f - 2.6f * u);
            if (movingPanel != null && movingPanel != resultPanel)
                movingPanel.localScale = Vector3.one * (dialogBaseScale * popupScale);
            if (t >= 1) FinishDialog();
        }

        private void FinishDialog()
        {
            if (dismissing)
            {
                movingVeil.gameObject.SetActive(false);
                Destroy(movingVeil.gameObject);
            }
            else
            {
                movingVeil.alpha = 1;
                if (movingPanel != null && movingPanel != resultPanel) movingPanel.localScale = Vector3.one;
            }
            popupScale = 1;
            movingVeil = null;
            movingPanel = null;
        }

        private void StepTransitions()
        {
            if (touchShield == null || !touchShield.gameObject.activeSelf) return;
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            if (travelShade != null) StepTravel(dt);
            if (movingVeil != null) StepDialog(dt);
            if (UiMoving) return;
            touchShield.gameObject.SetActive(false);
            ResumeRhythm();
        }
    }
}
