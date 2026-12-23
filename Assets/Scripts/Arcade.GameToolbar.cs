using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const float ToolbarSpacing = 15;
        private const float HudButtonHeight = 68;
        private const float ToolbarButtonWidth = 84;
        private RectTransform toolbarCenter;
        private RectTransform gameToolbar, gameOverlay;
        private Button gamePauseButton;
        private float gameplayTime;
        private RectTransform gameStatusPanel;
        private LayoutElement hudActionSpacer;
        private Text statusDetail;
        private bool GameplayPaused => AdBlocking || UiMoving || gameOverlay != null || shop != null;

        private void BuildGameStatus(bool landscape)
        {
            hudActionSpacer = null;
            gameStatusPanel = Stack(page, null, 0);
            gameStatusPanel.name = "Game HUD";
            Size(gameStatusPanel, -1, landscape ? 76 : 92);
            gameStatusPanel.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            status = GameStatusLabel(gameStatusPanel, 48, landscape ? 45 : 54);
            statusDetail = Label(gameStatusPanel, "", 28, landscape ? 29 : 32, Muted);
            statusDetail.name = "Game status detail";
            statusDetail.resizeTextForBestFit = true;
            statusDetail.resizeTextMinSize = 18;
            statusDetail.resizeTextMaxSize = 28;
            statusDetail.gameObject.SetActive(false);
        }

        private void SetGameStatus(string primary, string detail = "")
        {
            status.text = primary;
            statusDetail.text = detail;
            statusDetail.gameObject.SetActive(detail.Length > 0);
        }

        private RectTransform AddHudActionRow(bool alignLeft = false)
        {
            var hudSize = gameStatusPanel.GetComponent<LayoutElement>();
            var row = Row(page, hudSize.preferredHeight);
            row.SetSiblingIndex(gameStatusPanel.GetSiblingIndex());
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.padding = new RectOffset(18, 18, 0, 0);
            gameStatusPanel.SetParent(row, false);
            hudSize.flexibleWidth = 1;
            if (alignLeft)
                status.alignment = statusDetail.alignment = TextAnchor.MiddleLeft;
            else
            {
                var spacer = Element("HUD balance", row);
                spacer.SetAsFirstSibling();
                hudActionSpacer = spacer.gameObject.AddComponent<LayoutElement>();
            }
            return row;
        }

        private RectTransform AddGameToolbar(Transform parent)
        {
            var row = Row(parent, HeaderButtonSize);
            row.name = "Game toolbar";
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = ToolbarSpacing;
            if (parent == page && !UsesLandscape(current)) layout.padding.left = layout.padding.right = 18;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childForceExpandWidth = false;
            row.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            ToolbarIcon(row, "Library", "UI/home_48", ReturnToLibrary);
            toolbarCenter = Element("Toolbar center", row);
            toolbarCenter.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            ToolbarIcon(row, "How to play", "UI/info_48", ShowGameInfo);
            gamePauseButton = ToolbarIcon(row, "Pause", "UI/pause_48", ToggleGamePause);
            gamePauseButton.interactable = level != null;
            gameToolbar = row;
            return row;
        }

        private Button ToolbarIcon(Transform parent, string name, string icon, Action action)
        {
            var button = HeaderIcon(parent, name, icon, SkyTheme, action);
            Size((RectTransform)button.transform, ToolbarButtonWidth, HeaderButtonSize);
            var face = button.image;
            face.sprite = LoadArt("UI/Tile");
            face.pixelsPerUnitMultiplier = 1.6f;
            face.rectTransform.offsetMin = new Vector2(0, 5);
            var depth = face.gameObject.AddComponent<Shadow>();
            BindTheme(face, ThemePart.Button);
            depth.effectDistance = new Vector2(0, -5);
            var glyph = button.transform.Find("Button icon").GetComponent<Image>();
            glyph.GetComponent<Shadow>().enabled = false;
            glyph.rectTransform.sizeDelta = Vector2.one * 42;
            glyph.color = Color.white;
            return button;
        }

        private static string InstructionsKey(Game game) => "arcade.instructions." + game;

        private void ShowGameInfo()
        {
            var entry = Array.Find(Catalog, item => item.Id == current);
            var panel = OpenGameOverlay("Game instructions");
            panel.sizeDelta = new Vector2(UsesLandscape(current) ? 660 : 560, 0);
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 28, 32);
            layout.spacing = 16;
            var icon = Art(panel, "Pocket/Home/" + current);
            Size(icon.rectTransform, -1, UsesLandscape(current) ? 84 : 112);
            Label(panel, entry.Title, 38, 52, Ink).fontStyle = FontStyle.Bold;
            string instructions = current == Game.Balloon && level != null
                ? $"Tap to fire your only arrow. Pop at least {level.goal} of the {level.count} balloons before they cross the dashed line."
                : entry.Description;
            // Let the text supply its wrapped height, including the longer card game rules.
            var rules = Label(panel, instructions, 28, -1, Ink);
            rules.name = "Instructions";
            rules.lineSpacing = 1.1f;
            AddGameMenuAction(panel, "Close rules", "Got it", "UI/tick_48", LimeTheme, CloseGameOverlay);
        }

        private void ToggleGamePause()
        {
            if (gameOverlay != null)
            {
                CloseGameOverlay();
                return;
            }

            var panel = OpenGameOverlay("Game pause");
            OfferAdBreak(panel);
            if ((current is Game.FallDown or Game.FreeCell or Game.Klondike or Game.Spider or Game.FruitMerge or Game.Gomoku or Game.Headcount or Game.Horse or Game.LiquidSort or Game.MemoryCard or Game.MemoryKey or Game.Minesweeper or Game.Quick100 or Game.Schulte or Game.SlidingPuzzle or Game.Snake or Game.Pong || HasArcadeBoard(current)) && !ended)
            {
                panel.sizeDelta = new Vector2(370,0);
                Label(panel,"Paused",38,58,DinoInk);
                if(current==Game.Sudoku)
                {
                    panel.sizeDelta=new Vector2(492,0);
                    GridOptions((title,value,change)=>{
                        var option=Element("Grid option",panel);
                        Size(option,-1,68);
                        QuickToggle(option,title,436,value,b=>{ change(b); DrawNumberGrid(); });
                    });
                }
                var row = Row(panel,68);
                row.GetComponent<HorizontalLayoutGroup>().spacing = 24;
                DotActionStyle(Button(row,"Reset",()=>ChooseLevel(current),SkyTheme,26,icon:"UI/reset_48"));
                DotActionStyle(Button(row,"Resume",CloseGameOverlay,SkyTheme,26,icon:"UI/right_48"));
                return;
            }
            if (current == Game.DotsAndBoxes && !ended)
            {
                ShowDotsPause(panel);
                return;
            }
            Label(panel, ended ? "Game menu" : "Paused", 36, 54, Ink).fontStyle = FontStyle.Bold;
            AddGameMenuAction(panel, "Resume", ended ? "Back to result" : "Resume", "UI/right_48", LimeTheme, CloseGameOverlay);
            AddGameMenuAction(panel, "Restart", "Restart", "UI/reset_48", SkyTheme, () => RestartLevel(false));
            if (HasLevelChoices(current))
                AddGameMenuAction(panel, "Modes", "Modes", "UI/list_48", GrapeTheme, () => ChooseLevel(current));
        }

        private Button AddGameMenuAction(RectTransform panel, string name, string label, string icon, Color color, Action action)
        {
            var row = Row(panel, HudButtonHeight);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            var button = Button(row, label, action, color, 26, icon: icon);
            button.name = name;
            if (current is Game.DotsAndBoxes or Game.FallDown or Game.FreeCell or Game.Klondike or Game.Spider or Game.FruitMerge or Game.Gomoku or Game.Headcount or Game.Horse or Game.LiquidSort or Game.MemoryCard or Game.MemoryKey or Game.Minesweeper or Game.Quick100 or Game.Schulte or Game.SlidingPuzzle or Game.Snake or Game.Pong || HasArcadeBoard(current)) DotActionStyle(button);
            FitActionButton(button.GetComponentInChildren<Text>());
            return button;
        }

        private RectTransform OpenGameOverlay(string name)
        {
            cancelAdLoad?.Invoke();
            if (metronome != null) metronome.Stop();
            if (current == Game.BubbleShooter) CancelBubbleAim();
            else if (playInput != null) playInput.Cancel();
            if (gameOverlay != null)
            {
                gameOverlay.gameObject.SetActive(false);
                Destroy(gameOverlay.gameObject);
            }
            var pageInput = page.GetComponent<CanvasGroup>();
            if (pageInput == null) pageInput = page.gameObject.AddComponent<CanvasGroup>();
            pageInput.interactable = pageInput.blocksRaycasts = false;
            themeViews.RemoveAll(view => view.image == null);
            gameOverlay = Element(name, page);
            gameOverlay.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            gameOverlay.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            gameOverlay.gameObject.AddComponent<Image>().color = new Color32(31, 15, 35, 191);
            Stretch(gameOverlay);
            FitGameOverlay();
            if (gamePauseButton.interactable) SetButtonIcon(gamePauseButton, "UI/right_48");
            PauseRhythm();
            EventSystem.current?.SetSelectedGameObject(null);
            return GamePopup(gameOverlay, 468);
        }

        private void FitGameOverlay()
        {
            if (playTapArea != null) FitGameVeil(playTapArea);
            if (gameOverlay != null) FitGameVeil(gameOverlay);
            if (gameResult != null) FitGameVeil(gameResult);
        }

        private void FitGameVeil(RectTransform veil)
        {
            var padding = page.GetComponent<VerticalLayoutGroup>().padding;
            float top = gameToolbar.GetComponent<LayoutElement>().preferredHeight + padding.top + 12;
            veil.offsetMin = new Vector2(0, padding.bottom);
            veil.offsetMax = new Vector2(0, -top);
        }

        private void CloseGameOverlay()
        {
            cancelAdLoad?.Invoke();
            if (metronome != null) metronome.Stop();
            AnimateDialog(gameOverlay, (RectTransform)gameOverlay.GetChild(0), true);
            gameOverlay = null;
            var input = page.GetComponent<CanvasGroup>();
            input.interactable = input.blocksRaycasts = true;
            SetButtonIcon(gamePauseButton, "UI/pause_48");
            ResumeRhythm();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private RectTransform GamePopup(RectTransform veil, float width)
        {
            var popup = Stack(veil, new RectOffset(18, 18, 18, 18), 10);
            popup.anchorMin = popup.anchorMax = new Vector2(.5f, .5f);
            popup.sizeDelta = new Vector2(width, 0);
            popup.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var surface = popup.gameObject.AddComponent<Image>();
            veil.GetComponent<Image>().color = new Color(0, 0, 0, .69f);
            StyleFrame(surface, PageColor, .9f);
            BindTheme(surface, ThemePart.Surface);
            var rim = surface.gameObject.AddComponent<Outline>();
            rim.effectColor = ActivePalette.Edge;
            rim.effectDistance = new Vector2(2, -2);
            AnimateDialog(veil, popup);
            return popup;
        }

        private IEnumerator WaitForGameplay(float seconds)
        {
            float until = gameplayTime + seconds;
            while (gameplayTime < until) yield return null;
        }
    }
}
