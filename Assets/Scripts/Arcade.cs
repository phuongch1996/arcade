using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DeviceScreen = UnityEngine.Device.Screen;

namespace PocketArcade
{
    public sealed partial class Arcade : MonoBehaviour
    {
        public enum Game
        {
            Game2048, Arrows, Balloon, Rhythm, Bounce, BubbleShooter,
            // Keep the existing numeric IDs and cover palette for the remaining games.
            Coreball = 7, Dino, DotsAndBoxes, FallDown, FreeCell,
            FruitMerge, Gomoku, Headcount, Horse, Klondike, Klotski,
            LiquidSort, MemoryCard = 20, MemoryKey, Minesweeper, Pong,
            Quick100, Schulte, SlidingPuzzle, Snake, Spider, SpinAround,
            StepUp, Storage, Sudoku, Tetris = 34, TicTacToe,
            TowerStack, Zuma
        }

        private readonly struct Entry
        {
            public readonly Game Id;
            public readonly string Title, Category, Description;
            public Entry(Game id, string title, string category, string description)
            {
                Id = id;
                Title = title;
                Category = category;
                Description = description;
            }
        }

        private static readonly Entry[] Catalog =
        {
            new(Game.Game2048, "2048", "Puzzles", "Swipe to slide all tiles. Equal numbers merge when they touch. Make a 2048 tile and keep playing for a higher score."),
            new(Game.Arrows, "Arrow Escape", "Puzzles", "Tap an arrow to slide it off the board. If another arrow blocks its path, free that one first. Clear all arrows to win."),
            new(Game.Balloon, "Balloon Volley", "Arcade", "Time one shot through the swaying balloons. Pop at least 140 to win."),
            new(Game.Rhythm, "Beat Blocks", "Arcade", "Tap each tile when the blue fill reaches the top. Use Offset to adjust timing."),
            new(Game.Bounce, "Spring Jump", "Arcade", "Hold to charge and release to jump. Land on any pillar. Only a new pillar earns points."),
            new(Game.BubbleShooter, "Bubble Shooter", "Arcade", "Hold and drag to aim, then release to shoot. Match three or more bubbles of one color. Clear the board before the bubbles reach the dashed line."),
            new(Game.Coreball, "Pin Circle", "Arcade", "Tap to shoot a pin straight up. Avoid the pins on the rotating wheel."),
            new(Game.Dino, "Desert Dash", "Arcade", "Tap the right side to jump over cacti. Hold the left side to duck under flocks of birds."),
            new(Game.DotsAndBoxes, "Dots and Boxes", "Table", "Tap between two dots to draw a line. Close a box to claim it and take another turn. Win by collecting the most boxes."),
            new(Game.FallDown, "Downwell", "Arcade", "Drag left or right to land on platforms. Stop dragging to stop moving sideways. Avoid the top and bottom. Score +1 per second and +1 per new platform."),
            new(Game.FreeCell, "FreeCell", "Table", "Tap to move or drag a card or run. Stack down in alternating colors. Use the four cells to free cards. Build each suit from Ace to King. Moves and auto-collection cost points. Finish faster for a bonus."),
            new(Game.FruitMerge, "Orchard Drop", "Arcade", "Drag to aim and release to drop. Match fruits to merge. Keep fruit below the dashed line."),
            new(Game.Gomoku, "Five in a Row", "Table", "Tap a blue dot to place a stone. Red goes first. Connect five across, down or diagonally to win."),
            new(Game.Headcount, "Headcount", "Memory", "Count humans inside the house. Watch the left side, chimney and right exit. Ignore aliens."),
            new(Game.Horse, "Hoofbeat", "Memory", "Tap the red pad. The dot shows which pad comes next. Your first tap starts the clock."),
            new(Game.Klondike, "Klondike Solitaire", "Table", "Tap to move, or drag cards. Stack down in alternating colors. Any card can fill an empty column. Build each suit from Ace to King. Tap the stock to draw or recycle. Moves cost one point. Finish faster for a bonus."),
            new(Game.Klotski, "Number Slide", "Puzzles", "Tap a tile in the same row or column as the gap to slide the whole line. Sort the numbers left to right, top to bottom, or rebuild the picture. Normal tracks time. Challenge counts each slide once."),
            new(Game.LiquidSort, "Liquid Sort", "Puzzles", "Tap a tube, then a highlighted destination. Pour onto the same color or into an empty tube. Fill each tube with one color in as few pours as possible."),
            new(Game.MemoryCard, "Memory Pairs", "Memory", "Flip two cards to match pictures. Clear the board quickly to keep your points."),
            new(Game.MemoryKey, "Memory Keys", "Memory", "Watch which keys move and listen to the notes. Tap the keys in the same order. Each round adds one more note."),
            new(Game.Minesweeper, "Minesweeper", "Puzzles", "Tap to reveal a tile. Numbers count nearby mines. Swipe down to mark or unmark a tile. Open all safe tiles to win."),
            new(Game.Pong, "Paddle Duel", "Arcade", "Touch your half to serve. Drag up or down to return the ball. First to 5 wins."),
            new(Game.Quick100, "Quick 100", "Memory", "Pop the bubbles from 1 upward. Tap Hint to highlight the next number for 1 ticket."),
            new(Game.Schulte, "Schulte Table", "Memory", "Tap from 1 to the last number. Correct taps add 10 points and mistakes cost 10. Finish faster for a higher score."),
            new(Game.SlidingPuzzle, "Element Clash", "Puzzles", "Hold to drag and line up 3 or more. Arrows show double damage. Combos multiply damage. Match clocks to gain time."),
            new(Game.Snake, "Snake", "Arcade", "Swipe to turn. Each pink orb gives one point and adds a segment. Avoid the walls and your own body."),
            new(Game.Spider, "Spider Solitaire", "Table", "Tap or drag a card or a same-suit run onto a card one rank higher. Fill empty columns before dealing. Clear eight suited runs from King to Ace. Moves cost 1 point. Each full run earns 100."),
            new(Game.SpinAround, "Spin Stop", "Arcade", "Tap on cyan for 1 point or yellow for 5. Beat the timer."),
            new(Game.StepUp, "Stair Dash", "Arcade", "Tap left or right toward the next step. You can queue several jumps before landing."),
            new(Game.Storage, "Shelf Sort", "Puzzles", "Drag an item to a free front slot. Match three on a shelf to refill the timer."),
            new(Game.Sudoku, "Sudoku", "Puzzles", "Use 1–9 once per row, column and box. Tap the pencil for notes or the eraser to clear a cell."),
            new(Game.Tetris, "Falling Blocks", "Arcade", "Tap to rotate. Drag sideways to move. Pull down to speed up and release to drop."),
            new(Game.TicTacToe, "Tic-Tac-Toe", "Table", "Tap an empty square to place your mark. Get three in a row across, down or diagonally before your opponent does."),
            new(Game.TowerStack, "Tower Stack", "Arcade", "Tap to place a floor. Each new layer moves along the other axis. Align perfectly for a combo. Undo removes two floors."),
            new(Game.Zuma, "Marble Trail", "Arcade", "Aim and release to shoot. Tap the launcher to swap colors. Join three or more to clear them.")
        };

