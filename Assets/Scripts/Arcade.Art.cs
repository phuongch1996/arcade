using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const string ArtRoot = "ArcadeArt/";
        private readonly Dictionary<string, Sprite> sprites = new();

        private static bool HasPocketArt(Game game) => game is
            Game.Game2048 or Game.Arrows or Game.Balloon or Game.Rhythm or Game.Bounce or Game.BubbleShooter or
            Game.Coreball or Game.Dino or Game.DotsAndBoxes or Game.FallDown or Game.FreeCell or Game.FruitMerge or
            Game.Gomoku or Game.Headcount or Game.Horse or Game.Klondike or Game.SlidingPuzzle or Game.Snake or Game.Spider;

        // Resolve before caching so switching games cannot leak a toolbar style into other modes.
        private Sprite LoadArt(string key)
        {
            if (inGame && HasPocketArt(current) && key is
                "UI/home_48" or "UI/info_48" or "UI/pause_48" or "UI/right_48" or "UI/left_48" or
                "UI/up_48" or "UI/redo_48" or "UI/reset_48" or "UI/undo_48" or "UI/tick_48" or
                "UI/cross_48" or "UI/backspace_48" or "UI/checkbox_off_l_48" or "UI/checkbox_on_48" or
                "UI/star_48" or "UI/ticket_48" or "UI/coin_48" or "UI/human_96" or "UI/bot_96" or
                "UI/list_48" or "UI/book_48" or "UI/stopwatch_48")
                key = "Pocket/" + key;
            if (sprites.TryGetValue(key, out Sprite cached)) return cached;
            var texture = Resources.Load<Texture2D>(ArtRoot + key);
            Sprite sprite = null;
            if (texture != null)
            {
                var frame = key switch
                {
                    "Pieces/Balloon" => new Rect(109, 72, 57, 64),
                    "Pieces/PongPaddle" => new Rect(186, 69, 16, 103),
                    "Pieces/Tower" => new Rect(153, 189, 54, 26),
                    "Pieces/Downwell" => new Rect(89, 120, 60, 82),
                    "Pieces/Step" => new Rect(100, 61, 41, 75),
                    "Pieces/Spring" => new Rect(96, 178, 16, 16),
                    _ => new Rect(0, 0, texture.width, texture.height)
                };
                var border = key switch
                {
                    "UI/Lime" or "UI/Sky" or "UI/Grape" or "UI/Amber" or "UI/GlossTile" =>
                        new Vector4(33, 37, 33, 35),
                    "UI/CasualFrame" => Vector4.one * 26,
                    "UI/Tile" => Vector4.one * 11,
                    _ => Vector4.zero
                };
                sprite = Sprite.Create(texture, frame, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, border);
                sprite.name = texture.name;
            }
            sprites.Add(key, sprite);
            return sprite;
        }

        private Image Art(Transform parent, string key)
        {
            var rect = Element(key, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadArt(key);
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = image.sprite != null;
            return image;
        }

        private Image Piece(Button button, string key, float inset)
        {
            var image = Art(button.transform, key);
            Stretch(image.rectTransform);
            image.rectTransform.offsetMin = Vector2.one * inset;
            image.rectTransform.offsetMax = -Vector2.one * inset;
            return image;
        }

        private void SetArt(Image image, string key, Color tint, bool preserveAspect = true)
        {
            var sprite = LoadArt(key);
            if (sprite == null) return;
            if (image.sprite != sprite) image.sprite = sprite;
            image.color = tint;
            image.preserveAspect = preserveAspect;
        }

        private Image screenBackdrop;
        private RectTransform libraryBackdrop;
        private readonly (RectTransform rect, CanvasGroup fade, Vector2 edge)[] flyingIcons =
            new (RectTransform, CanvasGroup, Vector2)[Catalog.Length];
        private float flightPhase;

        private void CreateScreenBackdrop()
        {
            var root = Element("Screen backdrop", canvas.transform);
            Stretch(root);
            screenBackdrop = root.gameObject.AddComponent<Image>();
            screenBackdrop.raycastTarget = false;

            CreateHomeScene(root);
            libraryBackdrop = Element("Library backdrop", root);
            Stretch(libraryBackdrop);
            // Keep animated geometry separate from the scrollable library.
            libraryBackdrop.gameObject.AddComponent<Canvas>();
            for (int i = 0; i < Catalog.Length; i++)
            {
                var cover = GameCover(libraryBackdrop, Catalog[i].Id, Color.clear);
                cover.enabled = false;
                var rect = cover.rectTransform;
                rect.sizeDelta = Vector2.one * 160;
                var fade = rect.gameObject.AddComponent<CanvasGroup>();
                fade.blocksRaycasts = false;
            }
            BindBackdropIcons();
            homeHorizon.transform.SetAsLastSibling();
        }

        private void BindBackdropIcons()
        {
            for (int i=0;i<flyingIcons.Length;i++)
            {
                var rect = (RectTransform)libraryBackdrop.GetChild(i);
                // Golden angle spreads successive icons around the vanishing point.
                float angle = i * 2.399963f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var edge = direction / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
                flyingIcons[i] = (rect, rect.GetComponent<CanvasGroup>(), edge);
            }
        }

        private void AnimateHomeBackdrop(float delta)
        {
#if UNITY_EDITOR
            // Play Mode reloads keep the scene children but clear the tuple array.
            if (libraryBackdrop==null || libraryBackdrop.childCount<flyingIcons.Length) return;
            if (flyingIcons[0].rect==null) BindBackdropIcons();
#endif
            flightPhase = Mathf.Repeat(flightPhase + delta / 13f, 1f);
            Vector2 half = libraryBackdrop.rect.size * .5f;
            float scale = Mathf.Min(half.x, half.y) / 360f;
            for (int i = 0; i < flyingIcons.Length; i++)
            {
                var (rect, fade, edge) = flyingIcons[i];
                float t = Mathf.Repeat(flightPhase + (float)i / flyingIcons.Length, 1f);
                float distance = t / (2f - t);
                rect.anchoredPosition = Vector2.Scale(half, edge) * (1.27f * distance);
                rect.localScale = Vector3.one * (scale * (.09f + distance * 1.24f));
                rect.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 1 : -1) * (t * 38 - 13));
                float clearHorizon = Mathf.Clamp01((.82f - Mathf.Abs(rect.anchoredPosition.y) / Mathf.Max(1, half.y)) * 4);
                fade.alpha = Mathf.SmoothStep(0, .18f, t * 2.2f) * Mathf.SmoothStep(0, 1, (1 - t) * 10) * clearHorizon;
            }
        }

        private void UpdateScreenBackdrop(bool game)
        {
            screenBackdrop.color = game ? Color.black : PageColor;
            libraryBackdrop.gameObject.SetActive(!game);
            homeSky.gameObject.SetActive(!game);
            homeHorizon.gameObject.SetActive(!game);
            if (game) return;
            homeSky.color = ActivePalette.Sky;
            SetArt(homeHorizon, ActivePalette.Scene, Color.white, false);
            AnimateHomeBackdrop(0);
        }

        private void OnDestroy()
        {
            foreach (Sprite sprite in sprites.Values)
                if (sprite != null) Destroy(sprite);
            store?.Dispose();
            StopAdvertising();
            ReleaseRewardAd();
            StopGameAudio();
            if (fastPop != null) Destroy(fastPop);
        }
    }
}


