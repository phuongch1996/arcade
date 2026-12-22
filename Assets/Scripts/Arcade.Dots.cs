using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private static readonly Color DotBlue = new Color32(20,73,223,255);
        private static readonly Color DotRed = new Color32(255,41,32,255);
        private static readonly Color DotYellow = new Color32(252,248,0,255);
        private static readonly Color DotBackground = new Color32(23,23,23,255);
        private Image dotPlayer;
        private Text dotRedScore, dotYellowScore;
        private float dotBotAt;

        private void DotTile(Image face, Color tint, float scale = 1)
        {
            face.sprite = LoadArt("UI/Tile");
            face.type = Image.Type.Sliced;
            face.pixelsPerUnitMultiplier = scale;
            face.color = tint;
        }

        private void DotActionStyle(Button button, ThemePart part = ThemePart.Button)
        {
            DotTile(button.image,BeatCyan,1.6f);
            var shadow = button.image.gameObject.AddComponent<Shadow>();
            BindTheme(button.image, part);
            shadow.effectDistance = Vector2.down*5;
            var label = button.GetComponentInChildren<Text>();
            label.fontStyle = FontStyle.Normal;
            label.color = Color.white;
            if (label.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
            var icon = button.transform.Find("Button icon");
            if (icon != null && icon.TryGetComponent<Shadow>(out var iconShadow)) iconShadow.enabled = false;
        }

        private void ShowDotOptions(LevelPreset[] presets)
        {
            screenBackdrop.color = new Color32(14,14,14,255);
            gameBodyWidth = gameContentWidth = 502;
            DotTile(body.GetComponent<Image>(),DotBackground,.7f);
            status.text = "Dots and Boxes";
            status.fontStyle = FontStyle.Normal;
            status.resizeTextMaxSize = 36;
            status.GetComponent<Outline>().enabled = false;
            int side = presets[0].columns;
            bool local = false, second = false;
            AddModeRange("Size",1,9,2,side,n=>side=n,n=>$"{n}×{n}");
            var mode = Row(body,58);
            var cpu = Button(mode,"Vs CPU",null,SkyTheme,24,icon:"UI/bot_96");
            var two = Button(mode,"Two players",null,SkyTheme,24,icon:"UI/human_96");
            DotActionStyle(cpu);
            DotActionStyle(two);
            var difficulty = AddDifficultySlider();
            var order = Button(Row(body,58),"Play second",null,SkyTheme,24,icon:"UI/checkbox_off_l_48");
            DotActionStyle(order);
            void Choose(bool multiplayer)
            {
                local = multiplayer;
                cpu.image.color = local ? DotBlue : BeatCyan;
                two.image.color = local ? BeatCyan : DotBlue;
                difficulty.transform.parent.gameObject.SetActive(!local);
                order.transform.parent.gameObject.SetActive(!local);
            }
            cpu.onClick.AddListener(()=>{ PlayGameSound("click", .35f); Choose(false); });
            two.onClick.AddListener(()=>{ PlayGameSound("click", .35f); Choose(true); });
            order.onClick.AddListener(()=>
            {
                PlayGameSound("click", .35f);
                second = !second;
                SetButtonIcon(order,second ? "UI/checkbox_on_48" : "UI/checkbox_off_l_48");
            });
            Choose(false);
            var start = Button(Row(body,66),"Start",()=>
            {
                int index = local ? 0 : (int)difficulty.value;
                var setup = presets[index].Copy();
                setup.local = local;
                setup.second = !local && second;
                setup.columns = side;
                setup.record = (local ? ".local" : ".level."+index)+$".{side}x{side}";
                PlayConfiguredLevel(Game.DotsAndBoxes,index,seedSource.Next(),setup);
            },SkyTheme,29,icon:"UI/right_48");
            DotActionStyle(start);
            FadeIn(body);
        }

        private void ShowDotsPause(RectTransform panel)
        {
            Label(panel,"Paused",35,56,Color.white);
            var actions = Row(panel,64);
            actions.GetComponent<HorizontalLayoutGroup>().spacing = 22;
            DotActionStyle(Button(actions,"Restart",()=>RestartLevel(false),SkyTheme,26,icon:"UI/reset_48"));
            DotActionStyle(Button(actions,"Resume",CloseGameOverlay,SkyTheme,26,icon:"UI/right_48"));
            var modes = Button(Row(panel,54),"Modes",()=>ChooseLevel(current),SkyTheme,23,icon:"UI/list_48");
            DotActionStyle(modes);
            modes.image.color = DotBlue;
        }

        private void BuildDotsHud()
        {
            screenBackdrop.color = DotBackground;
            status.gameObject.SetActive(false);
            Size(gameStatusPanel,-1,184);
            foreach (var button in gameToolbar.GetComponentsInChildren<Button>())
                Size((RectTransform)button.transform,72,72);
            var hud = Element("Turn and scores",gameStatusPanel);
            hud.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            hud.anchorMin = hud.anchorMax = hud.pivot = new Vector2(.5f,1);
            hud.sizeDelta = new Vector2(360,174);
            hud.anchoredPosition = Vector2.zero;
            var turn = BeatText(hud,"Current player",0,48,254,64,36,TextAnchor.MiddleRight);
            turn.color = new Color32(223,223,223,255);
            dotPlayer = BeatBox(hud,"Current player",271,48,64,64,DotRed);
            BeatBox(hud,"Red score",0,128,184,48,DotRed);
            BeatBox(hud,"Yellow score",176,128,184,48,DotYellow);
            var seam = Element("Score split",hud);
            BeatPlace(seam,168,128,12,48);
            seam.gameObject.AddComponent<Image>().color = DotRed;
            dotRedScore = BeatText(hud,"0",0,128,180,48,34);
            dotYellowScore = BeatText(hud,"0",180,128,180,48,34);
            dotYellowScore.color = DotBackground;

            var row = Row(gameStatusPanel,68);
            row.GetComponent<LayoutElement>().ignoreLayout = true;
            row.anchorMin = row.anchorMax = row.pivot = Vector2.one;
            row.sizeDelta = new Vector2(156,68);
            row.anchoredPosition = Vector2.left*18;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleRight;
            AddUndoRow(row:row);
            DotActionStyle(undoButton);
            var label = undoButton.GetComponentInChildren<Text>();
            label.resizeTextMaxSize = label.fontSize = 32;
            var ticket = (RectTransform)undoButton.transform.Find("Button icon");
            ticket.sizeDelta = Vector2.one*34;
            label.rectTransform.offsetMin = new Vector2(52,8);
            FitActionButton(label,68);
        }

        private void StartDots()
        {
            dotSize = level.columns*2+1;
            board = new int[dotSize*dotSize];
            System.Array.Clear(dotScores,0,dotScores.Length);
            tableTurn = 1;
            BuildDotsHud();
            // Balance the board below the score strip, within the bottom safe margin.
            Size(Element("Board spacing",body),-1,150);
            actionField = Element("Dots and Boxes",body);
            Size(actionField,-1,580);
            float pitch = 508f/level.columns;
            float dot = Mathf.Min(32,pitch*.23f);
            float line = dot*.5f;
            float span = pitch-dot;
            dotMarks = new Image[board.Length];
            for (int i=0;i<board.Length;i++)
            {
                int y=i/dotSize;
                Vector2 pos = BoardPoint(dotSize,pitch*.5f,i%dotSize,y);
                if (IsDotBox(i))
                {
                    var box = Shape("Box",Color.clear,span,span,pos.x,pos.y).GetComponent<Image>();
                    box.sprite=LoadArt("Pocket/Box");
                    dotMarks[i]=box;
                }
                else if (IsDotEdge(i))
                {
                    bool horizontal = (y&1)==0;
                    var edge = Shape("Edge",DotBlue,horizontal?span:line,horizontal?line:span,pos.x,pos.y).GetComponent<Image>();
                    DotTile(edge,DotBlue,14/line);
                    dotMarks[i]=edge;
                    float hit = Mathf.Min(64,pitch*.5f);
                    var touch = Shape("Draw edge",Color.clear,horizontal?span:hit,horizontal?hit:span,pos.x,pos.y);
                    int at=i;
                    BeatClick(touch.GetComponent<Image>(),()=>PlayDots(at), clickSound:false);
                }
                else Shape("Dot",DotBlue,dot,dot,pos.x,pos.y,"Pocket/Stone");
            }
            if (!TableLocal) tick = TickDotBot;
            DrawDots();
        }

        private void DrawDots()
        {
            dotPlayer.color = tableTurn==1 ? DotRed : DotYellow;
            dotRedScore.text = dotScores[1].ToString();
            dotYellowScore.text = dotScores[2].ToString();
            bool botTurn = !TableLocal && tableTurn!=TableHuman;
            if (botTurn) dotBotAt=gameplayTime+.36f;
            undoButton.interactable = !botTurn && undoHistory.Count>0;
            for (int i=0;i<dotMarks.Length;i++)
            {
                var image = dotMarks[i];
                if (image==null) continue;
                int side = board[i];
                bool box = IsDotBox(i);
                Color color = side==1 ? DotRed : side==2 ? DotYellow : box ? Color.clear : DotBlue;
                if (image.color==color) continue;
                image.color=color;
                if (box && side!=0) PlayScaleFeedback(image.rectTransform,.72f,.14f);
            }
        }
    }
}
