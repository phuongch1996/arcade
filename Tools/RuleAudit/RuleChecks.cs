#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using SimPhase=UnityEditor.DeviceSimulation.TouchPhase;
namespace PocketArcade {
public sealed partial class Arcade {
 private void TapPlayfield(float x) {
    var pointer = new PointerEventData(EventSystem.current) {
        pointerId=1, position=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,
            actionField.TransformPoint(new Vector3(x,current==Game.FruitMerge ? -350 : 0,0)))
    };
    ExecuteEvents.Execute(playInput.gameObject,pointer,ExecuteEvents.pointerDownHandler);
    ExecuteEvents.Execute(playInput.gameObject,pointer,ExecuteEvents.pointerUpHandler);
 }
 private void CheckSimulatorBurst(Game game) {
    BeginLevel(game,0,719);
    FitPageSafeArea();
    LayoutRebuilder.ForceRebuildLayoutImmediate(page);
    FitGameBody();
    Canvas.ForceUpdateCanvases();
    var area=(RectTransform)playInput.transform;
    var mid=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,area.TransformPoint(area.rect.center));
    for(int i=0;i<5;i++){
        playInput.ReceiveSimulator(0,SimPhase.Began,mid);
        playInput.ReceiveSimulator(0,SimPhase.Ended,mid);
    }
    // Legacy input may only forward three of the same five events.
    for(int i=0;i<3;i++)TapPlayfield(0);
    int count=game==Game.Coreball ? movingPins.Count : fruits.Count;
    if(count!=5)throw new Exception(game+" expected 5 simulator taps, got "+count);
 }
 public bool CheckRules(Game game) {
    StartGame(game);
    BeginLevel(game,0,719);
    Canvas.ForceUpdateCanvases();
    switch(game) {
    case Game.Game2048:
        Array.Clear(board,0,16);
        for(int i=0;i<4;i++)board[i]=2;
        Draw2048();Move2048(-1,0);
        return board[0]==4 && board[1]==4 && score==8;
    case Game.Arrows:
        while(score<arrowPaths.Count){
            int id=arrowPaths.FindIndex(p=>board[p.Cells[0]]!=0 && ArrowOpen(p.Cells[0],p.Direction,board[p.Cells[0]]));
            if(id<0)return false;
            int prev=score; ReleaseArrow(id+1); if(score==prev)return false;
        }
        return board.All(n=>n==0);
    case Game.Balloon:
        FireBalloonArrow(); AdvanceBalloon(.02f);
        return balloonFired && level.count==200 && level.goal==140;
    case Game.Rhythm:
        BeginRhythm(0); int easy=beatNotes.Count; BeginRhythm(2);
        return easy>0 && beatNotes.Count>easy;
    case Game.Bounce: ChargeBounce();LaunchBounce();return bounceAirborne && !bounceHeld;
    case Game.BubbleShooter:
        for(int i=0;i<5;i++) TapPlayfield(45*i);
        return bubbleShots.Count==5 && bubbleShots[0].velocity.y>0 && bubbleShots[1].velocity.x>0;
    case Game.Coreball:
        for(int i=0;i<5;i++) TapPlayfield(0);
        if(movingPins.Count!=5 || movingPins.Select(p=>p.root.anchoredPosition.y).Distinct().Count()!=5) return false;
        CheckSimulatorBurst(game);
        BeginLevel(game,0,719);
        // No frame or timer advances between presses.
        for(int i=1;i<=16;i++){
            FirePin();
            if(movingPins.Count!=i || score!=0 || pinImpactTime>=0) return false;
        }
        AdvancePin(PinFlight);
        if(score!=1 || pinImpactTime<0 || ended || movingPins.Count!=14 || !movingPins.Peek().root.gameObject.activeSelf) return false;
        BeginLevel(game,0,719);
        FirePin();
        AdvancePin(.02f);
        FirePin();
        AdvancePin(.01f);
        if(score!=0 || movingPins.Count!=2 || pinImpactTime>=0) return false;
        var shots=movingPins.ToArray();
        if(shots[1].elapsed<=0 || shots[1].root.anchoredPosition.y>=shots[0].root.anchoredPosition.y) return false;
        AdvancePin(PinFlight-.02f);
        if(score!=1 || movingPins.Count!=1) return false;
        AdvancePin(.02f);
        if(ended || pinImpactTime<0 || shotTip==struckTip) return false;
        AdvancePin(PinImpactDuration);
        return ended && score==1;
    case Game.Dino: JumpDino();return desertVelocity!=0;
    case Game.DotsAndBoxes:
        TakeEdge(1);TakeEdge(dotSize);TakeEdge(dotSize+2);int turn=tableTurn;TakeEdge(2*dotSize+1);
        return dotScores[turn]==1 && tableTurn==turn;
    case Game.FallDown:
        for(int frame=0;frame<119;frame++) AdvanceWell(1f/60,0);
        if(score!=2 || !wellLedges[0].visited || wellSupport==null || WellSpeed<=100)return false;
        float startX=wellX;
        AdvanceWell(.1f,1);
        return score==3 && Mathf.Abs(wellX-startX-40)<.01f;
    case Game.FreeCell:
        if(score!=500 || cardColumns.Sum(c=>c.Count)!=52 || FreeCapacity(1)!=5) return false;
        if(!SelectFreeCard(0,cardColumns[0].Count-1) || !MoveFreeCards(8)) return false;
        if(score!=499 || FreeCapacity(1)!=4 || freeCells[0]<0 || cardColumns[0].Count!=6) return false;
        undoHistory.Last()();
        return score==498 && freeCells[0]<0 && cardColumns[0].Count==7;
    case Game.FruitMerge:
        for(int i=0;i<5;i++) TapPlayfield(80*(i-2));
        if(fruits.Count!=5) return false;
        for(int i=0;i<5;i++) if(Mathf.Abs(fruits[i].Position.x-80*(i-2))>.1f) return false;
        CheckSimulatorBurst(game);
        BeginLevel(game,0,719);
        fruitNext=fruitQueued=4;
        DropFruit(0);
        for(int f=0;f<90;f++)AdvanceOrchard(1f/60);
        DropFruit(0);
        for(int f=0;f<90;f++)AdvanceOrchard(1f/60);
        return fruits.Count==1 && fruits[0].Kind==5 && score==21 && !ended;
    case Game.Gomoku:
        for(int difficulty=0;difficulty<3;difficulty++){
            BeginLevel(game,difficulty,719);
            foreach(int i in new[]{0,1,3,4}){ tableTurn=1; DropStone(i); }
            if(ChooseGomokuMove()!=2) return false;
            foreach(int i in new[]{13,14,15,16}){ tableTurn=2; DropStone(i); }
            tableTurn=2;
            if(ChooseGomokuMove()!=17) return false;
        }
        var twoPlayers=level.Copy();
        twoPlayers.local=true;
        PlayConfiguredLevel(game,0,719,twoPlayers);
        for(int i=0;i<5;i++){
            PlaceStone(i);
            if(i<4)PlaceStone(i+gomokuSize);
        }
        if(ended || gomokuWinner!=1 || tableMoves!=9 || !gomokuStrike.gameObject.activeSelf)return false;
        gameplayTime+=1;
        TickGomoku();
        return ended && score==1;
    case Game.Headcount:
        BeginLevel(game,2,719);
        if(headWave.Count!=7 || headOpen)return false;
        for(int i=0;i<headWave.Count;i++)headWave[i].alien=i==0;
        AdvanceHeadcount(20);
        if(!headOpen || headAnswer!=6 || headRoom.Count!=7)return false;
        PressHeadKey(6);PressHeadKey(11);
        if(score!=7 || headOpen || headWave.Count(v=>v.path!=HeadPath.Exit)!=8)return false;
        AdvanceHeadcount(30);
        AnswerHeadcount(headAnswer+1);
        return ended && GoldReward(false)==1;
    case Game.Horse:
        AdvanceHoofbeat(5);
        if(ended||horseRunning||score!=0)return false;
        FitGameBody();
        Canvas.ForceUpdateCanvases();
        horseNext=horsePrompt;
        int firstPad=horsePrompt;
        for(int i=0;i<5;i++){
            var padRect=horseFaces[horsePrompt].rectTransform;
            var pos=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,padRect.TransformPoint(padRect.rect.center));
            playInput.ReceiveSimulator(0,SimPhase.Began,pos);
            playInput.ReceiveSimulator(0,SimPhase.Ended,pos);
            if(i==0 && horsePrompt!=firstPad)return false;
        }
        if(score!=5||!horseRunning||horseLimit>=level.speed)return false;
        PlayHoofbeat((horsePrompt+1)%4);
        return ended && score==5;
    case Game.Klondike:
        for (int mode=0;mode<3;mode++) {
            BeginLevel(game,mode,719);
            if (score!=500 || cardStock.Count!=24 || cardColumns.Sum(c=>c.Count)!=28 ||
                cardColumns.Any(c=>c.Count(v=>v.Up)!=1 || !c.Last().Up)) return false;
            int[] original=cardStock.ToArray();
            int turns=24/(mode+1);
            for (int draw=0;draw<turns;draw++) DrawStock();
            if (cardStock.Count!=0 || score!=500-turns || !cardWaste.SequenceEqual(original.Reverse())) return false;
            DrawStock();
            if (!cardStock.SequenceEqual(original) || cardWaste.Count!=0 || ReadKlondikeRound()==null) return false;
            undoHistory.Last()();
            if (score!=498-turns || cardStock.Count!=0 || cardWaste.Count!=24) return false;
        }
        return true;
    case Game.Klotski:int near=Adjacent(Array.IndexOf(board,0),level.columns,level.rows).First();SlideNumber(near);return board[near]==0 && puzzleMoves==1;
    case Game.LiquidSort:
        var move=(from a in Enumerable.Range(0,tubes.Length) from b in Enumerable.Range(0,tubes.Length)
             where a!=b && tubes[a].Count>0 && tubes[b].Count<tubeCapacity &&
                (tubes[b].Count==0 || tubes[b][^1]==tubes[a][^1]) select (a,b)).First();
        int src=move.a,dst=move.b,prior=tubes[dst].Count;
        int sum=tubes.Sum(t=>t.Count); TapTube(src); TapTube(dst);return tubes[dst].Count>prior && tubes.Sum(t=>t.Count)==sum;
    case Game.Ludo:
        for(int roll=1;roll<=6;roll++){ludoRoll=roll;if(CanLudoMove(ludoSeats[0],0)!=((level.startDice & (1<<(roll-1)))!=0))return false;}return true;
    case Game.MemoryCard:
        FlipMemoryCard(0);FlipMemoryCard(Array.IndexOf(memoryDeck,memoryDeck[0],1));return score==1 && memoryMatched[0];
    case Game.MemoryKey:NextKeySequence();memoryReady=true;RecallKey(keyPattern[0]);return memoryNext==1;
    case Game.Minesweeper:TapMine(0);return opened[0] && NearbyMines(0)==0 && mined.Count(x=>x)==mineCount;
    case Game.Pong:SetPongPaddle(false,-5);return pongPlayer==1 && level.goal==5;
    case Game.Quick100:
        foreach(int n in new[]{10,20,100,200,400}){
            Clear(body);level.goal=n;StartQuick100();
            if(quickTiles.Length!=n)return false;
            TapQuick(1);if(quickExpected!=1)return false;
            for(int i=0;i<n-1;i++)TapQuick(i);
            if(quickExpected!=n)return false;
        }
        TapQuick(399);return ended;
    case Game.Schulte:
        var buttons=body.GetComponentsInChildren<Button>();foreach(int n in Enumerable.Range(1,scanValues.Length))buttons.First(b=>b.name==n.ToString()).onClick.Invoke();return ended;
    case Game.SlidingPuzzle:
        if(orbSeconds!=30)return false;
        ResolveOrbs(); if(orbSeconds!=27 || score!=0)return false;
        enemyKind=4;
        board=new[]{6,4,1,5,4,1,3,4,2,3,2,6,4,3,2,3,6,4,1,3,2,2,4,5,6,5,3,3,6,5};
        int combos=0;int damage=ClearOrbLines(ref combos,out int boosts);
        if(damage!=3 || combos!=1 || boosts!=0)return false;
        for(int i=0;i<30;i++)board[i]=1+(i+i/6)%5;
        for(int i=0;i<6;i++)board[i]=1;
        board[0]=11;enemyKind=2;combos=0;
        return ClearOrbLines(ref combos,out boosts)==16 && boosts==1 && combos==1;
    case Game.Snake:
        snakeFood=Neighbor(snake[0],retroWidth,retroHeight,snakeNext.x,snakeNext.y);int len=snake.Count;AdvanceSnake();return score==1 && snake.Count==len+1;
    case Game.Spider:DrawStock();return cardStock.Count==40 && cardColumns.Sum(c=>c.Count)==64;
    case Game.SpinAround:
        for(int i=0;i<5;i++){wheelAngle=spinTarget;TapPlayfield(0);}
        return score==25 && spinHits==5;
    case Game.StepUp:
        FitPageSafeArea();
        LayoutRebuilder.ForceRebuildLayoutImmediate(page);
        FitGameBody();
        Canvas.ForceUpdateCanvases();
        for(int i=0;i<5;i++){
            TapPlayfield(stairs[0]*90);
            if(score!=i+1)throw new Exception("Stair tap "+i+" score "+score+" ended "+ended+" rect "+actionField.rect);
        }
        return score==5 && !ended;
    case Game.Storage:
        for(int layer=0;layer<2;layer++){
            for(int i=0;i<shelfCount-1;i++){
                int odd=shelfFront[i].FindIndex(x=>shelfFront[i].Count(v=>v==x)==1);
                TapShelf(i*3+odd);TapShelf(i==0?(shelfCount-1)*3:3*((i+1)%(shelfCount-1))+2);
            }
            TapShelf((shelfCount-1)*3);TapShelf(5);
        }
        return ended && shelfSets==4 && score==30;
    case Game.Sudoku:
        if(CountSudokuSolutions((int[])board.Clone())!=1)return false;
        for(int i=0;i<81;i++)if(!fixedCells[i]){selectedCell=i;EnterGridNumber(solution[i]);}return ended;
    case Game.Switch:UseLamp(0);bool lit=lampOn[0];UseLamp(0);return lit && !lampOn[0];
    case Game.Tetris:DropTetris();return score==0 && board.Count(x=>x!=0)==4;
    case Game.TicTacToe:MakeTicMove(0);return board[0]!=0;
    case Game.TowerStack:towerMovingX=towerCenter;TapPlayfield(0);if(score!=2)return false;towerMovingX=towerCenter;TapPlayfield(0);return score==6 && towerCombo==2 && towerWidth==229;
    case Game.Zuma:var mar=trailMarbles[0];trailShot=mar.Color;trailMarbles[1].Color=mar.Color;ShootTrail(mar);return score>=3;
    default:return false;
    }
 }
}
}
#endif
