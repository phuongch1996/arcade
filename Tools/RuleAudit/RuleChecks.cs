#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using SimPhase=UnityEditor.DeviceSimulation.TouchPhase;
namespace PocketArcade {
public sealed partial class Arcade {
 public void CheckReminders() {
    if(levelSets==null) LoadLevelSets();
    void Require(bool ok,string test) { if(!ok)throw new Exception("Reminder "+test); }
    var catalog=JsonUtility.FromJson<PlayPouchReminderPlan.Catalog>(Resources.Load<TextAsset>("PlayPouchReminders").text);
    var messages=catalog.messages;
    Require(messages.Length==90 && messages.Select(m=>m.title).Distinct().Count()==90 &&
        messages.Select(m=>m.body).Distinct().Count()==90 && messages.All(m=>m.title[0]>127 && m.body.Length>0),"catalog");
    var seconds=new int[24];
    void Hours(int a,int b) {
        Require(PlayPouchReminderPlan.ChooseHours(seconds)==(a,b),"hours "+a+" "+b);
    }
    Hours(9,20);
    seconds[7]=15; Hours(7,15);
    seconds[12]=20; Hours(7,12);
    seconds[16]=12;seconds[17]=13; Hours(12,17);
    seconds[22]=40; Hours(17,22);
    Array.Clear(seconds,0,24); seconds[16]=1; Hours(9,16);
    Array.Clear(seconds,0,24); seconds[21]=1; Hours(12,21);
    Array.Clear(seconds,0,24); seconds[13]=1; Hours(13,20);
    var state=new PlayPouchReminderPlan.State();
    var day=new DateTime(2027,1,1);
    PlayPouchReminderPlan.RecordPlay(state,day.AddDays(-1).AddHours(11));
    PlayPouchReminderPlan.RecordPlay(state,day.AddHours(6));
    var plan=PlayPouchReminderPlan.Build(state,day.AddHours(7),TimeZoneInfo.Utc,60);
    Require(plan.Count==120 && plan.Take(6).Select(t=>new DateTime(t).Hour).SequenceEqual(new[]{11,20,6,15,9,20}),"day boundaries");
    state.pending=plan;
    state=JsonUtility.FromJson<PlayPouchReminderPlan.State>(JsonUtility.ToJson(state));
    PlayPouchReminderPlan.RemoveElapsed(state,day.AddHours(12));
    var locked=PlayPouchReminderPlan.Build(state,day.AddHours(12),TimeZoneInfo.Utc,31);
    Require(state.nextMessage==1 && locked.Count==61 && locked.First()==day.AddHours(20).Ticks,"resume");
    PlayPouchReminderPlan.RemoveElapsed(state,day.AddDays(44).AddHours(10));
    Require(state.nextMessage==89 && PlayPouchReminderPlan.MessageIndex(state.nextMessage,1)==0,"90 to 1");
    PlayPouchReminderPlan.RemoveElapsed(state,day.AddDays(44).AddHours(21));
    Require(state.nextMessage==0 && state.pending.Count==30,"45 days");
    Home(); Require(!ReminderPlayActive,"Home");
    BeginLevel(Game.FallDown,0,719); Require(ReminderPlayActive,"gameplay");
    ToggleGamePause(); Require(!ReminderPlayActive,"pause"); CloseGameOverlay();
    OpenShop(0);Require(!ReminderPlayActive,"shop");CloseShop();Home();
 }
 public void CheckLaunchScreen() {
    if(UnityEditor.PlayerSettings.SplashScreen.show || UnityEditor.PlayerSettings.SplashScreen.showUnityLogo)
        throw new Exception("Unity splash must be off");
    int selected=wallet.ActiveTheme;
    for(int theme=0;theme<WalletThemes.Length;theme++){
        BeginLaunch(theme);
        var covers=launchCards.Select(c=>c.face.GetComponent<Image>().sprite).ToArray();
        if(covers.Distinct().Count()!=3 || covers.Any(s=>s==null || !Catalog.Any(e=>LoadArt("Pocket/Home/"+e.Id)==s)))
            throw new Exception("Expected three distinct game covers");
        if(launchCards.Any(c=>c.face.activeSelf || !c.back.activeSelf))
            throw new Exception("Cards must start face down");
        Debug.Log("LAUNCH dealt "+string.Join(", ",launchCards.Select(c=>c.card.name)));
        Canvas.ForceUpdateCanvases();
        if(!AdBlocking || !launchCover.GetComponent<Image>().raycastTarget ||
           launchHorizon.GetComponent<Image>().sprite!=LoadArt(WalletThemes[theme].Scene) ||
           launchCover.rect.size!=((RectTransform)canvas.transform).rect.size)
            throw new Exception("Launch artwork or input shield "+theme);
        float previous=0;
        for(int i=0;i<120 && launchCover!=null;i++){
            UpdateLaunch(launchStart+i/60.0);
            if(launchCover==null) break;
            if(i==20 || i==30 || i==42){
                int shown=i==20 ? 1 : i==30 ? 2 : 3;
                if(launchCards.Count(c=>c.face.activeSelf)!=shown || launchCards.Any(c=>c.face.activeSelf==c.back.activeSelf))
                    throw new Exception("Deal sequence at frame "+i);
            }
            if(i==60) {
                var left=launchCards[0].card.anchoredPosition;
                var right=launchCards[1].card.anchoredPosition;
                var center=launchCards[2].card.anchoredPosition;
                if(left.x>=0 || right.x<=0 || center.x!=0 || center.y<=left.y || center.y<=right.y ||
                   launchCards.Any(c=>!c.face.activeSelf || Mathf.Abs(c.card.localScale.x-1)>.001f))
                    throw new Exception("Cards did not settle");
            }
            float p=launchFill.anchorMax.x;
            if(p<previous || p>1 || !launchCaption.text.StartsWith("Loading") || launchFooter.anchorMin.y<ScreenBottomMargin)
                throw new Exception("Launch progress or inset "+theme);
            previous=p;
        }
        if(AdBlocking || previous!=1 || wallet.ActiveTheme!=selected || launchCovers!=GameCount)
            throw new Exception("Offline launch failed "+theme);
    }
 }
 public void CheckDailyChest() {
    const string key="arcade.wallet.v1";
    string saved=PlayerPrefs.GetString(key);
    var rules=adRules;
    var now=DateTimeOffset.Now;
    var gold=ArcadeWallet.Currency.Gold;
    var ticket=ArcadeWallet.Currency.Ticket;
    RewardAdProbe ad=null;
    int requests=0;
    testRewardAd=()=>{requests++;return ad=new RewardAdProbe();};
    Button Chest()=>shopOptions.GetComponentsInChildren<Button>().Single(btn=>btn.transform.parent.name=="Daily chest");
    string Caption()=>Chest().GetComponentInChildren<Text>().text;
    void Require(bool value,string label){ if(!value)throw new Exception("Daily chest "+label); }
    bool Empty()=>wallet.Count(gold)==0 && wallet.Count(ticket)==0 && wallet.ChestAvailable;
    try {
        PlayerPrefs.DeleteKey(key);
        wallet=new ArcadeWallet(()=>now);
        Home();
        adRules=new AdSettings(k=>k=="ads_enabled"?"false":null);
        OpenShop(0);
        Chest().onClick.Invoke();
        Require(!Chest().interactable && requests==0 && Empty(),"disabled");
        adRules=rules;
        ShowShopTab(1);
        Require(Chest().interactable && Caption()=="Watch ad","watch label");
        Chest().onClick.Invoke(); Chest().onClick.Invoke();
        Require(requests==1 && Empty() && !Chest().interactable,"double tap");
        ShowShopTab(0);
        Require(!Chest().interactable,"shared pending request");
        ad.ready(false);
        Require(Chest().interactable && Caption()=="Retry ad" && Empty(),"load failure");
        Chest().onClick.Invoke(); ad.ready(true); ad.closed(false);
        Require(Chest().interactable && Empty(),"show failure");
        Chest().onClick.Invoke(); ad.ready(true); ad.closed(true); ad.earned();
        Require(Chest().interactable && Empty(),"skipped");
        Chest().onClick.Invoke(); CloseShop(); ad.ready(true);
        Require(ad.disposed && ad.shows==0 && !chestLoading && Empty(),"late load after closing");
        OpenShop(1);
        Chest().onClick.Invoke(); ad.ready(true); ad.ready(true);
        Require(ad.shows==1 && Empty(),"no credit before earned");
        ad.earned(); ad.earned(); ad.closed(true); ad.earned();
        Require(!Chest().interactable && !wallet.ChestAvailable && wallet.Count(gold)==100 &&
            wallet.Count(ticket)==5 && requests==5,"one reward");
        ShowShopTab(0); Chest().onClick.Invoke();
        wallet=new ArcadeWallet(()=>now);
        Require(!Chest().interactable && !wallet.ChestAvailable && requests==5 &&
            wallet.Count(gold)==100 && wallet.Count(ticket)==5,"daily cap saved across tabs and restarts");
        now=now.AddDays(1);
        Require(wallet.ChestAvailable,"next day");
        wallet.Earn(gold,400);
        Require(!wallet.ChestAvailable && !WatchChestAd(),"full wallet");
    } finally {
        testRewardAd=null;
        if(shop!=null) CloseShop();
        ReleaseRewardAd();
        adRules=rules;
        if(string.IsNullOrEmpty(saved))PlayerPrefs.DeleteKey(key);else PlayerPrefs.SetString(key,saved);
        PlayerPrefs.Save();wallet=new ArcadeWallet();Home();
    }
 }
 public void CheckShopExchange() {
    const string key="arcade.wallet.v1";
    string saved=PlayerPrefs.GetString(key);
    var gold=ArcadeWallet.Currency.Gold;
    var ticket=ArcadeWallet.Currency.Ticket;
    void Require(bool ok,string label) { if(!ok) throw new Exception("Shop exchange "+label); }
    try {
        PlayerPrefs.DeleteKey(key);
        wallet=new ArcadeWallet();
        wallet.Earn(gold,199);
        Home();
        Require(page.GetComponentsInChildren<Text>().Any(t=>t.text=="PlayPouch"),"Home title");
        OpenShop(1);
        var row=shopOptions.Find("Exchange");
        var trade=row.GetComponentInChildren<Button>();
        Require(row.GetComponentsInChildren<Text>().Any(t=>t.text=="200 Gold → 1 Ticket"),"display");
        Require(!trade.interactable && !wallet.Exchange(ticket) && wallet.Count(gold)==199,"insufficient funds");
        wallet.Earn(gold,1);
        refreshShopAt=0;
        UpdateWalletShop();
        Require(trade.interactable,"200 Gold should enable trade");
        trade.onClick.Invoke();
        var stored=new ArcadeWallet();
        Require(!trade.interactable && stored.Count(gold)==0 && stored.Count(ticket)==1,"exact payment and save");
        Require(wallet.Exchange(gold) && wallet.Count(gold)==25 && wallet.Count(ticket)==0,"reverse rate");
        wallet.Earn(gold,200);
        wallet.Earn(ticket,wallet.Capacity(ticket));
        Require(!wallet.Exchange(ticket) && wallet.Count(gold)==225,"full wallet");
    } finally {
        if(shop!=null) CloseShop();
        if(string.IsNullOrEmpty(saved)) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key,saved);
        PlayerPrefs.Save();
        wallet=new ArcadeWallet();
        Home();
    }
 }
 public void CheckResultCards() {
    if(levelSets==null) LoadLevelSets();
    foreach(Game game in Enum.GetValues(typeof(Game))) {
        BeginLevel(game,0,719);
        Canvas.ForceUpdateCanvases();
        bool won=game is Game.Balloon or Game.Arrows or Game.FreeCell or Game.Sudoku or Game.LiquidSort
            or Game.MemoryCard or Game.Klotski or Game.Quick100 or Game.Schulte;
        ShowGameResult(won,"Round complete",42,out var actions,out var reward);
        RefreshResultBalances();
        Canvas.ForceUpdateCanvases();
        FitGameResult();
        string expected=RoundIsDraw ? "DRAW" : won ? "VICTORY" : "GAME OVER";
        if(resultPanel.name!="Result card" || !resultPanel.Find("Round stats") ||
            !resultPanel.Find("Wallet balances") || !resultPanel.Find(expected) ||
            reward.transform.parent!=resultPanel || actions.parent!=resultPanel ||
            resultPanel.rect.height*resultPanel.localScale.y>gameResult.rect.height+.5f ||
            resultPanel.rect.width*resultPanel.localScale.x>gameResult.rect.width+.5f)
            throw new Exception("Result layout failed for "+game);
    }
    Home();
 }
 public void CheckFrameRatePolicy() {
    if(UnityEditor.PlayerSettings.Android.optimizedFramePacing) throw new Exception("Optimized Frame Pacing must be off");
    void Check(float current,int api,float expected,params float[] modes) {
        float actual=PreferredRate(current,modes,api);
        if(!Mathf.Approximately(actual,expected))
            throw new Exception($"Unexpected rate for {current} Hz, Android API {api}: {actual} vs {expected}");
    }
    if(Application.targetFrameRate!=60) throw new Exception("Expected 60 FPS at startup");
    Check(60,30,0,60,90);
    Check(120,34,0,60,120);
    Check(59.94f,31,0,59.94f,90);
    Check(119.88f,35,0,60,119.88f);
    Check(75,25,60,75,60);
    Check(90,31,60,90,120,60);
    Check(144,33,120,144,120);
    Check(165,34,59.94f,165,119.88f,59.94f);
    Check(240,35,0,240,120);
    Check(90,33,0,90);
    Check(90,34,60,90);
    Application.targetFrameRate=30;
    OnApplicationPause(false);
    if(Application.targetFrameRate!=60) throw new Exception("60 FPS not restored on resume");
 }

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
 public void CheckHintTickets() {
    const string key="arcade.wallet.v1";
    string saved=PlayerPrefs.GetString(key);
    var ticket=ArcadeWallet.Currency.Ticket;
    void Require(bool ok,string why) { if(!ok) throw new Exception(current+" Hint "+why); }
    try {
        foreach(var game in new[]{Game.Arrows,Game.Sudoku,Game.Quick100,Game.FreeCell,Game.Spider,Game.Klondike}) {
            BeginLevel(game,0,719);
            Canvas.ForceUpdateCanvases();
            PlayerPrefs.DeleteKey(key);
            wallet=new ArcadeWallet();
            var hint=page.GetComponentsInChildren<Button>().Single(b=>b.name==HintLabel);
            if(game==Game.Quick100) {
                Require(!hint.interactable,"during intro");
                AdvanceQuick(8);
            }
            if(game==Game.Spider) AdvanceSpider(1);
            Require(hint.interactable,"disabled");
            int empty=game==Game.Sudoku ? board.Count(n=>n==0) : 0;
            bool Applied() => game switch {
                Game.Arrows => arrowHint!=null,
                Game.Sudoku => board.Count(n=>n==0)<empty,
                Game.Quick100 => quickHintTime>0,
                _ => freeHintUntil>gameplayTime
            };
            hint.onClick.Invoke();
            Require(shop!=null && shopTab==1 && !Applied() && wallet.Count(ticket)==0,"empty wallet");
            CloseShop();
            wallet.Earn(ticket,2);
            if(game==Game.Quick100) {
                AdvanceQuick(5.35f);
                Require(!Applied() && quickTiles[0].localScale==Vector3.one && wallet.Count(ticket)==2,"automatic");
            }
            hint.onClick.Invoke();
            Require(Applied() && wallet.Count(ticket)==1 && new ArcadeWallet().Count(ticket)==1,"cost or save");
            if(game==Game.Sudoku) Array.Copy(solution,board,81);
            hint.onClick.Invoke();
            Require(wallet.Count(ticket)==1 && shop==null,"duplicate or unavailable");
            if(game==Game.Quick100) {
                AdvanceQuick(QuickHintDuration*.25f);
                Require(quickTiles[0].localScale.x>1,"no pulse");
                TapQuick(0);
                Require(hint.interactable && !Applied(),"next bubble");
            }
            if(game==Game.Arrows) {
                ClearArrowHint();
                Array.Clear(board,0,board.Length);
                hint.onClick.Invoke();
                Require(!Applied() && wallet.Count(ticket)==1,"no move");
            }
        }
        var now=new DateTimeOffset(2026,1,1,1,0,0,TimeSpan.Zero);
        PlayerPrefs.DeleteKey(key);
        wallet=new ArcadeWallet(()=>now);
        for(int i=0;i<3;i++) {
            Require(wallet.ClaimBonus(ticket),"bonus");
            if(i<2) while(wallet.SpendTicket(false)) {}
            now=now.AddMinutes(11);
        }
        Require(wallet.UnlimitedTickets && SpendHintTicket() && wallet.Count(ticket)==4,"daily bonus");
    } finally {
        if(string.IsNullOrEmpty(saved)) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key,saved);
        PlayerPrefs.Save();
        wallet=new ArcadeWallet();
        Home();
    }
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
    foreach (var key in clips.Append("Shared/firework")) {
        var clip = LoadGameAudio(key);
        Check(clip != null && clip.length > 0, "Missing clip "+key);
        if (clip.loadType == AudioClipLoadType.DecompressOnLoad) {
            var pcm = new float[clip.samples*clip.channels];
            Check(clip.GetData(pcm, 0) && pcm.Any(sample => Math.Abs(sample) > .001f), "Silent clip "+key);
        }
    }
    foreach (var track in levelBook.rhythmTracks)
        Check(LoadGameAudio("Tracks/"+track.audio) != null, "Song missing "+track.audio);
    Debug.Log($"SFXTEST Loaded {clips.Count} active APK clips, firework and 7 replacement songs");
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
    score=level.goal; Finish("Pins collided"); Sound("lost");
    Check(page.GetComponentInChildren<VictoryFireworks>()==null,"Fireworks on loss");
    Begin(Game.LiquidSort);
    Finish("Victory",true); Sound("won");
    var fx=page.GetComponentInChildren<VictoryFireworks>();
    Check(fx!=null && !fx.raycastTarget,"Victory overlay");
    before=nextVoice;
    Finish("Victory",true);
    fx.Advance(.2f);
    Check(nextVoice==before,"Early or duplicate win");
    fx.Advance(.1f); Sound("firework",1.05f);
    fx.Advance(.3f); Sound("firework",1.18f);
    SetSound(false);
    before=nextVoice;
    fx.Advance(.5f);
    PlayRoundResult(false);
    Check(nextVoice==before,"Muted result");
    SetSound(true);
    Begin(Game.Gomoku); PlayRoundResult(false); Sound("tied");
    Begin(Game.DotsAndBoxes); PlayRoundResult(false); Sound("tied");
    Debug.Log("SFXTEST Victory fireworks, defeat and draws passed");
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

