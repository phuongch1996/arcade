using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static string SkinKey(Game game, int index) => $"arcade.skin.{game}.{index}";
        private static bool OwnsSkin(Game game, int index) =>
            index == 0 || PlayerPrefs.GetInt(SkinKey(game, index)) == 1;

        private int SelectedSkin(string pref, int count)
        {
            int selected = PlayerPrefs.GetInt(pref);
            return selected > 0 && selected < count && OwnsSkin(current, selected) ? selected : 0;
        }

        private void SkinChoice(Image tile, Image preview, int index, string title, string pref, Action select)
        {
            Game game = current;
            Image badge = null;
            if (!OwnsSkin(game, index))
            {
                badge = BeatBox(tile.transform, "Locked", 7, 7, 106, 42, new Color32(15, 25, 49, 248));
                BeatPlace(Art(badge.transform, "Pocket/Shop/Lock").rectTransform, 6, 5, 32, 32);
                BeatText(badge.transform, AllowsReward ? "1 AD" : "—", 37, 0, 63, 42, 23).fontStyle = FontStyle.Bold;
            }

            void Equip()
            {
                if (badge != null) badge.gameObject.SetActive(false);
                PlayerPrefs.SetInt(pref, index);
                PlayerPrefs.Save();
                select();
            }

            BeatClick(tile, () =>
            {
                if (gameOverlay != null || rewardAd != null) return;
                if (OwnsSkin(game, index)) Equip();
                else OfferSkin(game, index, title, preview.sprite, Equip);
            });
        }

        private void OfferSkin(Game game, int index, string title, Sprite preview, Action equip)
        {
            var panel = OpenGameOverlay("Unlock theme");
            var overlay = gameOverlay;
            var image = Element("Theme preview", panel).gameObject.AddComponent<Image>();
            image.sprite = preview;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Size(image.rectTransform, -1, 156);
            Label(panel, title, 35, 54, Ink).fontStyle = FontStyle.Bold;
            var statusText = Label(panel, AllowsReward ? "Watch one ad to unlock this theme permanently." : "Theme ads are unavailable.", 26, 106, Ink);
            Button watch = null;
            if (AllowsReward) watch = AddGameMenuAction(panel, "Watch ad", "Watch ad", "UI/right_48", LimeTheme, Watch);
            AddGameMenuAction(panel, "Cancel", "Cancel", "UI/cross_48", AmberTheme, CloseGameOverlay);

            void Watch()
            {
                if (rewardAd != null || gameOverlay != overlay) return;
                watch.interactable = false;
                statusText.text = "Loading ad...";
                WatchRewardAd(() =>
                {
                    PlayerPrefs.SetInt(SkinKey(game, index), 1);
                    PlayerPrefs.Save();
                }, outcome =>
                {
                    if (gameOverlay != overlay || !overlay) return;
                    if (outcome == AdOutcome.Granted)
                    {
                        CloseGameOverlay();
                        equip();
                        return;
                    }
                    statusText.text = outcome == AdOutcome.Skipped ? "Watch the full ad to unlock this theme."
                        : "Ad unavailable. Check your connection and try again.";
                    watch.interactable = true;
                });
            }
        }
    }
}