        private static readonly Color Ink = new Color32(255, 249, 239, 255);
        private static readonly Color Muted = new Color32(228, 199, 210, 255);
        private static readonly Color Background = new Color32(38, 23, 48, 255);
        private static readonly Color Panel = new Color32(79, 42, 74, 255);
        private static readonly Color Tile = new Color32(117, 57, 99, 255);
        private static readonly Color Accent = new Color32(99, 236, 189, 255);
        private static readonly Color Gold = new Color32(255, 208, 97, 255);
        private static readonly Color Coral = new Color32(255, 108, 125, 255);

        private static readonly Vector2 PortraitResolution = new(720, 1280);
        private static readonly Vector2 LandscapeResolution = new(1280, 720);
        private const float ScreenBottomMargin = .11f;
        private Font font;
        private Canvas canvas;
        private CanvasScaler scaler;
        private RectTransform page, body, controls, gameViewport;
        private float gameBodyWidth, gameContentWidth;
        private Text status;
        private Game current;
        private System.Random random = new();
        private bool inGame, ended;
        private int score;
        private float timeLeft;
        private Action tick;
        private string filter = "All";
        private const string FavoritesKey = "library.favorites";
        private readonly HashSet<Game> favorites = new();

        public static int GameCount => Catalog.Length;
        internal bool CanAskReminderPermission => !inGame && !AdBlocking && !adBackground && shop == null && settings == null;
        internal bool ReminderPlayActive => inGame && level != null && !ended && !GameplayPaused &&
            settings == null && !adBackground && (current != Game.Rhythm || beatPlaying && !beatPaused);

