using System;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class Arcade
    {
        private const float GomokuPitch = 48;
        private int gomokuWinner;
        private float gomokuBotAt, gomokuFinishAt;
        private bool GomokuBotTurn => !TableLocal && tableTurn != TableHuman;

        private void StartGomoku()
        {
            gomokuSize = level.columns;
            board = new int[gomokuSize * gomokuSize];
            tableTurn = 1;
            tableMoves = 0;
            gomokuWinner = 0;
            gomokuFinishAt = -1;
            BuildGomokuBoard();
            tick = TickGomoku;
            BindPlayInput(actionField,TapGomoku);
            UpdateGomokuTurn();
        }

        private void TapGomoku(Vector2 screenPoint)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(actionField,screenPoint,
                canvas.worldCamera,out var p)) return;
            int x = Mathf.FloorToInt(gomokuSize*.5f + p.x/GomokuPitch);
            int y = Mathf.FloorToInt(gomokuSize*.5f - p.y/GomokuPitch);
            if (x>=0 && y>=0 && x<gomokuSize && y<gomokuSize) PlaceStone(y*gomokuSize+x);
        }

        private void PlaceStone(int at)
        {
            if (ended || GameplayPaused || gomokuFinishAt>=0 || GomokuBotTurn || board[at]!=0) return;
            var previous = (int[])board.Clone();
            int previousTurn = tableTurn, moves = tableMoves;
            RememberMove(() =>
            {
                board = previous;
                tableTurn = previousTurn;
                tableMoves = moves;
                for (int i=0;i<board.Length;i++) SetGomokuStone(i,false);
                UpdateGomokuTurn();
            });
            DropStone(at);
        }

        private void UpdateGomokuTurn()
        {
            gomokuPlayer.color = tableTurn==1 ? DotRed : DotYellow;
            bool thinking = GomokuBotTurn && gomokuFinishAt<0;
            gomokuThinking.gameObject.SetActive(thinking);
            undoButton.interactable = !thinking && gomokuFinishAt<0 && undoHistory.Count>0;
            if (thinking) gomokuBotAt = gameplayTime + .65f + .33f*level.difficulty + (float)random.NextDouble()*.36f;
        }

        private void TickGomoku()
        {
            if (gomokuFinishAt>=0)
            {
                float remaining = gomokuFinishAt-gameplayTime;
                if (gomokuWinner!=0)
                    gomokuStrike.localScale = new Vector3(Mathf.Clamp01((.54f-remaining)/.32f),1,1);
                if (remaining<=0) Finish(GomokuOutcome(),score>0);
                return;
            }
            if (!GomokuBotTurn) return;
            gomokuSpinner.localRotation = Quaternion.Euler(0,0,-gameplayTime*340);
            if (gameplayTime>=gomokuBotAt) DropStone(ChooseGomokuMove());
        }

        private void DropStone(int at)
        {
            if (ended || gomokuFinishAt>=0 || board[at]!=0) return;
            board[at] = tableTurn;
            tableMoves++;
            SetGomokuStone(at,true);
            PlayGameSound("pop",.5f);
            foreach (var (dx,dy) in Lines)
            {
                int first=at, last=at;
                int count = 1 + CountStones(ref first,-dx,-dy) + CountStones(ref last,dx,dy);
                if (count<5) continue;
                gomokuWinner=tableTurn;
                ShowGomokuStrike(first,last);
                break;
            }
            if (gomokuWinner!=0 || tableMoves==board.Length)
            {
                score = gomokuWinner!=0 && (TableLocal || gomokuWinner==TableHuman) ? 1 : 0;
                gamePauseButton.interactable=false;
                gomokuFinishAt=gameplayTime+.78f;
            }
            else tableTurn=3-tableTurn;
            UpdateGomokuTurn();
        }

        private int CountStones(ref int end,int dx,int dy)
        {
            int count=0;
            while (true)
            {
                int next=Neighbor(end,gomokuSize,gomokuSize,dx,dy);
                if (next<0 || board[next]!=tableTurn) return count;
                end=next;
                count++;
            }
        }

        private string GomokuOutcome() => gomokuWinner==0 ? "Draw" : score>0 ? "Victory" : "Defeat";

        private int ChooseGomokuMove()
        {
            if (tableMoves==0) return random.Next(board.Length);
            int best=-1, bestValue=int.MinValue, ties=0;
            for (int i=0;i<board.Length;i++)
            {
                if (board[i]!=0) continue;
                int attack=GomokuPotential(i,tableTurn);
                if (attack>=1000000) return i;
                int defend=GomokuPotential(i,TableHuman);
                int value;
                if (defend>=1000000) value=500000+attack;
                else if (level.difficulty==0) value=attack+defend/3+random.Next(90);
                else if (level.difficulty==1) value=attack+defend*3/4;
                else value=attack+defend+Math.Max(attack,defend)/2;
                if (value<bestValue) continue;
                if (value>bestValue) { bestValue=value; ties=0; }
                if (random.Next(++ties)==0) best=i;
            }
            return best;
        }

        // Evaluate every five-cell window through the proposed move, including
        // gaps. Two different winning endpoints are harder to stop than one.
        private int GomokuPotential(int at,int side)
        {
            int total=0, forcingLines=0;
            foreach (var (dx,dy) in Lines)
            {
                int threes=0, fours=0, lastGap=-1, strongest=0;
                for (int start=-4;start<=0;start++)
                {
                    int x=at%gomokuSize+start*dx, y=at/gomokuSize+start*dy;
                    if (x<0 || y<0 || x+4*dx>=gomokuSize || y>=gomokuSize || y+4*dy<0 || y+4*dy>=gomokuSize) continue;
                    int marks=1,gap=-1;
                    for (int k=0;k<5;k++)
                    {
                        int cell=(y+k*dy)*gomokuSize+x+k*dx;
                        if (cell==at) continue;
                        if (board[cell]==0) gap=cell;
                        else if (board[cell]==side) marks++;
                        else { marks=0; break; }
                    }
                    if (marks==5) return 1000000;
                    if (marks==4 && gap!=lastGap) { fours++; lastGap=gap; }
                    if (marks==3) threes++;
                    strongest=Math.Max(strongest,marks);
                }
                if (fours>0 || threes>=2) forcingLines++;
                total+=fours>=2 ? 30000 : fours==1 ? 5000 : threes>=2 ? 800 : threes==1 ? 170 : strongest==2 ? 36 : 0;
            }
            if (level.difficulty==2 && forcingLines>=2) total+=4500;
            return total;
        }
    }
}