 private sealed class RewardAdProbe : IRewardAd {
    public Action<bool> ready,closed;
    public Action earned;
    public int shows;
    public bool disposed;
    public void Load(Action<bool> loaded) => ready=loaded;
    public void Show(Action reward,Action<bool> finished) { shows++;earned=reward;closed=finished; }
    public void Dispose() => disposed=true;
 }

 // Verify original payout boundaries and Pocket Arcade's per-mode adjustments.
 private void CheckGoldAmounts() {
    void Expect(int actual,int expected,string label) {
        if(actual!=expected) throw new Exception($"Gold {label}: expected {expected}, got {actual}");
    }
    void Payout(Game game,int mode,int points,int expected,bool won=true) {
        current=game;
        level=levelSets[game][mode].Copy();
        score=points;
        Expect(GoldReward(won),expected,game+" "+mode);
    }
    // Use level data without creating UI or saving a synthetic board.
    Home();
    var previous=current;
    var oldLevel=level;
    int oldScore=score;
    var oldFields=(puzzleMoves,quickElapsed,mineWidth,mineHeight,mineCount,freeTime);
    try {
        // All four rating tiers in each difficulty. Fractional Gold never carries over to x2.
        int[,] arrowGold={{15,10,6,2},{18,12,7,3},{22,15,9,3}};
        for(int d=0;d<3;d++){
            int moves=new[]{12,24,40}[d], seconds=new[]{90,180,300}[d];
            Expect(ArrowGold(d,moves,seconds),arrowGold[d,0],"Arrow perfect");
            Expect(ArrowGold(d,moves,2*seconds),arrowGold[d,1],"Arrow time");
            Expect(ArrowGold(d,2*moves,seconds),arrowGold[d,2],"Arrow moves");
            Expect(ArrowGold(d,10*moves,10*seconds),arrowGold[d,3],"Arrow minimum");
        }
        // Beat Blocks pays 20% at every difficulty, including non-perfect runs.
        for(int d=0;d<3;d++){
            Expect(RhythmGold(d,100,100,100,100),new[]{10,20,40}[d],"Beat perfect "+d);
            Expect(RhythmGold(d,100,100,0,100),new[]{3,6,12}[d],"Beat Good "+d);
            Expect(RhythmGold(d,100,50,50,50),new[]{2,5,10}[d],"Beat half "+d);
            Expect(RhythmGold(d,100,80,80,80),new[]{6,12,25}[d],"Beat round down "+d);
        }
        Expect(RhythmGold(1,0,0,0,0),0,"Beat empty");
        Expect(GridGold(3,5),5,"Grid small");
        Expect(GridGold(9,5,true),50,"Grid picture");
        Expect(GridGold(9,500),20,"Grid large");
        Payout(Game.Klotski,0,50000,5);
        Payout(Game.Klotski,1,50,5);
        level.content=1;
        Expect(GoldReward(true),10,"Number Slide picture");
        Payout(Game.Schulte,0,250,9);
        quickElapsed=30;
        Payout(Game.Quick100,0,30000,4);
        Payout(Game.Quick100,1,30000,5);
        Payout(Game.Quick100,2,30000,7);
        Payout(Game.Quick100,3,30000,11);
        Payout(Game.Quick100,3,60000,0,false);
        for(int d=0;d<3;d++){
            var p=levelSets[Game.Minesweeper][d];
            mineWidth=p.columns;mineHeight=p.rows;mineCount=p.count;
            Payout(Game.Minesweeper,d,1000,new[]{12,19,26}[d]);
            puzzleMoves=new[]{18,30,45}[d];
            Payout(Game.LiquidSort,d,puzzleMoves,new[]{9,28,62}[d]);
            Expect(GoldReward(false),0,"Liquid incomplete");
            puzzleMoves=new[]{60,160,340}[d]+1;
            Expect(GoldReward(true),d+1,"Liquid above target");
            Payout(Game.Coreball,d,levelSets[Game.Coreball][d].goal,10*(d+1),false);
        }
        Payout(Game.BubbleShooter,0,3000,75,false);
        Payout(Game.BubbleShooter,0,3000,60);
        Payout(Game.MemoryKey,0,14,0,false);
        Payout(Game.MemoryKey,2,10,1,false);
        Payout(Game.Storage,2,200,9,false);
        Payout(Game.Tetris,0,190,0,false);
        Payout(Game.Tetris,0,200,1,false);
        Payout(Game.Tetris,0,1000,7,false);
        Payout(Game.Tetris,0,2000,17,false);
        Payout(Game.Tetris,0,4000,30,false);
        Payout(Game.Tetris,1,1000,25,false);
        level.initial=10;level.speed=.1f;
        Expect(GoldReward(false),50,"Blocks speed 10");
        Payout(Game.Pong,0,5,1);
        level.local=true;
        Expect(GoldReward(true),2,"Paddle Duel local");
        freeTime=60;
        Payout(Game.Spider,0,1200,50);
        freeTime=900;
        Payout(Game.Spider,2,1200,35);
        Payout(Game.Spider,2,999,0,false);
        Debug.Log("THEMETEST APK payout checks passed");
    } finally {
        current=previous;level=oldLevel;score=oldScore;
        (puzzleMoves,quickElapsed,mineWidth,mineHeight,mineCount,freeTime)=oldFields;
    }
 }

