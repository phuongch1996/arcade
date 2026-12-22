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
 private void CheckBoardResume(Game game) {
    int points=score;
    string state=captureBoard();
    Home();
    ChooseLevel(game);
    var resume=page.GetComponentsInChildren<Button>().First(b=>b.name=="Continue");
    if(!resume.interactable) throw new Exception("Missing Continue for "+game);
    resume.onClick.Invoke();
    if(level==null || score!=points || captureBoard()==null || captureBoard()!=state)
        throw new Exception("Resume mismatch for "+game);
 }
 private void DragBoard(Vector2 start,Vector2 finish) {
    Canvas.ForceUpdateCanvases();
    FitPageSafeArea(); LayoutRebuilder.ForceRebuildLayoutImmediate(page); FitGameBody();
    Vector2 ScreenPoint(Vector2 p)=>RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,actionField.TransformPoint(p));
    var pointer=new PointerEventData(EventSystem.current) {pointerId=1,position=ScreenPoint(start)};
    ExecuteEvents.Execute(playInput.gameObject,pointer,ExecuteEvents.pointerDownHandler);
    pointer.position=ScreenPoint(finish);
    ExecuteEvents.Execute(playInput.gameObject,pointer,ExecuteEvents.dragHandler);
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
 // Replay the observed drops (bottom to top per column), then the next enemy.
 private sealed class OrbReplay : System.Random {
    private readonly int[] values = {2,3,1,4,2,3,4,5,1,2,4,2,4,4,2,1};
    private int index;
    public override int Next(int min,int max) {
        int result=values[index++];
        if(result<min || result>=max)throw new Exception("Unexpected orb draw");
        return result;
    }
 }
 private bool CheckElementClash(){
    if(orbSeconds!=30)return false;
    ResolveOrbs(); if(orbSeconds!=27 || score!=0)return false;
    enemyKind=4;
    board=new[]{6,4,1,5,4,1,3,4,2,3,2,6,4,3,2,3,6,4,1,3,2,2,4,5,6,5,3,3,6,5};
    int combos=0;int damage=ClearOrbLines(ref combos,out int boosts);
    if(damage!=3 || combos!=1 || boosts!=0)return false;
    for(int i=0;i<30;i++)board[i]=1+(i+i/6)%5;
    for(int i=0;i<6;i++)board[i]=1;
    board[0]=11;enemyKind=2;combos=0;
    if(ClearOrbLines(ref combos,out boosts)!=16 || boosts!=1 || combos!=1)return false;

    void BeginReplay(){
        orbResume=new OrbSave {cells="641154453341264146143625212165".Select(ch=>ch-'0').ToArray(),
            health=31,kind=1,wave=1,seconds=18.9f,points=69};
        BeginLevel(Game.SlidingPuzzle,0,719);
        FitPageSafeArea();
        LayoutRebuilder.ForceRebuildLayoutImmediate(page);
        FitGameBody();
        Canvas.ForceUpdateCanvases();
    }
    void Sim(SimPhase phase,int cell,int id=0){
        var p=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,orbGrid.TransformPoint(OrbPoint(cell)));
        playInput.ReceiveSimulator(id,phase,p);
    }
    bool Settled(){
        for(int n=0;n<240 && orbPhase!=OrbPhase.Idle;n++)AdvanceOrbs(1f/60);
        return orbPhase==OrbPhase.Idle && orbTiles.Select((v,i)=>v.symbol.sprite==OrbSymbol(board[i]%10)
            && (v.root.anchoredPosition-OrbPoint(i)).magnitude<.1f).All(v=>v);
    }
    void FourGroups(bool continuous){
        Sim(SimPhase.Began,20);
        int last=20;
        foreach(int at in new[]{15,10,4,11,17,10}){
            if(continuous){
                for(int f=1;f<=6;f++){
                    var local=Vector2.Lerp(OrbPoint(last),OrbPoint(at),f/6f);
                    var p=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,orbGrid.TransformPoint(local));
                    playInput.ReceiveSimulator(0,SimPhase.Moved,p);
                    AdvanceOrbs(.1f/6);
                }
            }
            else {Sim(SimPhase.Moved,at); AdvanceOrbs(.1f);}
            last=at;
        }
        Sim(SimPhase.Ended,10);
    }
    BeginReplay();
    Sim(SimPhase.Began,20);AdvanceOrbs(.5f);Sim(SimPhase.Began,9,1);
    Sim(SimPhase.Moved,1,1);Sim(SimPhase.Ended,1,1);
    if(orbHeld!=20)return false;
    Sim(SimPhase.Ended,20);
    if(!Mathf.Approximately(orbSeconds,18.4f) || orbPhase!=OrbPhase.Idle)return false;
    random=new OrbReplay();
    FourGroups(true);
    var saved=ReadOrbRound();
    if(score!=129 || enemyWave!=2 || enemyKind!=5 || enemyHealth!=200 ||
        Mathf.Abs(orbSeconds-17.8f)>.0001f || saved==null || saved.points!=129 ||
        string.Join("",saved.cells)!="641312453254262442141624212166" || !Settled())return false;
    Sim(SimPhase.Began,21); AdvanceOrbs(.34f); Sim(SimPhase.Ended,27);
    if(score!=132 || enemyHealth!=197 || !Mathf.Approximately(orbSeconds,16.66f) || !Settled())return false;
    Sim(SimPhase.Began,0);Sim(SimPhase.Moved,4);Sim(SimPhase.Ended,0);
    if(!Mathf.Approximately(orbSeconds,13.66f) || !Settled())return false;
    // The same four initial groups plus one natural cascade.
    BeginReplay();FourGroups(false);
    if(score!=159 || !Settled())return false;
    orbSeconds=.1f; Sim(SimPhase.Began,0);AdvanceOrbs(.2f);
    return Settled() && ended && !PlayerPrefs.HasKey(OrbSaveKey);
 }
 private bool CheckSnake(){
    void Begin(int index){
        BeginLevel(Game.Snake,index,719);
        FitPageSafeArea();
        LayoutRebuilder.ForceRebuildLayoutImmediate(page);
        FitGameBody();
        Canvas.ForceUpdateCanvases();
    }
    void Swipe(int id,int x,int y,bool sendMove=true) {
        var area=(RectTransform)playInput.transform;
        var pos=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,area.TransformPoint(area.rect.center));
        playInput.ReceiveSimulator(id,SimPhase.Began,pos);
        var end=pos+new Vector2(x,-y)*80*canvas.scaleFactor;
        if(sendMove)playInput.ReceiveSimulator(id,SimPhase.Moved,end);
        playInput.ReceiveSimulator(id,SimPhase.Ended,end);
    }
    // Measured cell intervals on the TapTap emulator, expressed in seconds.
    float[] speeds={19f/60,14f/60,10f/60};
    int head=13*17+8;
    for(int k=0;k<speeds.Length;k++){
        Begin(k);
        if(level.columns!=17 || level.rows!=27 || snake.Count!=5 || snake[0]!=head ||
            snake.Contains(snakeFood) || !Mathf.Approximately(speeds[k],level.speed))return false;
        snakeFood=head+1;
        TickSnake(SnakeIntro+level.speed-.002f);
        if(snake[0]!=head)return false;
        TickSnake(.003f);
        if(score!=1 || snake.Count!=6 || snake.Contains(snakeFood) ||
           snakeBiteCell!=head || snakeBite<=0)return false;
        snakeFood=0;
        TickSnake(level.speed*2);
        if(snake[0]!=head+3 || snakeBite!=0)return false;
        ToggleGamePause();Swipe(1,0,1);TickSnake(2);
        if(snake[0]!=head+3)return false;
        ToggleGamePause();
        Swipe(1,-1,0);Swipe(1,1,0);
        if(snake[0]!=head+3)return false;
        Swipe(1,0,-1);Swipe(1,-1,0,false);
        if(snake[0]!=head+2-17 || snake[1]!=head+3-17)return false;
        Swipe(1,0,1);
        if(snakePhase!=SnakePhase.Hit || ended || gamePauseButton.interactable)return false;
        TickSnake(.14f);
        if(ended)return false;
        TickSnake(.4f);
        if(!ended || score!=1)return false;
    }
    Begin(1);snakeFood=0;
    TickSnake(SnakeIntro+level.speed*8+.01f);
    if(snake[0]!=head+8 || ended)return false;
    TickSnake(level.speed);
    if(snakePhase!=SnakePhase.Hit || ended)return false;
    TickSnake(.30f);
    if(ended)return false;
    TickSnake(.05f);
    if(!ended)return false;
    // A move into the vacating tail must not count as a body collision.
    Begin(1);TickSnake(SnakeIntro);
    snake.Clear();snake.AddRange(new[]{head,head+17,head+18,head+1});
    snakeFood=0;AdvanceSnake();
    return snakePhase==SnakePhase.Playing && snake.Count==4 && snake[0]==head+1;
 }
 private bool CheckSpider(){
    void StartTable(int mode){
        BeginLevel(Game.Spider,mode,719);
        FitPageSafeArea();LayoutRebuilder.ForceRebuildLayoutImmediate(page);
        FitGameBody();Canvas.ForceUpdateCanvases();
        AdvanceSpider(1);
    }
    for(int k=0;k<3;k++){
        StartTable(k);
        var all=cardColumns.SelectMany(c=>c.Select(x=>x.Value)).Concat(cardStock).ToArray();
        if(score!=500 || cardStock.Count!=50 || cardColumns.Length!=10 ||
            !all.OrderBy(n=>n).SequenceEqual(Enumerable.Range(0,104)) ||
            all.Select(SpiderSuit).Distinct().Count()!=(1<<k))return false;
        for(int col=0;col<10;col++){
            var c=cardColumns[col];
            if(c.Count!=(col<4 ? 6 : 5) || !c.Last().Up || c.Count(v=>v.Up)!=1)return false;
            int top=c.Last().Value;
            if(spiderViews[top].symbol.sprite!=SpiderSprite(SpiderSuit(top)*13+Rank(top)-1) ||
                spiderViews[c[0].Value].symbol.sprite!=SpiderSprite(52+freeSkin))return false;
        }
        ToggleGamePause();double pausedAt=freeTime;AdvanceSpider(1);DrawStock();
        if(freeTime!=pausedAt || cardStock.Count!=50)return false;
        ToggleGamePause();
        DrawStock();AdvanceSpider(1);
        if(cardStock.Count!=40 || cardColumns.Sum(c=>c.Count)!=64 || score!=500)return false;
        foreach(var column in cardColumns){
            int prev=column.Count-2;
            bool blocked=!IsCardRun(column,prev);
            if((spiderViews[column[prev].Value].symbol.color.r<1)!=blocked)return false;
        }
        var saved=ReadSpiderRound();
        if(saved==null || saved.difficulty!=k || saved.points!=500)return false;
        spiderResume=saved;
        BeginLevel(Game.Spider,k,883);
        var after=CaptureSpider();
        if(!saved.cards.SequenceEqual(after.cards) || !saved.stock.SequenceEqual(after.stock) ||
            !saved.sizes.SequenceEqual(after.sizes) || freeTime!=saved.seconds)return false;
    }
    StartTable(1);
    var from=cardColumns[0];var to=cardColumns[1];
    from.Clear();to.Clear();
    from.Add(new PlayingCard(8,true));from.Add(new PlayingCard(20,true));
    to.Add(new PlayingCard(22,true));
    (cardSource,cardPile,cardAt)=(Pile.Column,0,0);
    if(CanSpiderMove(1))return false; // Mixed suits cannot travel together.
    from[1]=new PlayingCard(7,true);
    if(!CanSpiderMove(1))return false; // Same-suit 9-8 can land on either 10.
    to.Clear();
    if(!CanSpiderMove(1))return false;
    DrawStock();if(cardStock.Count!=50)return false;
    StartTable(0);
    foreach(var col in cardColumns)col.Clear();
    cardStock.Clear();
    // Each of the eight Aces closes a separate K-2 pile, revealing the next Ace.
    for(int pack=0;pack<8;pack++){
        for(int n=12;n>=1;n--)cardColumns[pack].Add(new PlayingCard(pack*13+n,true));
        cardColumns[9].Insert(0,new PlayingCard(pack*13,pack==0));
    }
    score=477;RenderSpider(SpiderMotion.Still);
    for(int i=0;i<8;i++){
        (cardSource,cardPile,cardAt)=(Pile.Column,9,cardColumns[9].Count-1);
        if(!MoveSpider(i) || SpiderRuns!=i+1 || score!=477+100*(i+1) || ended ||
            undoHistory.Count!=0 || undoButton.interactable)return false;
        AdvanceSpider(.3f);
        if(ended || spiderMotion!=SpiderMotion.Collect)return false;
        AdvanceSpider(.8f);
        if(i<7 && (ended || !cardColumns[9].Last().Up || ReadSpiderRound()?.cleared.Length!=(i+1)*13))return false;
    }
    if(!ended || score!=1277 || PlayerPrefs.HasKey(SpiderSaveKey))return false;
    StartTable(2);
    cardStock.Clear();
    var immobile=Enumerable.Range(0,10).Select(i=>i<8 ? i*13 : (i-8)*13+12).ToArray();
    var others=new System.Collections.Generic.Queue<int>(Enumerable.Range(0,104).Except(immobile));
    for(int i=0;i<10;i++){
        cardColumns[i].Clear();
        int hidden=i<4 ? 5 : 4;
        for(int j=0;j<hidden+5;j++)cardColumns[i].Add(new PlayingCard(others.Dequeue(),j>=hidden));
        cardColumns[i].Add(new PlayingCard(immobile[i],true));
    }
    RenderSpider(SpiderMotion.Still);
    CheckSpiderEnd();
    return ended && !PlayerPrefs.HasKey(SpiderSaveKey);
 }
 // Run with -checkAudio in a disposable Play Mode project with audio enabled.
 public void CheckAudio() {
    bool sound=SoundOn, music=MusicOn;
    try { CheckAudioEvents(); }
    finally { SetSound(sound); SetMusic(music); }
 }

 private void CheckAudioEvents() {
    void Check(bool pass,string why) { if (!pass) throw new Exception(why); }
    Home();
    SetSound(true);
    SetMusic(true);
    var clips = new [] { "bgm","click","card","crunch","fill","pop","shatter","slide_down","slide_up","won","lost","tied","metronome" }
        .Select(name => "Shared/" + name).Concat(HorseNotes.Select(n => "Horse/" + n)).Concat(KeyNotes.Select(n => "Memory/" + n)).ToList();
    foreach (var key in clips) {
        var clip = LoadGameAudio(key);
        Check(clip != null && clip.length > 0, "Missing clip "+key);
        if (clip.loadType == AudioClipLoadType.DecompressOnLoad) {
            var pcm = new float[clip.samples*clip.channels];
            Check(clip.GetData(pcm, 0) && pcm.Any(sample => Math.Abs(sample) > .001f), "Silent clip "+key);
        }
    }
    foreach (var track in levelBook.rhythmTracks)
        Check(LoadGameAudio("Tracks/"+track.audio) != null, "Song missing "+track.audio);
    Debug.Log($"SFXTEST Loaded {clips.Count} active APK clips and 7 replacement songs");
    AudioSource Last(int back=1) => effectVoices[(nextVoice + effectVoices.Length - back) % effectVoices.Length];
    void Sound(string id, float pitch=1, int back=1) {
        var v=Last(back);
        Check(v!=null && v.clip!=null && v.clip.name==id && Mathf.Abs(v.pitch-pitch)<.001f,
            $"{current} expected {id}@{pitch} got {v?.clip?.name}@{v?.pitch}");
    }
    void Begin(Game g) {
        BeginLevel(g,0,719);
        Canvas.ForceUpdateCanvases();
        Check(targetMusicDb==(g==Game.Rhythm?-80:g==Game.MemoryKey?-50:g==Game.Bounce?-20:-10),"Wrong mix "+g);
    }
    Check(menuAudio.loop && !menuAudio.mute && menuAudio.clip.name=="bgm","Music at home");
    PlayGameSound("pop",.6f,.75f);
    var first=Last();
    PlayGameSound("pop",.6f,1.3f);
    Sound("pop",1.3f); Sound("pop",.75f,2);
    Check(first!=Last() && first.isPlaying && Last().isPlaying,"Polyphony");
    PlayGameSound("pop", pitch: 5f);
    Check(Last().clip.frequency * Last().pitch == first.clip.frequency * 5, "High combo pitch");
    SetSound(false);
    int before=nextVoice;
    PlayGameSound("click");
    Check(nextVoice==before && effectVoices.All(v=>v==null || !v.isPlaying) && !menuAudio.mute,"SFX toggle");
    SetSound(true);
    SetMusic(false);
    PlayGameSound("click");
    Sound("click"); Check(menuAudio.mute && Last().isPlaying,"Mute music only");
    SetMusic(true);
    Debug.Log("SFXTEST Concurrent pitch and sound/music switches passed");
    Begin(Game.BubbleShooter);
    before=nextVoice;
    FireBubble(new Vector2(295,-280));
    Check(nextVoice==before,"unwanted shot sound");
    bubbleShots[0].position=new Vector2(294,-300);
    AdvanceBubbleShots(.015f);
    Sound("pop",1.3f);
    ClearBubbleShots();
    Array.Clear(board,0,board.Length);
    bubbleParity=0;
    board[0]=board[1]=1;
    board[BubbleW]=2;
    board[7]=3;
    LandBubble(new BubbleShot { position=BubblePoint(2), color=1 });
    Sound("pop",.75f,3); Sound("pop",1.04f,2); Sound("slide_down",1.2f);
    PushBubbleRow();
    Sound("slide_down",.7f);
    Begin(Game.Balloon);
    AdvanceBalloon(54f/level.speed);
    Sound("slide_down",.8f);
    Begin(Game.Balloon);
    FireBalloonArrow();
    for (int n=0;n<120 && score<5;n++) AdvanceBalloon(.016f);
    Check(score>0 && Last().clip.name=="pop" && Last().pitch>=.6f && Last().pitch<.96f,"Balloon progressive pitch");
    Debug.Log("SFXTEST Bubble rebound/attach/pop/drop/row and Balloon deadline/pop passed");
    Begin(Game.Bounce);
    ChargeBounce(); LaunchBounce(); Sound("pop");
    Begin(Game.Coreball);
    before=nextVoice;
    FirePin();
    Check(nextVoice==before,"early pin");
    AdvancePin(PinFlight);
    Sound("pop");
    score=level.goal-1; PlayRoundResult(false); Sound("lost");
    score=level.goal; PlayRoundResult(false); Sound("won");
    Begin(Game.TicTacToe);
    int[] draw = {1,2,1,1,2,2,2,1,0};
    Array.Copy(draw,board,draw.Length);
    turn=1;
    PlaceMark(8);
    AdvanceTic(1f);
    Sound("tied");
    Begin(Game.Minesweeper);
    ToggleMineFlag(0); Sound("slide_up");
    ToggleMineFlag(0); Sound("slide_down");
    TapMine(0); Sound("pop");
    Begin(Game.LiquidSort);
    var move=(from a in Enumerable.Range(0,tubes.Length) from b in Enumerable.Range(0,tubes.Length)
              where a!=b && CanPour(a,b) select (a,b)).First();
    TapTube(move.a); TapTube(move.b);
    AdvanceLiquid(.03f);
    Sound("fill");
    Begin(Game.Klotski);
    SlideNumber(Adjacent(Array.IndexOf(board,0),level.columns,level.rows).First());
    Sound("click");
    Begin(Game.MemoryCard);
    AdvancePairs(1.2f);
    FlipMemoryCard(0); Sound("card");
    int mismatch=Array.FindIndex(memoryDeck,x=>x!=memoryDeck[0]);
    FlipMemoryCard(mismatch); Sound("card");
    before=nextVoice;
    AdvancePairs(.6f); Sound("card"); Check(before!=nextVoice,"Missing flip back");
    Begin(Game.MemoryKey);
    BeginLevel(Game.MemoryKey,2,719);
    for(int i=0;i<pianoKeys.Length;i++){PressKey(i);Sound(KeyNotes[i]);}
    Begin(Game.Horse); PlayHoofbeat(horsePrompt); Sound("G4");
    Debug.Log("SFXTEST Pin timing and milestone, board moves, cards, piano and horse passed");
    Begin(Game.Rhythm);
    CalibrateBeat();
    Check(metronome.clip.name=="metronome" && metronome.loop && metronome.isPlaying,"Calibration");
    CloseGameOverlay();
    Check(!metronome.isPlaying,"Lingering beat");
    BeginRhythm(0);
    beatStart=AudioSettings.dspTime-(beatNotes[0].At-2.45);
    TickRhythm(); Sound("pop");
    SetMusic(false);
    Check(beatAudio.mute && !Last().mute,"Song switch");
    SetMusic(true);
    beatHits=beatTotal;
    beatStart=AudioSettings.dspTime-beatClip.length-1;
    TickRhythm(); Sound("won");
    Home();
    Check(!beatAudio.isPlaying && targetMusicDb==0 && menuAudio.isPlaying,"Return to Home");
    Debug.Log("SFXTEST Beat Blocks calibration, countdown, grade and return passed");
 }

 public bool CheckRules(Game game) {
    if(LoadArt("Pocket/Home/"+game)==null)throw new Exception("Missing Home artwork for "+game);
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
    case Game.MemoryCard:
        AdvancePairs(1.2f); FlipMemoryCard(0); FlipMemoryCard(Array.IndexOf(memoryDeck,memoryDeck[0],1));
        AdvancePairs(.6f); return score==100 && memoryMatched[0] && !pairTiles[0].rect.gameObject.activeSelf;
    case Game.MemoryKey:
        AdvanceKeys(1);
        for(int i=0;i<level.initial;i++) AdvanceKeys(level.seconds);
        RecallKey(keyPattern[0]);
        return score==1 && keyPosition==1;
    case Game.Minesweeper:
        ToggleMineFlag(0);
        TapMine(0);
        if(minesPlaced || flagCount!=1) return false;
        ToggleMineFlag(0);
        TapMine(0);
        return opened[0] && NearbyMines(0)==0 && mined.Count(x=>x)==mineCount && flagCount==0;
    case Game.Pong:
        SetPongPaddle(false,-5);
        if(pongPlayer!=PongHalf || level.goal!=5 || retroRunning) return false;
        ServePong();
        pongBall=new Vector2(pongWidth-1,PongHeight/2);
        pongVelocity=Vector2.right*600;
        AdvancePong(.05f);
        return !retroRunning && pongLeftPoints==1 && pongRightPoints==0 && pongBall.x==pongWidth/2;
    case Game.Quick100:
        foreach(int n in new[]{10,20,100,200,400}){
            var preset=levelSets[game][0].Copy();
            preset.goal=n;
            PlayConfiguredLevel(game,0,719,preset);
            TapQuick(0);
            if(quickExpected!=1)return false;
            AdvanceQuick(8);
            if(quickTiles.Length!=n || quickElapsed!=0 || quickTiles[0].GetSiblingIndex()!=n-1)return false;
            TapQuick(1);if(quickExpected!=1)return false;
            for(int i=0;i<n-1;i++)TapQuick(i);
            if(quickExpected!=n)return false;
        }
        AdvanceQuick(1.25f);
        TapQuick(399);
        AdvanceQuick(.5f);
        return ended && score==1250;
    case Game.Schulte:
        if(ScanScore(90,15,8.856f)!=152 || ScanScore(90,15,.795f)!=450 || ScanScore(60,15,56.91f)!=30) return false;
        foreach(int index in Enumerable.Range(0,levelSets[game].Length)){
            BeginLevel(game,index,719);
            int n=level.columns*level.columns;
            if(scanValues.Length!=n || scanValues.Distinct().Count()!=n) return false;
            int one=Array.IndexOf(scanValues,1);
            TapScan(Array.IndexOf(scanValues,2));
            if(scanNext!=1 || score!=0)return false;
            TapScan(one);TapScan(one);
            if(scanNext!=2 || score!=0)return false;
            gameplayTime=level.seconds;
            for(int value=2;value<=n;value++) TapScan(Array.IndexOf(scanValues,value));
            if(!ended || score!=(n-1)*10) return false;
        }
        return true;
    case Game.SlidingPuzzle:
        return CheckElementClash();
    case Game.Snake:
        return CheckSnake();
    case Game.Spider:
        return CheckSpider();
    case Game.SpinAround:
        for(int i=0;i<5;i++){wheelAngle=spinTarget;TapPlayfield(0);}
        if(score!=25 || spinHits!=5)return false;
        wheelAngle=spinTarget+12;TapSpin();
        if(score!=26)return false;
        wheelAngle=spinTarget+20;TapSpin();AdvanceSpin(.4f);
        return ended;
    case Game.StepUp:
        FitPageSafeArea(); LayoutRebuilder.ForceRebuildLayoutImmediate(page); FitGameBody();
        foreach(int step in stairs.Take(5).ToArray())TapPlayfield(step*90);
        AdvanceSteps(.7f);
        if(score!=5 || ended) return false;
        Climb(-stairs[0]);AdvanceSteps(.25f);
        if(ended)return false;
        AdvanceSteps(.4f);return ended;
    case Game.Storage:
        for(int art=0;art<16;art++)
            if(!LoadArt("Pieces/Animals/"+art))return false;
        for(int k=0;k<3;k++)
        {
            BeginLevel(game,k,719);
            if(shelfCount!=9+3*k || shelfFront.Count(x=>x<0)!=shelfCount) return false;
            if(shelfSlots.Length!=shelfCount*3 || shelfLabel.enabled || shelfChain.enabled)return false;
            for(int slot=0;slot<shelfSlots.Length;slot++)
                if(ShelfSlot(ShelfPosition(slot))!=slot)return false;
            int shelfSource=Array.FindIndex(shelfFront,v=>v>=0),destination=Array.FindIndex(shelfFront,3,v=>v<0);
            int animal=shelfFront[shelfSource];
            DragBoard(ShelfPosition(shelfSource),ShelfPosition(destination));
            if(shelfFront[shelfSource]!=-1 || shelfFront[destination]!=animal || shelfDrop.enabled)return false;
            int[] behind=shelfBack.Take(3).ToArray();
            shelfFront[0]=shelfFront[1]=shelfFront[4]=1;
            shelfFront[2]=-1;
            MoveShelf(4,2);
            if(score!=3 || !shelfFront.Take(3).SequenceEqual(behind))return false;
            shelfFront[0]=shelfFront[1]=shelfFront[4]=1;
            shelfFront[2]=-1;
            MoveShelf(4,2);
            if(score!=9 || shelfCombo!=2 || !shelfChain.enabled || shelfLabel.text!="×2")return false;
        }
        CheckBoardResume(game);
        if(!shelfLabel.enabled || shelfLabel.text!="×2")return false;
        gameplayTime=shelfComboUntil;
        TickShelf();
        if(shelfLabel.enabled || shelfChain.enabled || !shelfTime.enabled)return false;
        gameplayTime=shelfDeadline;
        TickShelf();
        return ended && !shelfMeters.gameObject.activeSelf;
    case Game.Sudoku:
        if(CountSudokuSolutions((int[])board.Clone())!=1)return false;
        selectedCell=Array.FindIndex(fixedCells,x=>!x);
        pencilMode=true;EnterGridNumber(2);EnterGridNumber(3);
        CheckBoardResume(game);
        if(board[selectedCell]!=0 || pencilBits[selectedCell]!=12)return false;
        EnterGridNumber(0);
        if(pencilBits[selectedCell]!=0)return false;
        pencilMode=false;
        puzzleElapsed=29;
        for(int i=0;i<81;i++)if(!fixedCells[i]){selectedCell=i;EnterGridNumber(solution[i]);}
        return ended && score==29000;
    case Game.Tetris:
        if(tetrisY!=-2 || tetrisBag.Count<3)return false;
        AdvanceBlocks(1.01f); if(tetrisY!=-1)return false;
        DragBoard(new Vector2(0,90),new Vector2(-100,-95));
        if(score!=0 || board.Count(x=>x!=0)!=4)return false;
        CheckBoardResume(game);
        Array.Clear(board,0,200);
        for(int i=190;i<200;i++)if(i<193 || i>196)board[i]=1;
        fallingShape=Tetrominos[0];tetrisX=4;tetrisY=0;tetrisPiece=0;DropTetris();
        return score==10 && tetrisLines==1 && board.All(v=>v==0);
    case Game.TicTacToe:
        MakeTicMove(0);AdvanceTic(.4f);if(board.Count(x=>x>0)!=2)return false;
        BeginLevel(game,2,719);
        MakeTicMove(0);AdvanceTic(.5f);
        if(board[4]!=2) return false;
        BeginLevel(game,3,719);
        foreach(int cell in new[]{0,1,2,4,3,5,7,6,8}) MakeTicMove(cell);
        AdvanceTic(1);
        if(!ended || score!=0 || winStroke) return false;
        BeginLevel(game,3,719);
        foreach(int cell in new[]{0,3,1,4,2}) MakeTicMove(cell);
        AdvanceTic(.5f);
        if(ended || !winStroke || !TicWinner(1))return false;
        AdvanceTic(.5f);
        return ended && score==1;
    case Game.TowerStack:
        towerOffset=0;TapPlayfield(0);if(score!=2 || TowerX)return false;
        towerOffset=0;TapPlayfield(0);if(score!=6 || towerCombo!=2 || !TowerX)return false;
        towerOffset=15;DropTower();towerOffset=-22;DropTower();
        if(floors[^1].size!=new Vector2(214,207) || score!=10 || tower.fragments.Count!=2)return false;
        if(tower.fragments[0].floor.size!=new Vector2(15,229) ||
            tower.fragments[1].floor.size!=new Vector2(214,22))return false;
        AdvanceTower(.4f);
        if((tower.cameraCenter-floors[^1].center).magnitude>1 || !undoButton.interactable)return false;
        towerOffset=260;DropTower();AdvanceTower(.25f);
        if(ended || tower.fragments.Count!=3 || undoButton.interactable)return false;
        AdvanceTower(.5f);
        return ended && !undoButton.gameObject.activeInHierarchy && score==10;
    case Game.Zuma:
        for(int i=0;i<5;i++) DragBoard(new Vector2(110,100),new Vector2(240,0));
        if(trailBalls.Count!=5)return false;
        CheckBoardResume(game);
        BeginLevel(game,0,719);
        int shot=trailShot;FireTrail(Vector2.zero);if(trailQueued!=shot)return false;
        trailShot=trailMarbles[0].Color;trailMarbles[1].Color=trailShot;
        FireTrail(TrailPoint(trailMarbles[0].Distance));if(trailBalls.Count!=1 || score>0)return false;
        AdvanceTrail(.45f);if(score<3)return false;
        trailMarbles.Clear();
        foreach(var c in new[]{0,0,1,1,1,0})trailMarbles.Add(CreateMarble(c,500-44*trailMarbles.Count,1));
        score=0;ResolveMarbles(2,1);if(score!=3 || trailMarbles.Count!=3)return false;
        AdvanceTrail(.5f);return score==9 && trailMarbles.Count==0;
    default:return false;
    }
 }
}
}
#endif
