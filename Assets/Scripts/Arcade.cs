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
            LiquidSort, Ludo, MemoryCard, MemoryKey, Minesweeper, Pong,
            Quick100, Schulte, SlidingPuzzle, Snake, Spider, SpinAround,
            StepUp, Storage, Sudoku, Switch, Tetris, TicTacToe,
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
            new(Game.Game2048, "2048", "Puzzles", "Slide tiles and combine matching values."),
            new(Game.Arrows, "Arrow Escape", "Puzzles", "Clear a route for every bent arrow."),
            new(Game.Balloon, "Balloon Volley", "Arcade", "Time one shot through the swaying balloons. Pop at least 140 to win."),
            new(Game.Rhythm, "Beat Blocks", "Arcade", "Tap each tile when the blue fill reaches the top. Use Offset to adjust timing."),
            new(Game.Bounce, "Spring Jump", "Arcade", "Hold to charge and release to jump. Land on any pillar. Only a new pillar earns points."),
            new(Game.BubbleShooter, "Bubble Shooter", "Arcade", "Aim bubbles to clear clusters of three."),
            new(Game.Coreball, "Pin Circle", "Arcade", "Tap to shoot a pin straight up. Avoid the pins on the rotating wheel."),
            new(Game.Dino, "Desert Dash", "Arcade", "Tap the right side to jump over cacti. Hold the left side to duck under flocks of birds."),
            new(Game.DotsAndBoxes, "Dots and Boxes", "Table", "Close squares and claim more than the rival."),
            new(Game.FallDown, "Downwell", "Arcade", "Hold the left or right half to move. Stay on screen. Score +1 per second and +1 per new platform."),
            new(Game.FreeCell, "FreeCell", "Table", "Tap to move or drag a card or run. Stack down in alternating colors. Use the four cells to free cards. Build each suit from Ace to King. Moves and auto-collection cost points. Finish faster for a bonus."),
            new(Game.FruitMerge, "Orchard Drop", "Arcade", "Drag to aim and release to drop. Match fruits to merge. Keep fruit below the dashed line."),
            new(Game.Gomoku, "Five in a Row", "Table", "Tap a blue dot to place a stone. Red goes first. Connect five across, down or diagonally to win."),
            new(Game.Headcount, "Headcount", "Memory", "Count humans inside the house. Watch the left side, chimney and right exit. Ignore aliens."),
            new(Game.Horse, "Hoofbeat", "Memory", "Tap the red pad. The dot shows which pad comes next. Your first tap starts the clock."),
            new(Game.Klondike, "Klondike Solitaire", "Table", "Tap to move, or drag cards. Stack down in alternating colors. Any card can fill an empty column. Build each suit from Ace to King. Tap the stock to draw or recycle. Moves cost one point. Finish faster for a bonus."),
            new(Game.Klotski, "Number Slide", "Puzzles", "Tap a tile in the same row or column as the gap to slide the whole line. Sort the numbers left to right, top to bottom, or rebuild the picture. Normal tracks time. Challenge counts each slide once."),
            new(Game.LiquidSort, "Liquid Sort", "Puzzles", "Sort every color into its own tube."),
            new(Game.Ludo, "Ludo", "Table", "Roll, race and take your pieces home."),
            new(Game.MemoryCard, "Memory Pairs", "Memory", "Turn over cards and find their matches."),
            new(Game.MemoryKey, "Memory Keys", "Memory", "Watch and repeat the sequence of lit keys."),
            new(Game.Minesweeper, "Minesweeper", "Puzzles", "Tap to reveal a clue. Swipe down on a hidden cell to toggle its flag."),
            new(Game.Pong, "Paddle Duel", "Arcade", "Return the ball and score past the opponent."),
            new(Game.Quick100, "Quick 100", "Memory", "Pop all bubbles in order, starting at 1."),
            new(Game.Schulte, "Schulte Table", "Memory", "Find the numbers in increasing order."),
            new(Game.SlidingPuzzle, "Element Clash", "Puzzles", "Drag across orbs and release to line up three or more. Time drains while dragging. Match clocks to refill it."),
            new(Game.Snake, "Snake", "Arcade", "Swipe to steer. Eat, grow and avoid your tail."),
            new(Game.Spider, "Spider Solitaire", "Table", "Build complete descending runs to clear the table."),
            new(Game.SpinAround, "Spin Stop", "Arcade", "Tap when the pointer crosses the scoring zone."),
            new(Game.StepUp, "Stair Dash", "Arcade", "Tap the left or right side of the stairs before time runs out."),
            new(Game.Storage, "Shelf Sort", "Puzzles", "Group matching items into shelves of three."),
            new(Game.Sudoku, "Sudoku", "Puzzles", "Fill the 9 × 9 grid using the given clues."),
            new(Game.Switch, "Lights and Loot", "Arcade", "Switch on the lamps and collect what they reveal."),
            new(Game.Tetris, "Falling Blocks", "Arcade", "Tap to rotate. Drag sideways to move. Pull down to speed up and release to drop."),
            new(Game.TicTacToe, "Tic-Tac-Toe", "Table", "Play three in a row against a friend or the CPU."),
            new(Game.TowerStack, "Tower Stack", "Arcade", "Tap the playfield to drop the moving floor onto the tower."),
            new(Game.Zuma, "Marble Trail", "Arcade", "Match groups of three before the marbles reach the exit.")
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

        private void Awake()
        {
            Application.targetFrameRate = 60;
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
            CreateScreenBackdrop();
            Home();
        }

        private void Update()
        {
            FitPageSafeArea();
            if (settings != null)
            {
#if UNITY_IOS && !UNITY_EDITOR
                PollRestorePurchases();
#endif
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
                AnimateHomeBackdrop(Time.unscaledDeltaTime);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (gameOverlay != null) CloseGameOverlay();
                else Home();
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
            SaveKlondikeRound();
            SaveSlide();
            SaveOrchard();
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
                Button(filters, name, () => { filter = selection; Home(); }, color, 22, ButtonKind.Tab);
            }

            RectTransform viewport = Element("Game library", page);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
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

            var cards = new List<(Game game, Transform view)>();
            foreach (var entry in Catalog)
            {
                if (filter != "All" && entry.Category != filter) continue;
                var item = Button(content, "", () => StartGame(entry.Id), Color.clear, kind: ButtonKind.Piece);
                item.name = entry.Title;
                var artwork = GameCover(item.transform, entry.Id, new Color32(25, 26, 31, 255));
                var cover = artwork.rectTransform;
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
            backing.rectTransform.sizeDelta = new Vector2(60, 60);
            backing.color = new Color32(16, 23, 35, 192);
            var star = Art(hitArea, HasPocketArt(entry.Id) ? "Pocket/UI/star_48" : "UI/star_48");
            star.rectTransform.sizeDelta = new Vector2(40, 40);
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
            var title = Label(identity, "Pocket Arcade", 48, 60, Ink, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            AddControlShadow(title.gameObject, true);
            AddHomeWallet(identity);

            HeaderIcon(row, "Shop", "UI/cart_48", GrapeTheme, () => OpenShop(0));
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
            int bottomPadding = Mathf.CeilToInt(Mathf.Max(0, ScreenBottomMargin - safeBottom) * canvasHeight);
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
                float pageWidth = current == Game.Dino ? centeredWidth : Mathf.Min(scaler.referenceResolution.x, centeredWidth);
                if (pageWidth > 0 && !Mathf.Approximately(page.sizeDelta.x, pageWidth))
                    page.sizeDelta = new Vector2(pageWidth, 0);
            }
            FitGameOverlay();
        }

        private void LateUpdate()
        {
            FitGameBody();
            if (resultPanel != null) FitGameResult();
        }

        private void FitGameBody()
        {
            if (gameViewport == null) return;
            if (current == Game.Klotski) { FitSlide(); return; }
            if (current == Game.Horse) { FitHoofbeat(); return; }
            if (current == Game.Headcount) { FitHeadcount(); return; }
            if (current == Game.Gomoku) { FitGomoku(); return; }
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

        public void StartGame(Game game) => ChooseLevel(game);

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
                case Game.Ludo: StartLudo(); break;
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
                case Game.Switch: StartSwitch(); break;
                case Game.Tetris: StartTetris(); break;
                case Game.TicTacToe: StartTicTacToe(); break;
                case Game.TowerStack: StartTower(); break;
                case Game.Zuma: StartZuma(); break;
            }
        }

        // These two Godot GameInfo resources have landscape enabled in APK 1089194.
        private static bool UsesLandscape(Game game) => game is Game.Dino or Game.Pong;

        private void BuildPage(bool game)
        {
            bool landscape = game && UsesLandscape(current);
            Vector2 resolution = landscape ? LandscapeResolution : PortraitResolution;
            scaler.referenceResolution = resolution;
#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS
            var orientation = landscape ? ScreenOrientation.LandscapeLeft : ScreenOrientation.Portrait;
            if (DeviceScreen.orientation != orientation) DeviceScreen.orientation = orientation;
#endif
            if (settings != null) CloseSettings();
            if (shop != null) CloseShop();
            gameOverlay = null;
            gameResult = null;
            resultPanel = null;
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
            bool picker = level == null;
            if (!picker) BuildGameStatus(landscape);
            gameViewport = Element("Game viewport", page);
            Size(gameViewport, -1, 0);
            gameViewport.GetComponent<LayoutElement>().flexibleHeight = 1;
            body = Stack(gameViewport, picker ? new RectOffset(24, 24, 24, 24) : null, picker ? 12 : 9);
            if (picker)
            {
                body.name = "Mode picker";
                StyleFrame(body.gameObject.AddComponent<Image>(), Color.Lerp(GamePageColor, Tile, .48f));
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