 private void CheckRevivedGold() {
    const string revive="Revive   •   1";
    var gold=ArcadeWallet.Currency.Gold;
    void Click(string name)=>page.GetComponentsInChildren<Button>().First(b=>b.name==name && b.interactable).onClick.Invoke();
    void Lose() {
        switch(current) {
            case Game.BubbleShooter: LoseBubbleRound(); break;
            case Game.FruitMerge:
                var fruit=AddFruit(0,Vector2.up*DangerLine,Vector2.zero);
                fruit.Danger=2.1f; fruit.Landed=true; SimulateFruit(.005f);
                break;
            case Game.Tetris: tetrisY=-3; LockTetris(); break;
            case Game.Storage: gameplayTime=shelfDeadline; TickShelf(); break;
            case Game.Zuma: trailLost=.6f; AdvanceTrail(.1f); break;
        }
    }
    foreach(var game in new[]{Game.BubbleShooter,Game.FruitMerge,Game.Tetris,Game.Storage,Game.Zuma})
    for(int i=0;i<levelSets[game].Length;i++) {
        BeginLevel(game,i,719);
        wallet.Earn(ArcadeWallet.Currency.Ticket,1);
        int before=wallet.Count(gold);
        int points=score=game==Game.Storage?300:200;
        int paid=GoldReward(false);
        Lose();
        if(!ended || paid<=0 || wallet.Count(gold)!=before+paid)
            throw new Exception($"Initial Gold payout {game} preset {i}");
        Click(revive);
        Home();
        ChooseLevel(game);
        Click("Continue");
        if(ended || score!=points || !usedRevive || goldPaidThisRun!=paid)
            throw new Exception($"Lost revive or Gold state {game} preset {i}");
        Lose();
        if(!ended || wallet.Count(gold)!=before+paid || new ArcadeWallet().Count(gold)!=before+paid ||
            page.GetComponentsInChildren<Button>().Any(b=>b.name==revive || b.name=="2× Gold"))
            throw new Exception($"Repeated Gold or revive {game} preset {i}");
    }
    Debug.Log("THEMETEST One payout and revive across Continue passed");
 }