        private void Awake()
        {
            ApplyFrameRate();
#if UNITY_ANDROID && !UNITY_EDITOR
            InvokeRepeating(nameof(CheckDisplayRate), 2f, 2f);
#endif
            adRules = new AdSettings();
            wallet = new ArcadeWallet();
            LoadFavorites();
            InitializeAudioSettings();
            if (FindFirstObjectByType<Camera>() == null)
            {
                var backdrop = new GameObject("Backdrop Camera", typeof(Camera));
                backdrop.transform.SetParent(transform, false);
                var camera = backdrop.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = ShellBackdrop;
                camera.cullingMask = 0;
            }
            if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("Event System", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvasObject = new GameObject("Arcade Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = PortraitResolution;
            if (Application.isBatchMode)
            {
                CreateScreenBackdrop();
                Home();
                return;
            }
            BeginLaunch(seedSource.Next(WalletThemes.Length));
            StartStore();
            StartAdvertising();
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            gameObject.AddComponent<PlayPouchReminders>();
#endif
        }

        private void Update()
        {
            StepTransitions();
            UpdateStore();
            UpdateAdvertising();
            if (launchCover != null)
            {
                UpdateLaunch(Time.realtimeSinceStartupAsDouble);
                return;
            }
            UpdateMusicMix();
            FitPageSafeArea();
            if (AdBlocking || UiMoving) return;
            if (offers != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseOffers();
                return;
            }
            if (settings != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
                return;
            }
            if (shop != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseShop();
                else UpdateWalletShop();
                return;
            }
            if (!inGame)
            {
                // Daily gifts and timed bonuses can become available while Home stays open.
                if (Time.unscaledTime >= refreshShopAt)
                {
                    RefreshShopDot();
                    refreshShopAt = Time.unscaledTime + .5f;
                }
                AnimateHomeBackdrop(Time.unscaledDeltaTime);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (gameOverlay != null) CloseGameOverlay();
                else ReturnToLibrary();
                return;
            }
            if (!ended && !GameplayPaused)
            {
                gameplayTime += Time.unscaledDeltaTime;
                tick?.Invoke();
            }
        }

        private void Home()
        {
            SaveArrowProgress();
            SaveBubbleRound();
            SaveFreeRound();
            SaveKlondikeRound(); SaveSpiderRound();
            SaveSlide(); SaveLiquid();
            SaveOrchard(); SaveBoardRound();
            collapseRequested = inGame;
            inGame = false;
            tick = null;
            StopAllCoroutines();
            StopGameAudio();
            BuildPage(false);
            PlayMenuMusic();
            AddHomeHeader();
            var filters = Row(page, 54);
            foreach (var name in new[] { "All", "Puzzles", "Arcade", "Table", "Memory" })
            {
                string selection = name;
                Color color = filter == name ? LimeTheme : name == "Table" ? GrapeTheme : CategoryTheme(name);
                Button(filters, name, () => { filter = selection; Home(); FadeIn(libraryScroll.content); }, color, 22, ButtonKind.Tab);
            }

            RectTransform viewport = Element("Game library", page);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = libraryScroll = viewport.gameObject.AddComponent<ScrollRect>();
            libraryCover = null;
            centerLibraryRow = false;
            Size(viewport, -1, 800);
            viewport.GetComponent<LayoutElement>().flexibleHeight = 1;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;
            var content = Element("Cards", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;
            const float coverSize = 208, captionHeight = 52;
            grid.cellSize = new Vector2(coverSize, coverSize + captionHeight);
            grid.spacing = new Vector2(16, 12);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            homeSceneSpace = Element("Horizon space", page).gameObject.AddComponent<LayoutElement>();
            FitHomeScene();

            var cards = new List<(Game game, Transform view)>();
            foreach (var entry in Catalog)
            {
                if (filter != "All" && entry.Category != filter) continue;
                var item = Button(content, "", null, Color.clear, kind: ButtonKind.Piece);
                item.name = entry.Title;
                var artwork = GameCover(item.transform, entry.Id, ActivePalette.Card);
                BindTheme(artwork, ThemePart.Card);
                var cover = artwork.rectTransform;
                if (entry.Id == librarySelection) libraryCover = cover;
                item.onClick.AddListener(() =>
                {
                    PlayGameSound("click", .35f);
                    EnterFromLibrary(entry.Id, cover);
                });
                cover.anchorMin = cover.anchorMax = new Vector2(.5f, 1);
                cover.pivot = new Vector2(.5f, 1);
                cover.sizeDelta = Vector2.one * coverSize;
                cover.anchoredPosition = Vector2.zero;
                item.targetGraphic = artwork;
                cards.Add((entry.Id, item.transform));
                AddFavoriteStar(cover, entry, SortCards);

                var caption = Label(item.transform, entry.Title, 28, -1, Color.white);
                var captionRect = caption.rectTransform;
                captionRect.anchorMin = Vector2.zero;
                captionRect.anchorMax = Vector2.right;
                captionRect.offsetMin = new Vector2(3, 0);
                captionRect.offsetMax = new Vector2(-3, captionHeight);
                caption.resizeTextForBestFit = true;
                caption.resizeTextMinSize = 21;
                caption.resizeTextMaxSize = 28;
                AddControlShadow(caption.gameObject, false);
            }
            SortCards();

            void SortCards()
            {
                int index = 0;
                foreach (var card in cards.OrderByDescending(card => favorites.Contains(card.game)))
                    card.view.SetSiblingIndex(index++);
            }
        }

        private void LoadFavorites()
        {
            var saved = new HashSet<string>(PlayerPrefs.GetString(FavoritesKey).Split(','), StringComparer.Ordinal);
            favorites.Clear();
            foreach (var entry in Catalog)
                if (saved.Contains(entry.Id.ToString())) favorites.Add(entry.Id);
        }

        private void AddFavoriteStar(RectTransform cover, Entry entry, Action sortCards)
        {
            var button = Button(cover, "", null, Color.clear, kind: ButtonKind.Piece);
            button.name = $"Favorite {entry.Title}";
            var hitArea = (RectTransform)button.transform;
            hitArea.anchorMin = hitArea.anchorMax = hitArea.pivot = Vector2.one;
            hitArea.sizeDelta = new Vector2(80, 80);
            hitArea.anchoredPosition = Vector2.zero;

            var backing = Art(hitArea, "UI/circle_96");
            backing.rectTransform.sizeDelta = Vector2.one * 52;
            backing.color = new Color32(16, 23, 35, 220);
            var star = Art(hitArea, "Pocket/UI/star_48");
            star.rectTransform.sizeDelta = Vector2.one * 38;
            // Keep the full touch target while clearing the artwork below it.
            star.rectTransform.anchoredPosition = backing.rectTransform.anchoredPosition = new Vector2(9, 9);
            button.targetGraphic = star;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(ToggleFavorite);
            RefreshStar();

            void ToggleFavorite()
            {
                if (!favorites.Add(entry.Id)) favorites.Remove(entry.Id);
                PlayGameSound("click", .35f);
                PlayerPrefs.SetString(FavoritesKey, string.Join(",", Catalog
                    .Where(game => favorites.Contains(game.Id)).Select(game => game.Id.ToString())));
                PlayerPrefs.Save();
                RefreshStar();
                sortCards();
            }

            void RefreshStar()
            {
                star.color = favorites.Contains(entry.Id) ? Gold : new Color32(148, 159, 176, 255);
            }
        }

        private void AddHomeHeader()
        {
            const float headerHeight = 108;
            var row = Row(page, headerHeight);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var identity = Stack(row, null, 6);
            Size(identity, 0, headerHeight);
            identity.GetComponent<LayoutElement>().flexibleWidth = 1;
            var title = Label(identity, "PlayPouch", 48, 60, Ink, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            AddControlShadow(title.gameObject, true);
            AddHomeWallet(identity);

            AddNoAdsIcon(row);
            var cart = HeaderIcon(row, "Shop", "UI/cart_48", GrapeTheme, () => OpenShop(0));
            homeShopDot = AddRewardDot(cart, 25);
            RefreshShopDot();
            HeaderIcon(row, "Settings", "UI/settings_48", LimeTheme, OpenSettings);
        }

        private void FitPageSafeArea()
        {
            int height = DeviceScreen.height;
            Rect safeArea = DeviceScreen.safeArea;
            if (height <= 0 || safeArea.height <= 0) return;
            float safeBottom = Mathf.Clamp01(safeArea.yMin / height);
            var bottom = new Vector2(.5f, safeBottom);
            var top = new Vector2(.5f, Mathf.Clamp01(safeArea.yMax / height));
            if (page.anchorMin != bottom) page.anchorMin = bottom;
            if (page.anchorMax != top) page.anchorMax = top;

            float canvasHeight = ((RectTransform)canvas.transform).rect.height;
            float banner = (formats?.BannerHeightPixels ?? 0) / (float)height;
            int bottomPadding = Mathf.CeilToInt(Mathf.Max(banner, ScreenBottomMargin - safeBottom) * canvasHeight);
            var layout = page.GetComponent<VerticalLayoutGroup>();
            var padding = layout.padding;
            if (padding.bottom != bottomPadding)
                layout.padding = new RectOffset(padding.left, padding.right, padding.top, bottomPadding);
            if (inGame && (current is Game.Bounce or Game.FallDown) && level != null && actionField != null &&
                actionField.parent == page && actionField.offsetMin.y != bottomPadding)
                actionField.offsetMin = Vector2.up * bottomPadding;
            if (inGame && DeviceScreen.width > 0)
            {
                float left = safeArea.xMin / DeviceScreen.width;
                float right = 1 - safeArea.xMax / DeviceScreen.width;
                float centeredWidth = ((RectTransform)canvas.transform).rect.width * (1 - 2 * Mathf.Max(left, right));
                float pageWidth = UsesLandscape(current) ? centeredWidth : Mathf.Min(scaler.referenceResolution.x, centeredWidth);
                if (pageWidth > 0 && !Mathf.Approximately(page.sizeDelta.x, pageWidth))
                    page.sizeDelta = new Vector2(pageWidth, 0);
            }
            if (!inGame) FitHomeScene();
            FitGameOverlay();
        }

        private void LateUpdate()
        {
            if (centerLibraryRow) CenterLibraryRow();
            FitGameBody();
            if (resultPanel != null) FitGameResult();
        }

        private void FitGameBody()
        {
            if (gameViewport == null) return;
            if (current==Game.TowerStack)
            {
                if(level==null) FitCenteredBoard(towerPanel);
                return;
            }
            if (current==Game.Storage)
            {
                if(level==null) FitCenteredBoard(shelfPreview);
                FitCenteredBoard(actionField,bottomInset:level==null ? 0 : 136);
                return;
            }
            if (HasArcadeBoard(current))
            {
                FitCenteredBoard(actionField,current==Game.Zuma && level!=null ? 1.09f : 1f);
                return;
            }
            if (current == Game.Snake) { FitSnake(); return; }
            if (current == Game.SlidingPuzzle) { FitElements(); return; }
            if (current == Game.Schulte) { FitCenteredBoard(scanRoot); return; }
            if (current == Game.Pong) { FitPong(); return; }
            if (current == Game.LiquidSort) { FitCenteredBoard(liquidRoot); return; }
            if (current == Game.Minesweeper) { FitCenteredBoard(mineRoot); return; }
            if (current == Game.Quick100) { if (level == null) FitCenteredBoard(quickPanel); return; }
            if (current == Game.MemoryKey) { FitCenteredBoard(keyRoot); return; }
            if (current == Game.MemoryCard) { FitCenteredBoard(pairsRoot); return; }
            if (current == Game.Klotski) { FitSlide(); return; }
            if (current == Game.Horse) { FitHoofbeat(); return; }
            if (current == Game.Headcount) { FitHeadcount(); return; }
            if (current == Game.Gomoku) { FitGomoku(); return; }
            if (current == Game.Spider) { FitSpider(); return; }
            if (current == Game.Klondike) { FitKlondike(); return; }
            if (current == Game.FreeCell) { FitFreeTable(); return; }
            if (current == Game.FruitMerge) { FitOrchard(); return; }
            if (current == Game.BubbleShooter && actionField != null && actionField.parent == page)
            {
                FitBubbleField();
                return;
            }
            float height = LayoutUtility.GetPreferredHeight(body);
            var area = gameViewport.rect.size - new Vector2(16, 20);
            if (height <= 0 || area.x <= 0 || area.y <= 0) return;
            float scale = Mathf.Min(1.25f, Mathf.Min(area.x / gameContentWidth, area.y / height));
            if (current == Game.FallDown && level == null) scale = Mathf.Min(1,scale);
            var size = new Vector2(gameBodyWidth, height);
            if (body.sizeDelta != size) body.sizeDelta = size;
            var bodyScale = new Vector3(scale, scale, 1);
            if (body.localScale != bodyScale) body.localScale = bodyScale;
            if (current == Game.Coreball && level != null) FitPinCircle();
        }

        public void StartGame(Game game)
        {
            ChooseLevel(game);
            // Only entering from the library should introduce a game, never a restart or mode change.
            string key = InstructionsKey(game);
            if (PlayerPrefs.HasKey(key)) return;
            ShowGameInfo();
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
        }

        private void OpenGameplay(Game game, ArrowSave arrowSave = null)
        {
            switch (game)
            {
                case Game.Game2048: Start2048(); break;
                case Game.Arrows: StartArrows(arrowSave); break;
                case Game.Balloon: StartBalloon(); break;
                case Game.Rhythm: StartRhythm(); break;
                case Game.Bounce: StartBounce(); break;
                case Game.BubbleShooter: StartBubbleShooter(); break;
                case Game.Coreball: StartCoreball(); break;
                case Game.Dino: StartDino(); break;
                case Game.DotsAndBoxes: StartDots(); break;
                case Game.FallDown: StartFallDown(); break;
                case Game.FreeCell: StartSolitaire(); break;
                case Game.FruitMerge: StartFruit(); break;
                case Game.Gomoku: StartGomoku(); break;
                case Game.Headcount: StartHeadcount(); break;
                case Game.Horse: StartHorse(); break;
                case Game.Klondike: StartSolitaire(); break;
                case Game.Klotski: StartKlotski(); break;
                case Game.LiquidSort: StartLiquid(); break;
                case Game.MemoryCard: StartMemoryCards(); break;
                case Game.MemoryKey: StartMemoryKeys(); break;
                case Game.Minesweeper: StartMines(); break;
                case Game.Pong: StartPong(); break;
                case Game.Quick100: StartQuick100(); break;
                case Game.Schulte: StartScan(); break;
                case Game.SlidingPuzzle: StartSliding(); break;
                case Game.Snake: StartSnake(); break;
                case Game.Spider: StartSolitaire(); break;
                case Game.SpinAround: StartSpin(); break;
                case Game.StepUp: StartStepUp(); break;
                case Game.Storage: StartStorage(); break;
                case Game.Sudoku: StartSudoku(); break;
                case Game.Tetris: StartTetris(); break;
                case Game.TicTacToe: StartTicTacToe(); break;
                case Game.TowerStack: StartTower(); break;
                case Game.Zuma: StartZuma(); break;
            }
        }

        private static bool UsesLandscape(Game game) => game is Game.Dino or Game.Pong or Game.FreeCell or Game.Spider;

        private void BuildPage(bool game)
        {
            bool landscape = game && UsesLandscape(current);
            Vector2 resolution = landscape ? LandscapeResolution : PortraitResolution;
            scaler.referenceResolution = resolution;
#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS
            var orientation = landscape ? ScreenOrientation.LandscapeLeft : ScreenOrientation.Portrait;
            if (DeviceScreen.orientation != orientation) DeviceScreen.orientation = orientation;
#endif
            if (offers != null) CloseOffers();
            if (settings != null) CloseSettings();
            if (shop != null) CloseShop();
            homeSceneSpace = null;
            themeViews.Clear();
            cancelAdLoad?.Invoke();
            gameOverlay = null;
            gameResult = null;
            resultPanel = null;
            hudHint = null;
            playInput = null;
            playTapArea = null;
            gameViewport = null;
            controls = null;
            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            int sidePadding = !game || current == Game.Balloon ? 28 : landscape ? 32 : 12;
            page = Stack(canvas.transform, new RectOffset(sidePadding, sidePadding, landscape ? 20 : 26, 22),
                landscape ? 8 : 12);
            page.anchorMin = new Vector2(.5f, 0);
            page.anchorMax = new Vector2(.5f, 1);
            page.sizeDelta = new Vector2(resolution.x, 0);
            FitPageSafeArea();
            UpdateScreenBackdrop(game);
            page.gameObject.AddComponent<RectMask2D>();
            if (!game) return;
            if (current == Game.Balloon && level != null)
            {
                BuildBalloonPlayfield();
                return;
            }
            AddGameToolbar(page);
            bool picker = level == null && current is not (Game.Schulte or Game.SlidingPuzzle or Game.Snake or Game.TowerStack or Game.Storage);
            if (!picker) BuildGameStatus(landscape);
            gameViewport = Element("Game viewport", page);
            Size(gameViewport, -1, 0);
            gameViewport.GetComponent<LayoutElement>().flexibleHeight = 1;
            body = Stack(gameViewport, picker ? new RectOffset(24, 24, 24, 24) : null, picker ? 12 : 9);
            if (picker)
            {
                body.name = "Mode picker";
                StyleFrame(body.gameObject.AddComponent<Image>(), PageColor);
                status = GameStatusLabel(body, 48, 62);
            }
            body.anchorMin = body.anchorMax = new Vector2(.5f, .5f);
            body.anchoredPosition = Vector2.zero;
            gameBodyWidth = picker ? 464 : resolution.x - (landscape ? 104 : 56);
            gameContentWidth = gameBodyWidth;
            body.sizeDelta = new Vector2(gameBodyWidth, 0);
            controls = Stack(page, null, 8);
        }

        private static RectTransform Element(string name, Transform parent)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Stack(Transform parent, RectOffset padding, float spacing)
        {
            var rect = Element("Stack", parent);
            Stretch(rect);
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding ?? new RectOffset();
            layout.spacing = spacing;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            return rect;
        }

        private RectTransform Row(Transform parent, float height)
        {
            var row = Element("Row", parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 9;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            Size(row, -1, IsBottomControls(parent) ? Mathf.Min(92, height * BottomActionScale) : height);
            row.GetComponent<LayoutElement>().flexibleHeight = 0;
            return row;
        }

        private static void Size(RectTransform rect, float width, float height)
        {
            var size = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = width;
            size.preferredHeight = height;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private Text Label(Transform parent, string value, int pixels, float height, Color color,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rect = Element(value.Length == 0 ? "Label" : value, parent);
            if (height >= 0) Size(rect, -1, height);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = pixels;
            label.color = color;
            label.text = value;
            label.alignment = align;
            label.raycastTarget = false;
            label.supportRichText = false;
            return label;
        }

        private Text GameStatusLabel(Transform parent, int pixels, float height)
        {
            var label = Label(parent, "", pixels, height, Ink);
            label.name = "Game status";
            label.fontStyle = FontStyle.Bold;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = pixels / 2;
            label.resizeTextMaxSize = pixels;
            AddControlShadow(label.gameObject, true);
            return label;
        }

        private RectTransform Grid(Transform parent, int columns, int rows, float side, float gap = 6)
        {
            if (IsBottomControls(parent)) side *= BottomActionScale;
            float height = rows * side + (rows - 1) * gap;
            RectTransform rect;
            if (parent == body)
            {
                float width = columns * side + (columns - 1) * gap + 16;
                var holder = CenteredGameRow(height);
                rect = FramedArea(holder, "Board", width, height, Background);
                gameContentWidth = width;
            }
            else rect = Element("Board", parent);
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.cellSize = new Vector2(side, side);
            grid.spacing = Vector2.one * gap;
            grid.childAlignment = TextAnchor.UpperCenter;
            if (parent != body) Size(rect, -1, height);
            return rect;
        }

        private RectTransform CenteredGameRow(float height)
        {
            var row = Row(body, height);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            return row;
        }

        private static void Clear(Transform target)
        {
            foreach (Transform child in target)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private void Shuffle<T>(IList<T> values)
        {
            for (int i = values.Count - 1; i > 0; --i)
            {
                int j = random.Next(i + 1);
                (values[i], values[j]) = (values[j], values[i]);
            }
        }

    }
}



