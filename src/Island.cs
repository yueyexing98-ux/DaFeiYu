using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pulse {
    partial class Face {
        public bool Island {get;private set;}
        readonly Fishery sea;
        Fishery.Ledger book {get{return sea.State;}}
        int page,landed=-1,landingSerial,chosen,specimenOffset;
        Fishery.Specimen landingSize;
        // FIFO sales can remove an in-flight specimen while the creel is open.
        // A simultaneous auto catch can also change LastFish before landing.
        bool LandingInStock {get{return cast==Cast.Won && landed>=0 &&
            landingSerial>book.Caught[landed]-book.Bag[landed];}}
        int SpecimenCount {get{return book.Measured[chosen]>0?book.Bag[chosen]:0;}}
        static readonly Rect NewerFish=new Rect(20,371,31,28),OlderFish=new Rect(260,371,31,28);
        enum Cast {Ready,Wait,Bite,Won,Eating}
        Cast cast;
        double castStart,toastEnd,retryAfter;
        string toast="";
        double elapsed {get{return Now-castStart;}}
#if !VERIFY
        const long reelTimeSkip=0;
#endif
        long FishingUtc {get{return SampleTime.HasValue?630000000000000000L+reelTimeSkip+(long)(Now*TimeSpan.TicksPerSecond):DateTime.UtcNow.Ticks;}}
        // Panels float above the deck. Only a scene change or hiding the
        // widget takes the main rod out of the water.
        bool hostActive=true;
        bool OnDeck {get{return hostActive && Island && !InCabin && !Returning;}}
        bool Fishing {get{return OnDeck && book.PausedAt==0 && book.Pending>0;}}
        static string TimeLeft(long ticks){
            long s=(Math.Max(0,ticks)+TimeSpan.TicksPerSecond-1)/TimeSpan.TicksPerSecond;
            if(s>=360000)return (s/3600)+"h";
            return (s>=3600?(s/3600)+":":"")+(s/60%60).ToString("00")+":"+(s%60).ToString("00");
        }
        bool MealActive {get{return sea.ActiveAt(FishingUtc);}}
        string FishingTime {get{return TimeLeft(sea.RemainingAt(FishingUtc));}}
        public int IslandDelay {get{return Returning || Entering || RiceFalling?20:InCabin?(SternOnly || VisibleSeascape?33:98):
            cast==Cast.Ready || cast==Cast.Wait && elapsed>1.4?42:25;}}
        internal double CurrentCastStart {get{return castStart;}}
        internal bool PanelDirty;
        internal void SetHostActive(bool active){
            hostActive=active;
            if(!active)PauseOffDeck();
            else CheckFishing();
        }
        void PauseOffDeck(){
            if(book.PausedAt!=0 || book.Pending==0 && !MealActive)return;
            if(!sea.PauseMain(FishingUtc)){retryAfter=Now+5;Hint("主竿暂停保存失败，稍后重试");}
        }
        void ResumeOnDeck(){
            if(!sea.ResumeMain(FishingUtc)){
                retryAfter=Now+5;Notice("主竿恢复失败，稍后重试");return;
            }
            ResetCast();DelayCast(0);
        }
        public void CheckFishing(){
            if(!OnDeck){if(Now>=retryAfter)PauseOffDeck();return;}
            if(book.PausedAt!=0 && Now>=retryAfter)ResumeOnDeck();
            if(!Fishing || FishingUtc<book.Next || Now<retryAfter)return;
            int n=sea.Settle(FishingUtc);
            if(n<0){retryAfter=Now+5;Notice("存档写入失败，稍后重试");return;}
            if(n==0)return;
            PanelDirty=true;
            if(Island && !InCabin && cast!=Cast.Eating){
                landed=book.LastFish;
                landingSerial=book.Caught[landed];landingSize=book.InBasket(landed);
                if(AtLake){chosen=landed;specimenOffset=0;}
                cast=Cast.Won;castStart=Now;distraction=Distraction.None;
            }
            Invalidate();
        }
        bool FeedAndFish(){
            CheckFishing();
            bool ok=sea.Eat(Earned,FishingUtc,!OnDeck);
            if(ok)Invalidate();
            return ok;
        }
        public bool AutoFeed=true;
        bool mealWaiting;
        void BeginDeckMeal(bool fromCursor=false){
            handOffPending=fromCursor;ResetCast();cast=Cast.Eating;mealWaiting=false;PanelDirty=true;
            if(MotionStarted!=null)MotionStarted();
        }
        bool CanShowMeal {get{return !Busy && cast!=Cast.Won && cast!=Cast.Bite &&
            (!Fishing || book.Next-FishingUtc>(2.8+BiteLead)*TimeSpan.TicksPerSecond);}}
        // A paid queue resumes before automatic feeding can debit another bowl.
        internal bool DineOnDeck(){
            if(!AutoFeed || HoldingBowl || !OnDeck || Switching || Busy || cast==Cast.Won || Data==null ||
               sea.Damaged || Now<retryAfter || !HasFood || MealActive)return false;
            CheckFishing();
            if(Fishing || cast==Cast.Won || Now<retryAfter)return false;
            if(!FeedAndFish()){
                retryAfter=Now+10;Notice("保存失败，稍后重试");return false;
            }
            BeginDeckMeal();return true;
        }
        static readonly string[] sections={"鱼筐","钓竿","图鉴","船厂"};
        static readonly string[] tones={"414F62","206351","245F8E","734885","944B19"};
        static readonly string[] washes={"E2E4E1","D3EADE","D8E8F2","EADFEA","F8E0B7"};
        int BagRank {get{return Fishery.Rank[chosen];}}
        long FishCount {get{return book.Bag.Sum(n=>(long)n);}}
        const int PageSize=9;
        bool History {get{return page==3;}}
        bool FishPage {get{return page==1 || History;}}
        int bagPage,pageCount,rankFilter=-1;
        int[] CatchList=new int[0];
        Fishery.Ledger shownBook;
        void ReadCreel(int target=-1){
            if(target<0 && shownBook==book)return;
            if(target>=0 || shownBook==null)specimenOffset=0;
            else if(specimenOffset>0){
                // Keep a manually selected specimen on screen when a rod
                // adds another catch, including a fish of the same species.
                specimenOffset+=Math.Max(0,book.Caught[chosen]-shownBook.Caught[chosen]);
            }
            shownBook=book;
            bool filtered=History && rankFilter>=0;
            var pool=filtered?Fishery.Pools[rankFilter]:Enumerable.Range(0,Fishery.Count);
            var ids=pool.Where(i=>(History?book.Caught[i]:book.Bag[i])>0)
                .OrderByDescending(i=>!filtered && i==book.LastFish)
                .ThenByDescending(i=>History && !filtered?book.Caught[i]:0)
                .ThenByDescending(i=>Fishery.Rank[i]).ThenBy(i=>i).ToArray();
            pageCount=Math.Max(1,(ids.Length+PageSize-1)/PageSize);
            int index=Array.IndexOf(ids,chosen);
            bagPage=Math.Min(pageCount-1,target>=0?target:index>=0?index/PageSize:bagPage);
            CatchList=ids.Skip(bagPage*PageSize).Take(PageSize).ToArray();
            if(target>=0 || !CatchList.Contains(chosen)){chosen=CatchList.FirstOrDefault();specimenOffset=0;}
            specimenOffset=Math.Max(0,Math.Min(specimenOffset,SpecimenCount-1));
        }
        public bool AtLake {get{return Island && page==0;}}
        static readonly Rect StockTab=new Rect(17,63,66,32);
        static Rect RankTab(int i){return new Rect(86+i*77,63,75,32);}
        Rect CatchCell(int i){
            int rows=Math.Max(2,(CatchList.Length+2)/3);
            double height=(pageCount>1?201.0:228)/rows;
            return new Rect(19+(i%3)*150,102+(i/3)*height+(CatchList.Length<=3?45:0),150,height);
        }
        static Rect SellButton(Rect r){return new Rect(r.Right-49,r.Bottom-27.2,44,23);}
        static readonly Rect SellAll=new Rect(303,350,161,44);
        static Rect TabButton(int i){return new Rect(19+66*i,12,65,44);}
        public void OpenSea() {
            StartWalk();
            Mini=false;Details=false;Overlay="";Island=true;page=0;returnStart=-10;ClearTools();hint="";toast="";Hover=new Point(-1,-1);
            EndTrial();if(OnDeck)ResumeOnDeck();else PauseOffDeck();
            chosen=book.LastFish>=0 && book.Bag[book.LastFish]>0?book.LastFish:Array.FindIndex(book.Bag,n=>n>0);
            if(chosen<0)chosen=0;
        }
        public void CloseSea(){
            CancelBucket();mealWaiting=false;
            bool room=InCabin;
            if(ChairActive)BlendFromCurrent(.46);
            ClearChair();
            ClearTools();Island=false;ResetCast();hint="";PauseOffDeck();
            if(!room)EndTrial();
        }
        void ResetCast(){if(deckTap)ClearPat();cast=Fishing?Cast.Wait:Cast.Ready;landed=-1;castStart=Now;retryAfter=0;ResetThought();}
        void DelayCast(double seconds){
            if(cast!=Cast.Wait)return;
            // A resumed line may have an imminent bite. Keep it in the water.
            bool clear=book.Next-FishingUtc>(CastEnd+seconds+BiteLead)*TimeSpan.TicksPerSecond;
            castStart=Now+(clear?seconds:-CastEnd);
        }
        void Notice(string message){toast=message;toastEnd=Now+2.1;PanelDirty=true;Invalidate();}
        const double BiteLead=1.45;
        void TickCast(){
            CheckFishing();
            if(cast==Cast.Eating && elapsed>=2.7 || cast==Cast.Won && elapsed>=3.25)ResetCast();
            if(cast==Cast.Wait && Fishing && book.Next-FishingUtc<=TimeSpan.TicksPerSecond*BiteLead)cast=Cast.Bite;
            if(mealWaiting && AtLake && !Returning && CanShowMeal)BeginDeckMeal();
            WaitForBite();
            if(toast!="" && Now>toastEnd){toast="";PanelDirty=true;}
        }
        bool Busy {get{return cast==Cast.Eating;}}
        public string DeckTarget(Point p){
            if(!Island || InCabin || Returning)return "";
            p=Unmirror(p);
            if(new Rect(CreelX-45,CreelY-14,90,46).Contains(p) ||
                (new Rect(CreelX-36,CreelY-44,72,30).Contains(p) && FishCount>=4 &&
                 p.Y>=CreelY-18-Math.Min(CreelSlots,FishCount)*.52))return "creel";
            if(new Rect(4,158,50,79).Contains(p))return "bucket";
            return "";
        }
        public string SwitchTarget(Point p){
            string target=DeckTarget(p);
            if((target=="creel" && page==1) || (target=="bucket" && bucketMenu))return "";
            if(InCabin && FishingArrow.Contains(p))return "tab0";
            return target;
        }
        static readonly Rect PrevFish=new Rect(151,304,49,29),NextFish=new Rect(288,304,49,29);
        string IslandHit(){
            if(Travelling)return CanGoBack && FishingArrow.Contains(Hover)?"walkBack":"";
            if(page==0 && !ToolsOpen && FishingArrow.Contains(Hover))return "tab4";
            if(page==0)return !ToolsOpen && !Corner.Contains(Hover)?DeckTarget(Hover):QuickHit();
            if(page==4)return RoomHit();
            if(Hover.Y<60 && Hover.X>436)return "tab0";
            for(int i=0;i<sections.Length;i++)if(TabButton(i).Contains(Hover))return "tab"+(i==3?5:i+1);
            if(page==5)return FleetHit();
            if(FishPage) {
                if(History && StockTab.Contains(Hover))return "tab3";
                ReadCreel();
                if(bagPage>0 && PrevFish.Contains(Hover))return "prev";
                if(bagPage+1<pageCount && NextFish.Contains(Hover))return "next";
                if(History)for(int i=0;i<Fishery.Pools.Length;i++)if(RankTab(i).Contains(Hover))return "rank"+i;
                for(int i=0;i<CatchList.Length;i++){
                    Rect cell=CatchCell(i);
                    if(!cell.Contains(Hover))continue;
                    int id=CatchList[i];
                    if(!History && book.Bag[id]>0 && SellButton(cell).Contains(Hover))return "sell"+id;
                    return "fish"+id;
                }
                if(!History && FishCount>0 && SellAll.Contains(Hover))return "all";
                if(!History && SpecimenCount>1 && PanelNotice==""){
                    if(specimenOffset>0 && NewerFish.Contains(Hover))return "newerFish";
                    if(specimenOffset<SpecimenCount-1 && OlderFish.Contains(Hover))return "olderFish";
                }
            } else if(page==2)return ShopHit();
            return "";
        }
        public void IslandAction(string key) {
            if(Island && key=="walkBack"){WalkBack();return;}
            if(!Island || Travelling || string.IsNullOrEmpty(key))return;
            if(key.StartsWith("rank") && (!History || key.Length!=5 || key[4]<'0' || key[4]>'4'))return;
            TickCast();Invalidate();toast="";PanelDirty=true;
            if(key=="autoFeed" && AtLake){AutoFeed=!AutoFeed;WakeUI();return;}
            if(FurnitureAction(key))return;
            if(key=="port"){ToggleWindow();return;}
            if(key=="prevRoom" || key=="nextRoom"){WalkToRoom(key=="prevRoom"?-1:1);return;}
            QuickOpen=false;
            bucketMenu=key=="bucket" && AtLake;
            if(bucketMenu){ShowFeedButton();return;}
            if(key=="creel")key="tab1";
            if(FishPage && (key=="prev" || key=="next")){
                ReadCreel(bagPage+(key=="prev"?-1:1));return;
            }
            if(key.StartsWith("tab")){
                int p=int.Parse(key.Substring(3));
                if(p!=page && p>=0 && p<=5){
                    if(AtLake && p>=1 && p!=4)
                        fishAnchor=DeckTarget(Hover)=="creel"?Hover:new Point(FishLeft?RoomWidth-CreelX:CreelX,CreelY);
                    if(p==4){PauseOffDeck();mealWaiting=false;CancelBucket();EndTrial();nextIdle+=EntryEnd;EnterCabin();}
                    bool leaving=page==4 && p==0;
                    if(leaving){StartWalk();StartDeparture();}
                    if(page==4 || p==4)ResetCast();
                    page=p;
                    if(p==0){
                        returnStart=leaving?Now:-10;
                        if(leaving)DelayCast(SternOnly?SternTime:ExitEnd);
                    }
                    if((leaving || p==4) && MotionStarted!=null)MotionStarted();
                }
                previewHull=0;
                if(FishPage){rankFilter=-1;ReadCreel(0);}
                return;
            }
            if(History && key.StartsWith("rank")){rankFilter=key[4]-'0';ReadCreel(0);return;}
            if(page==4)return;
            if(sea.Damaged){Notice("存档读取失败，已暂停交易");return;}
            if(page==5 && FleetAction(key))return;
            if(page==2 && ShopAction(key))return;
            if(page==1 && (key=="olderFish" || key=="newerFish")){
                specimenOffset=Math.Max(0,Math.Min(SpecimenCount-1,specimenOffset+(key=="olderFish"?1:-1)));
                return;
            }
            if(key.StartsWith("fish") && FishPage){chosen=int.Parse(key.Substring(4));specimenOffset=0;return;}
            if((key.StartsWith("sell") || key=="all") && page==1){
                int id=-1;
                if(key!="all" && (!int.TryParse(key.Substring(4),out id) || !CatchList.Contains(id)))return;
                if(id>=0)chosen=id;
                specimenOffset=0;
                if(id<0?sea.Value==0:book.Bag[id]==0){Notice("鱼筐里还没有"+(id<0?"鱼":Fishery.Species[id]));return;}
                long paid=sea.Sell(id);
                if(paid>0){
                    Sound(Cue.Sale);
                    Notice("售出"+(id<0?"全部鱼获":Fishery.Species[id])+"   +"+paid+" 金币");
                }else Notice("未能保存，鱼获已退回");
                return;
            }
        }

        const string seaInk=UiInk,seaSoft=UiSoft,accent=UiRust;
        void Coin(double x,double y,double r){Emblem(Symbol.Coin,x,y,2.36*r);}
        void Button(Rect r,string key,string title,bool primary,bool enabled=true){
            bool hot=Hit()==key && enabled;
            KeyCap(r,primary && enabled,hot,14.3);
            Text(title,r.X+r.Width*.5,r.Y+r.Height*.5-.77,13,
                !enabled?UiSoft:primary?UiCream:UiInk,bold,.5);
        }
        void DrawIsland(){
            if(page!=4){
                if(Returning){
                    double t=RouteTime(returnStart);
                    if(SternOnly)SternView(true,t);
                    else {ShipView(true,t);Blackout(t,ExitBlack);}
                    return;
                }
                if(FishLeft)g.PushTransform(new ScaleTransform(-1,1,163,0));
                PushBoatMotion();
                DrawLake();
                g.Pop();
                if(FishLeft)g.Pop();
                DrawFishingClock();
                return;
            }
            CabinStage();
        }
        void IslandPanel(){
            Paper(new Rect(7,6,474,High-17),21);
            if(FishPage)FishBag();
            else if(page==5)FleetPanel();
            else Shops();
            Navigation();
            if(PanelNotice!="" && (!FishPage || CatchList.Length==0))
                Bubble(PanelNotice,244,FishPage?290:page==2?75:page==5?244:370);
        }
        string PanelNotice {get{return sea.Damaged?"存档异常，已保护原文件":toast;}}
        void Navigation(){
            string hit=Hit();
            for(int i=0;i<sections.Length;i++)
                UiTab(TabButton(i),sections[i],page==(i==3?5:i+1),hit=="tab"+(i==3?5:i+1));
            Coin(360,34,9.2);
            Text(Short(book.Coins),374,34,14,accent,bold);
            UiClose(458,34,hit=="tab0");
            UiDivider(23,57,465);
        }
        void CreelFilters(string hit){
            bool all=rankFilter<0;
            bool focus=History && hit=="tab3";
            if(all || focus)Inlay(new Rect(19,64,64,29),all,focus);
            string status=History?"全部 "+book.Caught.Count(v=>v>0)+"/"+Fishery.Count:"库存 "+Short(FishCount);
            FitLabel(status,51,78.3,12,53,all?UiSea:seaSoft,all?bold:cn,.5);
            if(!History)return;
            for(int j=0;j<Fishery.Pools.Length;j++){
                var r=RankTab(j);
                bool active=rankFilter==j,hot=hit=="rank"+j;
                if(active || hot)Box(r.X+1,65,r.Width-2,28,9,B(active?washes[j]:"F4DFC3"),active?tones[j]:null);
                var pool=Fishery.Pools[j];
                Text(Fishery.RankNames[j],r.X+8,79,12,tones[j],active?bold:cn);
                Text(pool.Count(id=>book.Caught[id]>0)+"/"+pool.Length,r.Right-7,79.5,11.5,active?tones[j]:seaSoft,medium,1);
            }
        }
        void CreelPager(string hit){
            if(pageCount<=1)return;
            for(int i=0;i<2;i++){
                bool next=i==1;
                if(next?bagPage+1==pageCount:bagPage==0)continue;
                double x=next?312:175;
                Stud(x,318,22.4,next?Symbol.Next:Symbol.Previous,hit==(next?"next":"prev"));
            }
            Text((bagPage+1)+" / "+pageCount,244,318,12,seaSoft,medium,.5);
        }
        static readonly Lazy<Rect>[] silhouettes=Enumerable.Range(0,Fishery.Count)
            .Select(id=>new Lazy<Rect>(()=>MeasureFishArt(id))).ToArray();
        // Normalize the visible fish, not the varying transparent margins of
        // the original plates. The result is cached in units of image width.
        static Rect FishBounds(int id){return silhouettes[id].Value;}
        static Rect MeasureFishArt(int id){
            var image=FishArt(id);
            if(image.Format!=PixelFormats.Bgra32 && image.Format!=PixelFormats.Pbgra32)
                image=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
            int w=image.PixelWidth,h=image.PixelHeight;
            var pixels=new uint[w*h];
            image.CopyPixels(pixels,w*4,0);
            var bounds=Rect.Empty;
            for(int i=0;i<pixels.Length;i++){
                if((pixels[i]>>24)<48)continue;
                var p=new Point((i%w+.5-w*.5)/w,(i/w+.5-h*.5)/w);
                bounds.Union(p);
            }
            if(bounds.IsEmpty || bounds.Width<=0 || bounds.Height<=0)bounds=new Rect(-.5,-.333,1,.666);
            return bounds;
        }
        void CatchCard(int slot,string hit){
            int id=CatchList[slot],rank=Fishery.Rank[id];
            var r=CatchCell(slot);
            bool sale=!History && book.Bag[id]>0;
            bool selected=chosen==id,selling=hit=="sell"+id;
            UiTile(new Rect(r.X+2,r.Y+2,r.Width-4,r.Height-4),11,selected,hit=="fish"+id || selling);
            int quantity=History?book.Caught[id]:book.Bag[id];
            double h=r.Height-35,cy=r.Y+6+h*.5;
            string count="×"+Short(quantity);
            double span=Math.Min(106,122-6.2*count.Length);
            double cx=r.X+12+span*.5;
            var shape=FishBounds(id);
            double w=Math.Min(span/shape.Width,h/shape.Height);
            Oval(cx,cy+h*.5,Math.Min(.35*span,w*.35),1.37,"2370664D");
            double bob=hit=="fish"+id?-.85*KeyLift:0;
            FishIcon(id,cx-w*(shape.X+shape.Width*.5),cy+bob-w*(shape.Y+shape.Height*.5),w);
            Text(count,r.Right-10,r.Y+14,11.5,seaSoft,medium,1);
            double labelY=r.Bottom-17.1;
            string name=Fishery.Species[id];
            double size=sale?Math.Min(12.75,86.0/name.Length):13;
            Text(name,sale?r.X+10:r.X+75,labelY,size,tones[rank],selected?bold:cn,sale?0:.5);
            if(sale){
                var b=SellButton(r);
                Plate(selling?4:9,new Rect(b.X-.43,b.Y-1.25,b.Width-2,b.Height-1.72),9.4);
                Text("售卖",b.X+21,labelY-1.15,12.1,selling?UiCream:UiSea,bold,.5);
            }
        }
        void CatchSummary(string hit){
            int rank=BagRank;
            UiDivider(23,336,465);
            Box(25,347,41,21,7,B(washes[rank]));
            Text(Fishery.RankNames[rank],45.5,357.5,12,tones[rank],bold,.5);
            string name=(Fishery.Cetacean(chosen)?"鲸类 · ":"")+Fishery.Species[chosen];
            FitLabel(name,74,357.5,14,135,tones[rank],bold);
            if(History){
                string records=book.Measured[chosen]==0?"旧鱼获暂无尺寸记录":
                    "最长 "+Fishery.Specimen.LengthText(book.LongestMm[chosen])+"      最重 "+Fishery.Specimen.MassText(book.HeaviestG[chosen]);
                FitLabel(records,26,384,13.5,270,seaInk,medium);
                Text("钓到 "+Short(book.Caught[chosen])+" 条",462,357.5,12,seaSoft,cn,1);
                FitLabel("累计 "+Exact(book.Caught.Sum(n=>(long)n))+" 条",462,383,13.5,150,accent,bold,1);
                return;
            }
            Text("单价 "+sea.UnitPrice(chosen)+" 金币",287,357.5,12,seaSoft,medium,1);
            if(PanelNotice!="")FitLabel(PanelNotice,26,384,12.3,263,sea.Damaged?UiRust:UiSea,medium);
            else if(SpecimenCount==0){
                FitLabel("旧鱼获暂无尺寸记录",26,384,12,265,seaSoft,cn);
            }else{
                int count=SpecimenCount;
                var specimen=book.InBasket(chosen,specimenOffset);
                string position=count==1?"":(specimenOffset+1)+" / "+count+"    ";
                FitLabel(position+(specimen.Known?specimen.Label:"旧鱼获暂无尺寸记录"),155,384,12.35,205,seaInk,medium,.5);
                if(specimenOffset>0)Stud(35,384,21.4,Symbol.Previous,hit=="newerFish");
                if(specimenOffset+1<count)Stud(276,384,21.4,Symbol.Next,hit=="olderFish");
            }
            long amount=sea.Value;
            KeyCap(SellAll,amount>0,hit=="all",15);
            string price="+"+Short(amount);
            double start=SellAll.Left+(SellAll.Width-86-price.Length*6.5)*.5;
            Text("整筐售卖",start,372,13.5,amount>0?UiCream:seaSoft,bold);
            Coin(start+73,372,7.2);
            Text(price,start+86,372,13,amount>0?UiSun:seaSoft,bold);
        }
        void FishBag(){
            ReadCreel();
            string hit=Hit();
            CreelFilters(hit);
            if(CatchList.Length==0){
                EmptyCreel();
                Text(History?(rankFilter<0?"还没有钓到鱼":"还没有钓到这个等级的鱼"):"鱼筐还是空的",244,222,16,seaInk,bold,.5);
                return;
            }
            for(int slot=0;slot<CatchList.Length;slot++)CatchCard(slot,hit);
            CreelPager(hit);
            CatchSummary(hit);
        }
        // The shop shows the marginal odds of one catch, including the
        // shuffled premium position and the long-run pity distribution.
        static readonly string[][] rodOdds=Enumerable.Range(0,Fishery.Rods.Length)
            .Select(rod=>Fishery.ExpectedCounts(rod).Select(n=>(100*n/Fishery.PerMeal)
                .ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"%").ToArray()).ToArray();
        void Shops(){
            if(PanelNotice==""){
                Text("每条概率",73,74,12,UiSoft,medium,.5);
                for(int rank=0;rank<Fishery.RankNames.Length;rank++)
                    Text(Fishery.RankNames[rank],147+42*rank,74,12.2,tones[rank],bold,.5);
                Text("升级补差价",401,74,12,UiSoft,medium,.5);
            }
            string hit=Hit();
            for(int i=0;i<Fishery.Rods.Length;i++){
                var r=ShopRow(i);double x=r.X,y=r.Y;
                bool selected=book.Rod==i;
                string command=RodCommand(i);
                bool hot=command!="" && hit==command;
                UiTile(new Rect(x,y+1,r.Width,r.Height-2),15,selected,false);
                double cx=x+27,cy=y+23.5;
                Dot(cx,cy,19,selected?"B8D7D0":"F2E7D5");
                At(cx-10,cy+8,.57);DrawPole(new Point(0,0),new Point(45,-34),i,4);g.Pop();
                Text(Fishery.Rods[i],x+53,cy,14.2,selected?accent:seaInk,bold);
                for(int rank=0;rank<rodOdds[i].Length;rank++)
                    FitLabel(rodOdds[i][rank],147+42*rank,cy,12.25,39,tones[rank],medium,.5);
                int price=sea.RodPrice(i);
                var action=RodButton(i);
                if(selected){
                    Emblem(Symbol.Check,x+353,cy,18);
                    Text("已装备",x+368,cy,13.5,UiSea,bold);
                }else if(price>0){
                    bool enough=book.Coins>=price;
                    KeyCap(action,enough,hot,15);
                    Coin(action.X+22,cy,7);
                    Text(price+" 金币",action.X+64,cy,13,enough?UiCream:seaSoft,bold,.5);
                }else Button(action,command,"装备",true);
            }
        }
    }
}