 private sealed class FormatProbe : IAdFormats {
    public AdSlot last;
    public int shows, expanded, regular, hidden;
    public bool available = true;
    public Action<bool> closed;
    public int BannerHeightPixels => 0;
    public void Configure(string banner,string collapse,string open,string inter,string adBreak){}
    public void Tick(){}
    public bool Ready(AdSlot slot)=>available;
    public bool TryShow(AdSlot slot,Action<bool> done){
        if(!available)return false;
        last=slot; shows++; closed=done; return true;
    }
    public void ShowBanner(bool collapse){ if(collapse) expanded++; else regular++; }
    public void HideBanner()=>hidden++;
    public void Dispose(){}
 }

 public void CheckAdFormats() {
    void Require(bool ok, string label) { if(!ok) throw new Exception("Ad settings "+label); }
    var defaults=new AdSettings();
    Require(defaults.Open!=null && defaults.Break==defaults.Interstitial && defaults.Banner!=null &&
        defaults.Collapse!=null && defaults.Reward!=null, "test units");
    var disabled=new AdSettings(k=>k=="ads_enabled"?"false":null);
    Require(disabled.Open==null && disabled.Interstitial==null && disabled.Break==null &&
        disabled.Banner==null && disabled.Reward==null,"master switch");
    var remote=new AdSettings(k=>k switch {
        "ads_inter_level_range"=>"3","ads_aoa_open_count"=>"2","ads_banner_type"=>"2",
        "ads_reward_id_admob"=>"production","ads_collapse_duration"=>"30",
        "ads_inter_first_show"=>"bad","rewarded_reset_capping_time"=>"true",_=>null });
    Require(remote.Banner==null && remote.Reward==defaults.Reward && remote.FirstInter==60,"fallback");
    var caps=new AdSchedule(1,0);
    Require(!caps.CanOpen(remote,0,false) && caps.CanOpen(defaults,0,false),"open count");
    caps.Closed(AdSlot.Open,1,0);
    Require(!caps.CanOpen(defaults,10,true) && caps.CanOpen(defaults,11,true),"resume cap");
    for(int i=1;i<=7;i++) {
        caps.BeginRound();
        Require(caps.CompleteRound() && !caps.CompleteRound(),"count once per round");
        Require(!caps.CanInter(remote,59,false) && caps.CanInter(remote,60,false)==(i%3==0),"interval "+i);
    }
    Require(new AdSettings(k=>k=="ads_inter_level_range"?"0":null).RoundInterval==1,"invalid interval");
    caps.RewardClosed(remote,80);
    Require(!caps.CanInter(defaults,139,false) && caps.CanInter(defaults,140,false),"reward resets cap");

    var probe=new FormatProbe();
    int previous=PlayerPrefs.GetInt(AdRoundsKey,-1);
    string walletSave=PlayerPrefs.GetString("arcade.wallet.v1");
    try {
        Home();
        PlayerPrefs.DeleteKey("arcade.wallet.v1"); wallet=new ArcadeWallet();
        sessionStart=Time.realtimeSinceStartupAsDouble-70;
        adSchedule=new AdSchedule(1,0);
        formats=probe;
        ApplyAdRules(defaults);
        collapseRequested=false;
        UpdateBanner(); UpdateBanner();
        Require(probe.regular==1,"banner once");
        ChooseLevel(Game.LiquidSort); UpdateBanner();
        Require(probe.expanded==1,"expand at picker");
        BeginLevel(Game.LiquidSort,0,719); UpdateBanner();
        Require(probe.regular==2,"regular for game");
        gameplayTime=61;
        ToggleGamePause();
        Require(breakCounter!=null && probe.shows==0,"countdown");
        CloseGameOverlay();
        CheckBreakCountdown(breakDeadline+1);
        Require(probe.shows==0,"cancel on resume");
        ToggleGamePause();
        AdPauseChanged(true);
        AdPauseChanged(false);
        CheckBreakCountdown(breakDeadline+1);
        Require(probe.shows==0 && breakCounter==null,"break cancelled on background");
        CloseGameOverlay();
        ToggleGamePause();
        CheckBreakCountdown(breakDeadline+1);
        CheckBreakCountdown(breakDeadline+2);
        Require(probe.shows==1 && probe.last==AdSlot.Break && AdBlocking,"one break");
        AdPauseChanged(true); probe.closed(true); AdPauseChanged(false);
        Require(!AdBlocking && probe.shows==1,"no open after fullscreen");
        CloseGameOverlay();
        Finish("Test",false);
        Require(probe.shows==1,"shared cap");
        BeginLevel(Game.Sudoku,0,719);
        sessionStart-=61;
        Finish("Solved",true);
        Require(probe.shows==2 && probe.last==AdSlot.Interstitial,"inter at result");
        probe.closed(false);
        Require(!AdBlocking && !adInputLocked,"recover from failure");
        Home(); sessionStart-=61;
        AdPauseChanged(true); AdPauseChanged(false);
        Require(probe.shows==3 && probe.last==AdSlot.Open,"foreground");
        probe.closed(true);
        AdPauseChanged(true); AdPauseChanged(false);
        Require(probe.shows==3,"no consecutive open");
        ApplyAdRules(disabled); UpdateBanner();
        Require(probe.hidden==1,"remote off");
        Debug.Log("THEMETEST Ads: config, app open, banner, break, inter, capping and failures passed");
    } finally {
        StopAdvertising(); adRules=defaults;
        Home();
        if(previous<0)PlayerPrefs.DeleteKey(AdRoundsKey);else PlayerPrefs.SetInt(AdRoundsKey,previous);
        if(walletSave=="")PlayerPrefs.DeleteKey("arcade.wallet.v1");else PlayerPrefs.SetString("arcade.wallet.v1",walletSave);
        PlayerPrefs.Save(); wallet=new ArcadeWallet();
    }
 }

