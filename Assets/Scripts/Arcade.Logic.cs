using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private int[] solution;
        private bool[] fixedCells;
        private int selectedCell;

        [Serializable] private class SudokuSave
        {
            public int[] digits,answer,notes;
            public bool[] given;
            public int selected;
            public float elapsed;
            public bool pencil;
        }

        private bool sudokuPeers,sudokuMatches,sudokuErrors,pencilMode;
        private int[] pencilBits;
        private Image[] sudokuFrames,sudokuTiles,sudokuKeys;
        private Text[] sudokuLabels;
        private Image pencilButton;
        private float puzzleElapsed;
        private string sudokuBest;

        private void ReadGridOptions()
        {
            sudokuPeers=PlayerPrefs.GetInt("sudoku.peers",1)!=0;
            sudokuMatches=PlayerPrefs.GetInt("sudoku.matches",1)!=0;
            sudokuErrors=PlayerPrefs.GetInt("sudoku.errors",1)!=0;
        }

        private void GridOptions(Action<string,bool,Action<bool>> option)
        {
            option("Highlight peers",sudokuPeers,b=>{ sudokuPeers=b; PlayerPrefs.SetInt("sudoku.peers",b?1:0); });
            option("Same numbers",sudokuMatches,b=>{ sudokuMatches=b; PlayerPrefs.SetInt("sudoku.matches",b?1:0); });
            option("Show errors",sudokuErrors,b=>{ sudokuErrors=b; PlayerPrefs.SetInt("sudoku.errors",b?1:0); });
        }

        private void GenerateSudoku(int target)
        {
            var digits = Enumerable.Range(1, 9).ToArray();
            var bands = new[] { 0, 1, 2 };
            var stacks = new[] { 0, 1, 2 };
            Shuffle(digits);
            Shuffle(bands);
            Shuffle(stacks);
            int[] rows = ScrambleSudokuAxis(bands), cols = ScrambleSudokuAxis(stacks);
            solution = Enumerable.Range(0, 81).Select(i =>
                digits[(rows[i / 9] * 3 + rows[i / 9] / 3 + cols[i % 9]) % 9]).ToArray();
            var puzzle = (int[])solution.Clone();
            var cells = Enumerable.Range(0, 81).ToArray();
            Shuffle(cells);
            int removed = 0;
            foreach (int cell in cells)
            {
                puzzle[cell] = 0;
                if (CountSudokuSolutions(puzzle) != 1) puzzle[cell] = solution[cell];
                else if (++removed == target) break;
            }
            fixedCells = puzzle.Select(value => value != 0).ToArray();
            board = solution.Select((value, i) => fixedCells[i] ? value : 0).ToArray();
        }

        private void StartSudoku()
        {
            ReadGridOptions();
            selectedCell=-1;
            puzzleElapsed=0;
            pencilMode=false;
            pencilBits=new int[81];
            if(restoringBoard==null) GenerateSudoku(level.count);
            else
            {
                var data=JsonUtility.FromJson<SudokuSave>(restoringBoard.payload);
                board=data.digits; solution=data.answer; fixedCells=data.given;
                pencilBits=data.notes; selectedCell=data.selected;
                puzzleElapsed=data.elapsed; pencilMode=data.pencil;
            }
            captureBoard=()=>JsonUtility.ToJson(new SudokuSave { digits=board,answer=solution,given=fixedCells,
                selected=selectedCell,notes=pencilBits,pencil=pencilMode,elapsed=puzzleElapsed });
            ArcadeBoard(688,934);
            int best=PlayerPrefs.GetInt(LevelScoreKey());
            sudokuBest="Best "+(best>0 ? FormatRunTime(best) : "—");
            var hint=Button(AddHudActionRow(alignLeft:true),"Hint",RevealSudokuHint,LimeTheme,24,icon:"UI/ticket_48");
            FitActionButton(hint.GetComponentInChildren<Text>(),HudButtonHeight);
            sudokuFrames=new Image[81];
            sudokuTiles=new Image[81];
            sudokuLabels=new Text[81];
            for(int i=0;i<81;i++)
            {
                int n=i,x=i%9,y=i/9;
                var frame=sudokuFrames[i]=BeatBox(actionField,"Cell "+i,3+74*x+10*(x/3),3+74*y+10*(y/3),71,71,OceanBlue);
                sudokuTiles[i]=BeatBox(frame.transform,"Fill",4,4,63,63,OceanBlue);
                sudokuLabels[i]=BeatText(frame.transform,"",0,0,71,71,42);
                BeatClick(frame,()=>{ selectedCell=n; DrawNumberGrid(); });
            }
            sudokuKeys=new Image[9];
            for(int n=0;n<9;n++)
            {
                int digit=n+1;
                var key=sudokuKeys[n]=BeatBox(actionField,"Digit "+digit,4+115*(n%6),718+110*(n/6),103,98,OceanBlue);
                BeatText(key.transform,digit.ToString(),0,0,103,98,48);
                BeatClick(key,()=>EnterGridNumber(digit));
            }
            pencilButton=BeatBox(actionField,"Notes",464,828,103,98,OceanBlue);
            var pencil=BeatBox(pencilButton.transform,"Pencil",46,14,15,59,Color.white).rectTransform;
            pencil.pivot=Vector2.one*.5f;
            pencil.anchoredPosition=new Vector2(53,-45);
            pencil.localEulerAngles=Vector3.back*42;
            BeatBox(pencil,"Tip",4,60,7,10,SunYellow);
            BeatBox(pencil,"Eraser",0,-7,15,9,NeonPink);
            BeatClick(pencilButton,()=>{ pencilMode=!pencilMode; DrawNumberGrid(); });
            var erase=BeatBox(actionField,"Erase",579,828,103,98,OceanBlue);
            BeatPlace(Art(erase.transform,"UI/backspace_48").rectTransform,22,20,59,59);
            BeatClick(erase,()=>EnterGridNumber(0));
            DrawNumberGrid();
            tick=()=>{ puzzleElapsed+=Time.unscaledDeltaTime; UpdateSudokuTime(); };
        }

        private void UpdateSudokuTime()
        {
            score=Mathf.RoundToInt(puzzleElapsed*1000);
            SetGameStatus(FormatRunTime(score),sudokuBest);
        }

        private void RevealSudokuHint()
        {
            if(ended) return;
            int hint=selectedCell;
            if(hint<0 || board[hint]==solution[hint])
            {
                hint=0;
                while(hint<81 && board[hint]==solution[hint]) hint++;
            }
            if(hint>=81 || !SpendSupportTicket()) return;
            selectedCell=hint;
            EnterGridNumber(solution[hint],true);
        }

        private int[] ScrambleSudokuAxis(int[] groups)
        {
            var axis = new List<int>();
            foreach (int group in groups)
            {
                var items = new[] { group * 3, group * 3 + 1, group * 3 + 2 };
                Shuffle(items);
                axis.AddRange(items);
            }
            return axis.ToArray();
        }

        private static int CountSudokuSolutions(int[] numbers)
        {
            int cell = -1, mask = 0, best = 10;
            for (int i = 0; i < 81; i++)
            {
                if (numbers[i] != 0) continue;
                int used = 0, row = i / 9, col = i % 9, box = row / 3 * 27 + col / 3 * 3;
                for (int j = 0; j < 9; j++)
                {
                    used |= 1 << numbers[row * 9 + j];
                    used |= 1 << numbers[j * 9 + col];
                    used |= 1 << numbers[box + j / 3 * 9 + j % 3];
                }
                int options = 0x3fe & ~used;
                int count = 0;
                for (int bits = options; bits != 0; bits &= bits - 1) count++;
                if (count == 0) return 0;
                if (count >= best) continue;
                cell = i;
                mask = options;
                best = count;
                if (count == 1) break;
            }
            if (cell < 0) return 1;
            int solutions = 0;
            for (int digit = 1; digit <= 9; digit++)
            {
                if ((mask & (1 << digit)) == 0) continue;
                numbers[cell] = digit;
                solutions += CountSudokuSolutions(numbers);
                if (solutions >= 2) break;
            }
            numbers[cell] = 0;
            return solutions;
        }

        private static bool GridPeer(int a,int b) => a/9==b/9 || a%9==b%9 || a/27==b/27 && a%9/3==b%9/3;

        private void DrawNumberGrid()
        {
            UpdateSudokuTime();
            int[] counts=new int[10];
            for(int i=0;i<81;i++)
            {
                int digit=board[i];
                bool error=digit!=0 && digit!=solution[i];
                if(!error) counts[digit]++;
                bool peer=selectedCell>=0 && GridPeer(i,selectedCell);
                bool same=selectedCell>=0 && digit!=0 && digit==board[selectedCell];
                Color fill=fixedCells[i]?OceanBlue:IceBlue;
                if(sudokuPeers && i!=selectedCell && peer) fill=Color.Lerp(fill,Color.black,.36f);
                sudokuTiles[i].color=fill;
                sudokuFrames[i].color=i==selectedCell ? SunYellow : sudokuErrors && error ? NeonPink :
                    sudokuMatches && same ? Color.white : fill;
                var label=sudokuLabels[i];
                label.color=error && sudokuErrors ? new Color32(162,0,38,255) : Color.white;
                bool notes=digit==0 && pencilBits[i]!=0;
                label.resizeTextForBestFit=false;
                label.fontSize=notes?17:41;
                label.lineSpacing=notes ? .92f : 1;
                if(!notes) label.text=digit==0?"":digit.ToString();
                else
                {
                    var text=new System.Text.StringBuilder();
                    for(int d=1;d<=9;d++)
                    {
                        text.Append((pencilBits[i]&(1<<d))!=0?(char)('0'+d):'\u2007');
                        if(d<9) text.Append(d%3==0?'\n':' ');
                    }
                    label.text=text.ToString();
                }
            }
            for(int n=0;n<9;n++) sudokuKeys[n].GetComponent<Button>().interactable=counts[n+1]<9;
            pencilButton.color=pencilMode?SunYellow:OceanBlue;
        }

        private void EnterGridNumber(int digit,bool hint=false)
        {
            if(ended || selectedCell<0 || fixedCells[selectedCell]) return;
            if(pencilMode && !hint && digit>0)
            {
                if(board[selectedCell]!=0) return;
                pencilBits[selectedCell]^=1<<digit;
            }
            else
            {
                board[selectedCell]=digit;
                pencilBits[selectedCell]=0;
                if(digit==solution[selectedCell])
                    for(int i=0;i<81;i++)
                        if(GridPeer(i,selectedCell)) pencilBits[i]&=~(1<<digit);
            }
            DrawNumberGrid();
            if(!board.SequenceEqual(solution)) return;
            score=Mathf.Max(1,score);
            Finish("Grid complete",won:true);
        }
    }
}