 // Uses the same fake SDK callbacks as the skin tests. Never requests a live ad.
 public void CheckGoldAds() {
    CheckGoldAmounts();
    const string key="arcade.wallet.v1";
    string saved=PlayerPrefs.GetString(key);
    var gold=ArcadeWallet.Currency.Gold;
    RewardAdProbe ad=null;
    int requested=0;
    testRewardAd=()=>{ requested++;return ad=new RewardAdProbe(); };
    void Require(bool ok,string why){if(!ok) throw new Exception("Gold ad "+why);}
    Button Double()=>page.GetComponentsInChildren<Button>().Single(b=>b.name=="2× Gold");
    try {
        Home();
        PlayerPrefs.DeleteKey(key);
        wallet=new ArcadeWallet();
        BeginLevel(Game.Sudoku,0,719);
        score=85000;
        Finish("Grid complete",true);
        var button=Double();
        var badge=button.transform.Find("Video ad");
        Require(badge && badge.GetComponentInChildren<Text>().text=="AD" &&
                badge.childCount==2 && badge.GetChild(0).GetComponent<Image>().sprite,"badge");
        Require(wallet.Count(gold)==10 && requested==0,"base reward");
        button.onClick.Invoke(); button.onClick.Invoke();
        Require(requested==1 && !button.interactable && wallet.Count(gold)==10,"duplicate press");
        ad.ready(false);
        Require(ad.disposed && button.interactable && wallet.Count(gold)==10,"load failure");
        button.onClick.Invoke(); ad.ready(true); ad.closed(false);
        Require(ad.disposed && button.interactable && wallet.Count(gold)==10,"show failure");
        button.onClick.Invoke(); ad.ready(true); ad.closed(true); ad.earned();
        Require(ad.disposed && button.interactable && wallet.Count(gold)==10,"skipped");
        button.onClick.Invoke(); ShowGameInfo(); ad.ready(true); CloseGameOverlay();
        Require(ad.disposed && ad.shows==0 && button.interactable,"interrupted load");
        button.onClick.Invoke(); ad.ready(true); ad.ready(true);
        Require(ad.shows==1 && wallet.Count(gold)==10,"unearned");
        ad.earned(); ad.earned(); ad.closed(true); ad.earned(); button.onClick.Invoke();
        Require(requested==5 && ad.disposed && !button.gameObject.activeSelf && wallet.Count(gold)==20
            && new ArcadeWallet().Count(gold)==20,"one saved reward");
        BeginLevel(Game.Balloon,0,719);
        score=180;
        Finish("Victory",true);
        Double().onClick.Invoke(); Home(); ad.ready(true);
        Require(ad.disposed && ad.shows==0 && wallet.Count(gold)==30,"late load after Home");
        BeginLevel(Game.BubbleShooter,0,719);
        score=240;
        Finish("Wall too low",revive:ReviveBubble);
        Double().onClick.Invoke(); ad.ready(true); ad.earned(); ad.closed(true);
        Require(wallet.Count(gold)==42,"loss reward");
        Debug.Log("THEMETEST Gold ad badge, cancellation, skip, retries, single payout and storage passed");
        CheckRevivedGold();
    } finally {
        testRewardAd=null;
        ReleaseRewardAd();
        Home();
        if(string.IsNullOrEmpty(saved)) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key,saved);
        PlayerPrefs.Save();
        wallet=new ArcadeWallet();
    }
 }

 // Run in the same disposable test project as the other wallet and board checks.
 public void CheckThemeRewards() {
    const string key="arcade.wallet.v1";
    var old=new System.Collections.Generic.Dictionary<string, int?>();
    string walletJson=PlayerPrefs.GetString(key);
    void Preserve(string k) {
        if(!old.ContainsKey(k)) old.Add(k,PlayerPrefs.HasKey(k)?PlayerPrefs.GetInt(k):(int?)null);
        PlayerPrefs.DeleteKey(k);
    }
    void Require(bool condition,string name){ if(!condition) throw new Exception("Theme check failed: "+name); }
    void Click(string name)=>page.GetComponentsInChildren<Button>().First(b=>b.name==name).onClick.Invoke();

    int requested=0;
    RewardAdProbe ad=null;
    testRewardAd=()=>{ requested++;return ad=new RewardAdProbe(); };
    try {
        Home();
        PlayerPrefs.DeleteKey(key);
        wallet=new ArcadeWallet();
        var gold=ArcadeWallet.Currency.Gold;
        for(int i=0;i<5;i++){
            Require(wallet.Earn(gold,100) && wallet.Expand(gold),"wallet expansion");
        }
        wallet.Earn(gold,999);
        Require(!wallet.SelectTheme(1) && !wallet.OwnsTheme(1) && wallet.Count(gold)==999,"999 gold");
        wallet.Earn(gold,1);
        Require(wallet.SelectTheme(1) && wallet.Count(gold)==0 && wallet.OwnsTheme(1),"1000 gold");
        wallet=new ArcadeWallet();
        Require(wallet.SelectTheme(0) && wallet.SelectTheme(1) && wallet.Count(gold)==0,"equip owned theme");
        wallet.Earn(gold,85);
        foreach(var item in new[]{
            (Game.FreeCell,"freecell.style",4),(Game.Klondike,"klondike.style",4),
            (Game.Spider,"spider.style",4),(Game.Klotski,"slide.pattern",4),(Game.Rhythm,"beat.skin",8)}) {
            var (game,pref,count)=item;
            Preserve(pref);
            for(int i=1;i<count;i++) Preserve(SkinKey(game,i));
            PlayerPrefs.SetInt(pref,1);
            ChooseLevel(game);
            Require(SelectedSkin(pref,count)==0 && OwnsSkin(game,0),"free default "+game);
            string Tile(int n)=>game==Game.Rhythm ? "Choice "+(n%4) :
                game==Game.Klotski ? "Pattern "+n : new[]{"Fox","Bloom","Kitten","Crystal"}[n];
            if(game==Game.Rhythm) {
                Click("Choice 2"); Require(gameOverlay==null && levelIndex==2,"songs free");
                ShowBeatTab(1);
            }
            Click(Tile(0));
            Require(gameOverlay==null && PlayerPrefs.GetInt(pref)==0,"default "+game);
            for(int n=1;n<count;n++) {
                if(game==Game.Rhythm && n==4)ShowBeatTab(2);
                string id=Tile(n);
                Click(id);
                Require(!OwnsSkin(game,n) && gameOverlay!=null,"locked "+game+" "+n);
                if(n==1) {
                    int prior=requested;
                    Click("Cancel");
                    Require(prior==requested && !OwnsSkin(game,n),"cancel before opt-in");
                    Click(id); Click("Watch ad");
                    var stale=ad; Click("Cancel"); stale.ready(true);
                    Require(stale.disposed && stale.shows==0 && !OwnsSkin(game,n),"cancel loading");
                    Click(id); Click("Watch ad"); ad.ready(false);
                    Require(ad.disposed && !OwnsSkin(game,n),"load error");
                    Click("Watch ad"); ad.ready(true); ad.closed(false);
                    Require(ad.disposed && !OwnsSkin(game,n),"show error");
                    Click("Watch ad"); ad.ready(true); ad.closed(true);
                    Require(ad.disposed && !OwnsSkin(game,n) && PlayerPrefs.GetInt(pref)==0,"skipped");
                }
                int before=requested;
                Click("Watch ad"); Click("Watch ad"); ad.ready(true);
                Require(ad.shows==1 && requested==before+1 && !OwnsSkin(game,n),"one ad only");
                ad.earned(); ad.earned(); ad.closed(true);
                Require(ad.disposed && OwnsSkin(game,n) && gameOverlay==null && PlayerPrefs.GetInt(pref)==n,"granted "+game);
                Click(id);
                Require(gameOverlay==null && requested==before+1 && wallet.Count(gold)==85,"reuse "+game);
            }
            Home();
            ChooseLevel(game);
            if(game==Game.Rhythm) ShowBeatTab(2);
            Click(Tile(count-1));
            Require(gameOverlay==null && SelectedSkin(pref,count)==count-1,"permanent "+game);
            Home();
        }
        Debug.Log("THEMETEST 19 ad themes, skip, cancellation, failure, retry, persistence, and shop price passed");
    } finally {
        testRewardAd=null;
        ReleaseRewardAd();
        foreach(var pair in old) {
            if(pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key,pair.Value.Value);
            else PlayerPrefs.DeleteKey(pair.Key);
        }
        if(string.IsNullOrEmpty(walletJson)) PlayerPrefs.DeleteKey(key);
        else PlayerPrefs.SetString(key,walletJson);
        PlayerPrefs.Save();
        wallet=new ArcadeWallet();
    }
 }

 private void CheckWellControls() {
    void ExpectX(float expected,string label) {
        if(ended || Mathf.Abs(wellX-expected)>.02f)
            throw new Exception($"Downwell {label}: x={wellX}, expected {expected}, ended={ended}");
    }
    Vector2 ScreenAt(float x) => RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,
        actionField.TransformPoint(new Vector3(x*actionField.rect.width/WellWidth,0)));
    void Touch(SimPhase phase,float x,int id=2) => playInput.ReceiveSimulator(id,phase,ScreenAt(x));
    void Step() => AdvanceWell(1f/60,0);

    // Drive the same uGUI handlers as a phone, including a release with no intermediate drag.
    var pointer=new PointerEventData(EventSystem.current) {pointerId=7,position=ScreenAt(225)};
    var surface=playTapArea.GetComponent<Image>();
    if(!surface.raycastTarget || !surface.Raycast(pointer.position,canvas.worldCamera) ||
       !RectTransformUtility.RectangleContainsScreenPoint(playTapArea,pointer.position,canvas.worldCamera))
        throw new Exception("Downwell touch surface inactive");
    ExecuteEvents.Execute(playInput.gameObject,pointer,ExecuteEvents.pointerDownHandler);
    for(int i=0;i<65;i++) Step();
    ExpectX(360,"stationary hold");
    pointer.position=ScreenAt(180);
    ExecuteEvents.Execute(playInput.gameObject,pointer,ExecuteEvents.dragHandler);
    Step(); ExpectX(315,"left on right half");
    pointer.position=ScreenAt(212);
    ExecuteEvents.Execute(playInput.gameObject,pointer,ExecuteEvents.pointerUpHandler);
    Step(); ExpectX(347,"last drag sample");
    Step(); ExpectX(347,"release without drift");

    foreach(int fps in new[]{30,60,120}) {
        BeginLevel(Game.FallDown,1,719);
        Canvas.ForceUpdateCanvases();
        Touch(SimPhase.Began,-220);
        for(int i=1;i<=fps/2;i++) {
            Touch(SimPhase.Moved,-220+240f*i/fps);
            AdvanceWell(1f/fps,0);
        }
        ExpectX(480,"right on left half at "+fps);
        Touch(SimPhase.Began,200,3);
        Touch(SimPhase.Moved,110,3);
        Touch(SimPhase.Ended,100,3);
        Step(); ExpectX(480,"second finger ignored");
        Touch(SimPhase.Moved,300);
        Step(); ExpectX(WellWidth-WellSideInset,"right edge");
        Touch(SimPhase.Moved,292);
        Step(); ExpectX(WellWidth-WellSideInset-8,"reverse at right edge");
        Touch(SimPhase.Ended,292);
        Touch(SimPhase.Began,350);
        Touch(SimPhase.Moved,-350);
        Step(); ExpectX(WellSideInset,"left edge");
        Touch(SimPhase.Moved,-338);
        Step(); ExpectX(WellSideInset+12,"reverse at left edge");
        if(Mathf.Abs(WellSpeed-100)>.01f) throw new Exception("Downwell Endless accelerated");
        Touch(SimPhase.Moved,-300);
        Touch(SimPhase.Canceled,-300);
        Step(); ExpectX(WellSideInset+12,"cancel");
        Touch(SimPhase.Began,100);
        Touch(SimPhase.Moved,200);
        ToggleGamePause(); CloseGameOverlay();
        Step(); ExpectX(WellSideInset+12,"pause");
        Touch(SimPhase.Began,120);
        Touch(SimPhase.Ended,150);
        Step(); ExpectX(WellSideInset+42,"new drag after resume");
    }
    BeginLevel(Game.FallDown,0,719);
    for(int i=0;i<600 && !ended;i++) Step();
    if(!ended || wellY>=0) throw new Exception("Downwell top exit");
    BeginLevel(Game.FallDown,1,719);
    for(int i=0;i<180 && !ended;i++) {
        // Keep newly generated platforms away from the falling square too.
        foreach(var ledge in wellLedges) ledge.x=50;
        Step();
    }
    if(!ended || wellY<=wellHeight) throw new Exception("Downwell bottom exit");
    Debug.Log("DOWNWELL PASS touch, walls, pause, top/bottom and 30/60/120 FPS");
 }

 private void CheckInstructions(Game game) {
    string key = InstructionsKey(game);
    bool seen = PlayerPrefs.HasKey(key);
    int previous = PlayerPrefs.GetInt(key);
    try {
        PlayerPrefs.DeleteKey(key);
        StartGame(game);
        if(!GameplayPaused || !PlayerPrefs.HasKey(key) || gameOverlay == null || gameOverlay.name != "Game instructions")
            throw new Exception("First visit did not show instructions for " + game);
        Canvas.ForceUpdateCanvases();
        var rules = gameOverlay.GetComponentsInChildren<Text>().Single(t => t.name == "Instructions");
        var close = gameOverlay.GetComponentsInChildren<Button>().Single(b => b.name == "Close rules");
        if(string.IsNullOrWhiteSpace(rules.text) || rules.rectTransform.rect.height + 1 < rules.preferredHeight || !close.IsInteractable())
            throw new Exception("Unreadable instructions for " + game);
        close.onClick.Invoke();
        if(GameplayPaused || !page.GetComponent<CanvasGroup>().blocksRaycasts)
            throw new Exception("Input still blocked after closing instructions for " + game);

        Home();
        StartGame(game);
        if(GameplayPaused) throw new Exception("Instructions repeated for " + game);
        gameToolbar.GetComponentsInChildren<Button>().Single(b => b.name == "How to play").onClick.Invoke();
        if(gameOverlay == null || gameOverlay.name != "Game instructions")
            throw new Exception("Info button failed for " + game);
        CloseGameOverlay();
    } finally {
        if(seen) PlayerPrefs.SetInt(key, previous);
        else PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }
 }

 public bool CheckRules(Game game) {
    if(LoadArt("Pocket/Home/"+game)==null)throw new Exception("Missing Home artwork for "+game);
    CheckInstructions(game);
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
        if(score!=3 || Mathf.Abs(wellX-startX-40)>=.01f) return false;
        BeginLevel(game,0,719);
        Canvas.ForceUpdateCanvases();
        CheckWellControls();
        return true;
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
