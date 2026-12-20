using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Pulse {
    sealed partial class Fishery {
        // Append-only IDs: the first nine refer to the original v1/v2 inventory.
        public const int LegacyCount=9;
        public static readonly string[] RankNames={"普通","少见","稀有","史诗","传说"};
        static readonly int[] PreviousMarket={8,12,20,30,40};
        // Stable species ID -> name, rarity, individual sale price.
        static readonly Tuple<string,int,int>[] Catalog={
            Tuple.Create("条纹鲈",0,2), // 0 atlantic-striped-bass
            Tuple.Create("虹鳟",1,6), // 1 steelhead-trout
            Tuple.Create("大西洋鲟",2,20), // 2 atlantic-sturgeon
            Tuple.Create("黑海鲈",0,1), // 3 black-sea-bass
            Tuple.Create("红鲷",1,7), // 4 red-snapper
            Tuple.Create("鲯鳅",2,16), // 5 pacific-mahimahi
            Tuple.Create("月亮鱼",0,2), // 6 opah
            Tuple.Create("黄鳍金枪鱼",1,9), // 7 atlantic-yellowfin-tuna
            Tuple.Create("剑鱼",2,22), // 8 north-atlantic-swordfish
            Tuple.Create("大西洋鲱",0,1), // 9 atlantic-herring
            Tuple.Create("油胡瓜鱼",0,1), // 10 eulachon
            Tuple.Create("太平洋沙丁鱼",0,1), // 11 pacific-sardine
            Tuple.Create("蓝鱼",0,1), // 12 bluefish
            Tuple.Create("大西洋鲑",1,8), // 13 atlantic-salmon
            Tuple.Create("夏鲆",1,5), // 14 summer-flounder
            Tuple.Create("粉红鲑",1,4), // 15 pink-salmon
            Tuple.Create("帝王鲑",2,17), // 16 chinook-salmon
            Tuple.Create("军曹鱼",2,15), // 17 cobia
            Tuple.Create("绿鲟",3,55), // 18 green-sturgeon
            Tuple.Create("短吻鲟",3,49), // 19 shortnose-sturgeon
            Tuple.Create("大齿锯鳐",4,102), // 20 largetooth-sawfish
            Tuple.Create("菱鲷",0,1), // 21 scup
            Tuple.Create("灰鳞鲀",0,1), // 22 gray-triggerfish
            Tuple.Create("朱红笛鲷",0,1), // 23 vermilion-snapper
            Tuple.Create("高体鰤",0,2), // 24 greater-amberjack
            Tuple.Create("黄尾笛鲷",1,5), // 25 yellowtail-snapper
            Tuple.Create("黑石斑鱼",1,8), // 26 black-grouper
            Tuple.Create("金丝平鲉",1,5), // 27 canary-rockfish
            Tuple.Create("红石斑鱼",2,14), // 28 red-grouper
            Tuple.Create("金方头鱼",2,16), // 29 golden-tilefish
            Tuple.Create("黄眼平鲉",3,45), // 30 yelloweye-rockfish
            Tuple.Create("美洲鮟鱇",3,51), // 31 monkfish
            Tuple.Create("路氏双髻鲨",4,112), // 32 scalloped-hammerhead-shark
            Tuple.Create("大西洋鲭",0,1), // 33 atlantic-mackerel
            Tuple.Create("大西洋鳕",0,2), // 34 atlantic-cod
            Tuple.Create("黑线鳕",0,1), // 35 haddock
            Tuple.Create("裸盖鱼",0,2), // 36 sablefish
            Tuple.Create("刺鲅",1,7), // 37 atlantic-wahoo
            Tuple.Create("太平洋大比目鱼",1,9), // 38 pacific-halibut
            Tuple.Create("白斑角鲨",1,6), // 39 atlantic-spiny-dogfish
            Tuple.Create("蓝鳍金枪鱼",2,23), // 40 pacific-bluefin-tuna
            Tuple.Create("短鳍鲭鲨",2,21), // 41 atlantic-shortfin-mako-shark
            Tuple.Create("条纹马林鱼",3,59), // 42 striped-marlin
            Tuple.Create("长尾鲨",3,58), // 43 pacific-common-thresher-shark
            Tuple.Create("蓝马林鱼",4,125), // 44 pacific-blue-marlin
            Tuple.Create("太平洋红鲉",2,11), // 45 pacific-ocean-perch
            Tuple.Create("蓝线方头鱼",2,13), // 46 blueline-tilefish
            Tuple.Create("鲣鱼",2,14), // 47 pacific-skipjack-tuna
            Tuple.Create("黑鳍鲨",3,50), // 48 atlantic-blacktip-shark
            Tuple.Create("铅灰真鲨",3,53), // 49 sandbar-shark
            Tuple.Create("大眼金枪鱼",3,60), // 50 atlantic-bigeye-tuna
            Tuple.Create("长蛇齿单线鱼",3,46), // 51 lingcod
            Tuple.Create("大西洋绵鳚",3,43), // 52 ocean-pout
            Tuple.Create("大耳马鲛",3,47), // 53 king-mackerel
            Tuple.Create("大白鲨",4,132), // 54 white-shark
            Tuple.Create("巨型蝠鲼",4,128), // 55 giant-manta-ray
            Tuple.Create("远洋白鳍鲨",4,107), // 56 oceanic-whitetip-shark
            Tuple.Create("墨西哥湾鲟",4,98), // 57 gulf-sturgeon
            Tuple.Create("大西洋狼鱼",4,92), // 58 atlantic-wolffish
            Tuple.Create("冬鳐",4,88), // 59 winter-skate
            Tuple.Create("小须鲸",2,26),
            Tuple.Create("灰鲸",3,68),
            Tuple.Create("白鲸",3,64),
            Tuple.Create("虎鲸",3,66),
            Tuple.Create("独角鲸",4,138),
            Tuple.Create("座头鲸",4,145),
            Tuple.Create("抹香鲸",4,150),
            Tuple.Create("蓝鲸",4,168),
        };
        // Keep unsold catches at the quote displayed before the rebalance.
        static readonly int[] Market16={7,12,28,6,13,24,8,15,30,5,4,5,6,14,11,10,25,23,55,49,102,5,6,6,8,11,14,11,22,24,45,51,112,5,7,6,7,13,15,12,31,29,59,58,125,19,21,22,50,53,60,46,43,47,132,128,107,98,92,88,34,68,64,66,138,145,150,168};
        public static readonly int Count=Catalog.Length;
        public static readonly string[] Species=Catalog.Select(x=>x.Item1).ToArray();
        public static readonly int[] Rank=Catalog.Select(x=>x.Item2).ToArray();
        public static readonly int[] Price=Catalog.Select(x=>x.Item3).ToArray();
        public static readonly int[][] Pools=Enumerable.Range(0,RankNames.Length)
            .Select(r=>Enumerable.Range(0,Count).Where(i=>Rank[i]==r).ToArray()).ToArray();
        static readonly int[] OldPrice={12,22,48,23,38,76,38,64,128};
        public static readonly string[] Rods={"竹竿","铜竿","铁竿","银竿","金竿","钻石竿"};
        public static readonly int[] RodCost={0,160,460,1000,2100,4200};
        // Read-only placement data from earlier saves.
        public const int LegacyItemCount=24;
        public static readonly int[][] Slots={
            new[]{13,14,15,16},new[]{0,4,5,6},new[]{1,7,8,9},
            new[]{2,10,11,12},new[]{17,18,19,20},new[]{3,21,22,23}
        };
        public static readonly int[] SlotMasks=Slots.Select(row=>row.Sum(i=>1<<i)).ToArray();
        public const int VersionNow=7,WhaleStart=60;
        internal static bool Cetacean(int id){return id>=WhaleStart && id<Count;}
        public const int PerMeal=10;
        // The period is retained for saves written before variable bite times.
        public const long Period=TimeSpan.TicksPerMinute*3;
        public const long Duration=PerMeal*Period;
        public partial class Ledger {
            public long OverflowBowls,Coins,Meals,LegacyMeals,Rebates,Next;
            public int Pending,LastValue,LastFish=-1,Version,PremiumMisses;
            // Null only on import. Newly caught fish never enter this FIFO tranche.
            public int[] Stock16;
            internal void ImportPrices(){
                if(Stock16!=null)return;
                Stock16=new int[Count];
                for(int i=0;i<Count;i++)Stock16[i]=Bag[i]-LegacyBag[i]-PriorBag[i];
            }
            public int[] PriorBag=new int[Count];
            // A zero seed denotes an unmodified fixed-period save. Queuing a
            // meal behind it leaves those already-paid deadlines untouched.
            public long End;
            // A desktop pause moves all deadlines by the same amount. Keep the
            // original seed clock separate so the remaining bites cannot reroll.
            public long PausedAt,PausedTicks;
            public int TimingSeed,FixedPending;
            public int[] Order=new int[10],LegacyBag=new int[Count];
            public int Rod,OwnedRods=1,OwnedItems=0,Placed=0;
            // Retain legacy unlocks only for save compatibility.
            public int Spot=0,OwnedSpots=1;
            public int[] Caught=new int[Count],Bag=new int[Count];
            public bool ExpandOld() {
                if(Bag==null || Caught==null || Bag.Length!=LegacyCount || Caught.Length!=LegacyCount ||
                    LastFish>=LegacyCount || (Version==2 && (LegacyBag==null || LegacyBag.Length!=LegacyCount ||
                    Order==null || Order.Length!=PerMeal || Order.Any(x=>x<0 || x>3))))return false;
                Array.Resize(ref Bag,Count);Array.Resize(ref Caught,Count);Array.Resize(ref LegacyBag,Count);
                if(Version==2){
                    // Preserve the old variable slots for the last partially completed bowl only.
                    for(int i=0;i<Order.Length;i++)if(Order[i]==3)Order[i]=5;
                }
                return UpgradeMarket();
            }
            public bool ExpandV3(){
                const int previousCount=45;
                if(Version!=3 || Bag==null || Bag.Length!=previousCount || Caught==null ||
                    Caught.Length!=previousCount || LegacyBag==null || LegacyBag.Length!=previousCount ||
                    LastFish>=previousCount)return false;
                Array.Resize(ref Bag,Count);Array.Resize(ref Caught,Count);Array.Resize(ref LegacyBag,Count);
                return UpgradeMarket();
            }
            internal bool ExpandV4(){
                if(Version!=4 || LastFish>=WhaleStart || Bag==null || Caught==null || LegacyBag==null)return false;
                // Missing arrays in a minimal legacy file use the current
                // initializer. Only an all-zero extension may have this size.
                foreach(var values in new[]{Bag,Caught,LegacyBag})
                    if(values.Length!=WhaleStart && (values.Length!=Count || values.Skip(WhaleStart).Any(x=>x!=0)))return false;
                Array.Resize(ref Bag,Count);Array.Resize(ref Caught,Count);Array.Resize(ref LegacyBag,Count);
                return UpgradeMarket();
            }
            internal bool UpgradeMarket(){
                if(!Valid() || LegacyBag==null || LegacyBag.Length!=Count)return false;
                // Give existing boats and paid cradles their matching licenses.
                if(HullTier<1 || HullTier>4 || AutoRods<0 || AutoRods>2)return false;
                UnlockedHull=Math.Max(HullTier,2+AutoRods);
                PremiumMisses=0;
                PriorBag=new int[Count];
                for(int i=0;i<Count;i++){
                    if(LegacyBag[i]<0 || LegacyBag[i]>Bag[i])return false;
                    if(PreviousMarket[Rank[i]]>Market16[i])PriorBag[i]=Bag[i]-LegacyBag[i];
                }
                ImportPrices();
                return ConvertRods();
            }
            public bool Valid() {
                return Coins>=0 && Meals>=0 && Rod>=0 && Rod<Rods.Length && OwnedRods>0 && OwnedRods<(1<<Rods.Length) && Spot>=0 && Spot<3 &&
                    (OwnedRods & 1)!=0 && (OwnedSpots & 1)!=0 && (OwnedRods & (1<<Rod))!=0 &&
                    (OwnedSpots & (1<<Spot))!=0 && (Placed & ~OwnedItems)==0 &&
                    Bag!=null && Caught!=null && Bag.Length==Count && Caught.Length==Count &&
                    Enumerable.Range(0,Count).All(i=>Bag[i]>=0 && Caught[i]>=Bag[i]);
            }
            internal long EndsAt {
                get{return TimingSeed!=0?End:Pending==0?0:Next+(Pending-1L)*Period;}
            }
            bool TimingReady(){
                if(PausedTicks<0 || PausedTicks>DateTime.MaxValue.Ticks || PausedAt<0 ||
                    PausedAt>0 && PausedAt>=EndsAt)return false;
                if(Pending<0 || Pending>10000000 || (Pending==0?Next!=0:Next<=0))return false;
                if(TimingSeed==0)return End==0 && FixedPending==0 &&
                    (Pending==0 || Next<=DateTime.MaxValue.Ticks-(Pending-1L)*Period);
                if(TimingSeed<0 || End<Duration || End>DateTime.MaxValue.Ticks ||
                   FixedPending<0 || FixedPending>Pending)return false;
                if(FixedPending>0)return (Pending-FixedPending)%PerMeal==0 &&
                    Next==End-(Pending-1L)*Period;
                if(Pending==0)return true;
                return End>=((Pending-1)/PerMeal+1)*Duration && Next==BiteTime(this);
            }
            public bool Ready() {
                return Valid() && OverflowBowls>=0 && FleetReady() && MeasurementReady() && Version==VersionNow && (OwnedItems>>LegacyItemCount)==0 &&
                    SlotMasks.All(mask=>{int bits=Placed & mask;return (bits & (bits-1))==0;}) &&
                    PremiumMisses>=0 && PremiumMisses<PremiumLimit && PriorBag!=null && PriorBag.Length==Count &&
                    LegacyMeals>=0 && LegacyMeals<=Meals && Meals<=long.MaxValue/PerMeal &&
                    Rebates>=0 && Rebates<=LegacyMeals && TimingReady() &&
                    LastFish>=-1 && LastFish<Count && Order!=null && Order.Length==10 &&
                    Order.All(i=>i>=0 && i<=5) && LegacyBag!=null && LegacyBag.Length==Count &&
                    (Stock16==null || Stock16.Length==Count) &&
                    Enumerable.Range(0,Count).All(i=>LegacyBag[i]>=0 && LegacyBag[i]<=Bag[i] && (i<LegacyCount || LegacyBag[i]==0) &&
                        PriorBag[i]>=0 && PriorBag[i]<=Bag[i]-LegacyBag[i] && (PriorBag[i]==0 || PreviousMarket[Rank[i]]>Market16[i]) &&
                        (Stock16==null || (Stock16[i]>=0 && Stock16[i]<=Bag[i]-LegacyBag[i]-PriorBag[i])));
            }
            public Ledger Copy() {
                var next=(Ledger)MemberwiseClone();
                if(Stock16!=null)next.Stock16=(int[])Stock16.Clone();
                next.PriorBag=(int[])PriorBag.Clone();next.LegacyBag=(int[])LegacyBag.Clone();next.Order=(int[])Order.Clone();
                next.Caught=(int[])Caught.Clone(); next.Bag=(int[])Bag.Clone();
                next.CopyFleet();next.CopyMeasurements();return next;
            }
        }
        readonly string folder,path;
        readonly JavaScriptSerializer json=new JavaScriptSerializer();
        readonly Random random,clock;
        public Ledger State {get;private set;}
        public bool Damaged {get;private set;}
        public Fishery(string folder,int? seed=null) {
            this.folder=folder;random=seed.HasValue?new Random(seed.Value):new Random();
            clock=new Random((seed??Environment.TickCount)^0x401385ba);
            sizeSeed=new Random((seed??Guid.NewGuid().GetHashCode())^0x0308EED1).Next(1,int.MaxValue);
            // Never import old trial catches, coins or queued meals into a player's save.
            string prefix=Path.Combine(folder,"island-");
            path=prefix+"v"+VersionNow+".json";
            State=new Ledger{Version=VersionNow,Stock16=new int[Count]};
            try {
                if(File.Exists(path)){
                    var current=json.Deserialize<Ledger>(File.ReadAllText(path));
                    if(current==null || !current.Ready())throw new InvalidDataException();
                    current.ImportPrices();State=current;return;
                }
                // Earlier files stay intact. Migrate on the first successful transaction.
                if(File.Exists(prefix+"v6.json")){
                    var old6=ReadLegacy(prefix+"v6.json");
                    if(old6.Version!=6 || !old6.ConvertRods())throw new InvalidDataException();
                    old6.ImportPrices();State=old6;return;
                }
                if(File.Exists(prefix+"v5.json")){
                    var previous5=ReadLegacy(prefix+"v5.json");
                    if(previous5==null || previous5.Version!=5 || !previous5.UpgradeMarket())throw new InvalidDataException();
                    State=previous5;return;
                }
                if(File.Exists(prefix+"v4.json")){
                    var previous4=ReadLegacy(prefix+"v4.json");
                    if(previous4==null || !previous4.ExpandV4())throw new InvalidDataException();
                    State=previous4;return;
                }
                if(File.Exists(prefix+"v3.json")){
                    var previous3=ReadLegacy(prefix+"v3.json");
                    if(previous3==null || !previous3.ExpandV3())throw new InvalidDataException();
                    State=previous3;return;
                }
                if(File.Exists(prefix+"v2.json")){
                    var v2=ReadLegacy(prefix+"v2.json");
                    if(v2==null || v2.Version!=2 || !v2.ExpandOld())throw new InvalidDataException();
                    State=v2;return;
                }
                var previous=prefix+"v1.json";
                var old=File.Exists(previous)?ReadLegacy(previous):new Ledger();
                if(old==null || (File.Exists(previous)?!old.ExpandOld():!old.Valid()))throw new InvalidDataException();
                string fed=Path.Combine(folder,"fed-v1.txt");
                old.Meals=File.Exists(fed)?long.Parse(File.ReadAllText(fed).Trim()):0;
                old.LegacyMeals=old.Meals;
                long leftover=Math.Max(0,old.Meals*3-old.Caught.Sum(n=>(long)n));
                old.Rebates=(leftover+2)/3;
                old.LegacyBag=(int[])old.Bag.Clone();Array.Clear(old.PriorBag,0,Count);
                if(!File.Exists(previous)){old.HullTier=old.UnlockedHull=1;}
                old.Version=VersionNow;
                if(!old.Ready())throw new InvalidDataException();
                old.ImportPrices();State=old;
            } catch(Exception) {Damaged=true;}
        }
        bool Save(Ledger next) {
            if(Damaged || !next.Ready())return false;
            try {
                Directory.CreateDirectory(folder);
                File.WriteAllText(path+".new",json.Serialize(next));
                if(File.Exists(path))File.Replace(path+".new",path,path+".bak",true);
                else File.Move(path+".new",path);
                State=next;return true;
            } catch(Exception){return false;}
        }
        public const long BowlLimit=999999;
        long Available(long earned) {
            if(Damaged || earned<=0)return 0;
            long unused=Math.Max(0,earned-State.LegacyMeals*10);
            return Math.Max(0,unused-(State.Meals-State.LegacyMeals)-State.OverflowBowls+State.Rebates);
        }
        public long Left(long earned){return Math.Min(BowlLimit,Available(earned));}
        // A full bucket cannot build an invisible reserve behind the counter.
        internal bool LimitRice(long earned){
            long surplus=Available(earned)-BowlLimit;
            if(surplus<=0)return true;
            var next=State.Copy();
            next.OverflowBowls+=surplus;
            return Save(next);
        }
        // Each bowl has an independent UTC anchor. Its seed fixes all ten
        // deadlines across pauses, restarts and additions to the queue.
        static long BiteTime(Ledger n){
            long start=n.End-((n.Pending-1)/PerMeal+1)*Duration;
            int index=PerMeal-1-(n.Pending-1)%PerMeal;
            var timing=new Random(unchecked(n.TimingSeed^(int)((start-n.PausedTicks)/TimeSpan.TicksPerSecond)));
            int last=(int)(Duration/TimeSpan.TicksPerSecond)-timing.Next(5,41);
            // Allow for the previous bowl's 40 s tail even when stacked.
            int seconds=timing.Next(120,201);
            for(int i=1;i<=index;i++){
                // Leave enough time for every remaining gap to be 2–4 min.
                int left=PerMeal-1-i;
                int lo=Math.Max(seconds+120,last-left*240);
                int hi=Math.Min(seconds+240,last-left*120);
                seconds=timing.Next(lo,hi+1);
            }
            return start+seconds*TimeSpan.TicksPerSecond;
        }
        public long Until {get{return State.EndsAt;}}
        internal long RemainingAt(long utc){return Math.Max(0,Until-(State.PausedAt>0?State.PausedAt:utc));}
        internal bool ActiveAt(long utc){return RemainingAt(utc)>0;}
        internal bool PauseMain(long utc){
            if(State.PausedAt!=0 || Until==0)return true;
            if(Settle(utc)<0)return false;
            if(Until<=utc)return true;
            var n=State.Copy();n.PausedAt=utc;
            return Save(n);
        }
        internal bool ResumeMain(long utc){
            if(State.PausedAt==0)return true;
            var n=State.Copy();
            long gap=Math.Max(0,utc-n.PausedAt);
            if(gap>DateTime.MaxValue.Ticks-n.EndsAt || gap>DateTime.MaxValue.Ticks-n.PausedTicks)return false;
            if(n.TimingSeed!=0){n.End+=gap;n.PausedTicks+=gap;}
            if(n.Pending>0)n.Next+=gap;
            n.PausedAt=0;
            return Save(n);
        }
        public bool Eat(long earned,long utc,bool defer=false) {
            if(Damaged || utc<0 || Left(earned)<1 || !LimitRice(earned) || Settle(utc)<0)return false;
            long start=State.PausedAt!=0?Until:Math.Max(utc,Until);
            if(start>DateTime.MaxValue.Ticks-Duration)return false;
            var n=State.Copy();
            if(n.TimingSeed==0 || n.Pending==0){
                n.FixedPending=n.Pending;
                n.TimingSeed=clock.Next(1,int.MaxValue);
                n.PausedTicks=0;
            }
            n.End=start+Duration;
            if(defer && n.PausedAt==0)n.PausedAt=utc;
            n.Pending+=PerMeal;n.Meals++;
            if(n.Pending==PerMeal)n.Next=BiteTime(n);
            return Save(n);
        }
        // One guaranteed rare-or-better and nine flexible draws per bowl.
        // Previously shuffled slots remain valid through the end of that meal.
        public const int PremiumLimit=12;
        static readonly int[] FlexUncommon={9,28,43,45,36,23},FlexRare={0,9,20,36,53,73};
        static readonly int[] Epic={14,21,26,32,40,45},Legendary={5,13,19,23,30,35};
        internal static double MeanPrice(int tier){return Pools[tier].Average(id=>(double)Price[id]);}
        // Renewal expectation with a forced legendary on premium draw 12.
        // An automatic rod never spends this guarantee.
        internal static double[] ExpectedCounts(int rod){
            double u=FlexUncommon[rod]*.01,r=FlexRare[rod]*.01;
            double l=Legendary[rod]*.01,legend=l/(1-Math.Pow(1-l,PremiumLimit));
            double epic=Epic[rod]*.01*(1-legend)/(1-l);
            return new[]{9*(1-u-r),9*u,9*r+1-epic-legend,epic,legend};
        }
        public static double Expected(int rod){
            return ExpectedCounts(rod).Select((count,tier)=>count*MeanPrice(tier)).Sum();
        }
        internal static int Draw(Ledger n,Random random) {
            int index=(PerMeal-n.Pending%PerMeal)%PerMeal;
            if(index==0) {
                n.LastValue=0;
                n.Order=new[]{3,3,3,3,3,3,3,3,3,4};
                for(int j=PerMeal-1;j>0;j--){
                    int k=random.Next(j+1),tmp=n.Order[k];n.Order[k]=n.Order[j];n.Order[j]=tmp;
                }
            }
            int tier=n.Order[index];
            if(tier==3){
                int roll=random.Next(100),rare=FlexRare[n.Rod];
                tier=roll<rare?2:roll<rare+FlexUncommon[n.Rod]?1:0;
            }else if(tier==4){
                int roll=random.Next(100),limit=Legendary[n.Rod];
                tier=n.PremiumMisses>=PremiumLimit-1 || roll<limit?4:roll<limit+Epic[n.Rod]?3:2;
                n.PremiumMisses=tier==4?0:n.PremiumMisses+1;
            }else if(tier==5){
                // Very old saves can still have this pending slot.
                int roll=random.Next(100),rare=6+(n.Rod/2)*7;
                tier=roll<rare?2:roll<rare+32+(n.Rod/2)*3?1:0;
            }
            var pool=Pools[tier];
            return pool[random.Next(pool.Length)];
        }
        // A paused main rod retains each deadline until ResumeMain shifts them.
        // The next deadline and the awarded fish are committed together.
        public int Settle(long utc) {
            if(Damaged)return -1;
            if(State.PausedAt!=0 || State.Pending==0 || utc<State.Next)return 0;
            var n=State.Copy();
            int count=0;
            while(n.Pending>0 && utc>=n.Next){
                int fish=Draw(n,random);
                n.Land(fish,sizeSeed);n.LastValue+=Price[fish];
                count++;n.Pending--;
                if(n.FixedPending>0)n.FixedPending--;
                n.Next=n.Pending==0?0:n.TimingSeed==0 || n.FixedPending>0?n.Next+Period:BiteTime(n);
            }
            return Save(n)?count:-1;
        }
        // FIFO: honour vintage contracts, then the higher old quote for
        // existing stock only. New catches always use the species price.
        public int UnitPrice(int i) {
            if(i<LegacyCount && State.LegacyBag[i]>0)return OldPrice[i];
            if(State.PriorBag[i]>0)return PreviousMarket[Rank[i]];
            return State.Stock16[i]>0?Market16[i]:Price[i];
        }
        public long Value {
            get{return State.Bag.Select((count,i)=>
                (long)(count-State.PriorBag[i]-State.LegacyBag[i]-State.Stock16[i])*Price[i]+
                (long)State.Stock16[i]*Market16[i]+
                (long)State.PriorBag[i]*PreviousMarket[Rank[i]]+
                (i<LegacyCount?(long)State.LegacyBag[i]*OldPrice[i]:0)).Sum();}
        }
        public long Sell(int id) {
            if(Damaged || id< -1 || id>=Count)return 0;
            var n=State.Copy();long amount;
            if(id==-1){amount=Value;Array.Clear(n.Bag,0,Count);Array.Clear(n.LegacyBag,0,Count);Array.Clear(n.PriorBag,0,Count);Array.Clear(n.Stock16,0,Count);}
            else {
                if(n.Bag[id]<=0)return 0;
                n.Bag[id]--;amount=UnitPrice(id);if(n.LegacyBag[id]>0)n.LegacyBag[id]--;else if(n.PriorBag[id]>0)n.PriorBag[id]--;
                else if(n.Stock16[id]>0)n.Stock16[id]--;
            }
            if(amount>long.MaxValue-n.Coins)return 0;
            n.Coins+=amount;return amount>0 && Save(n)?amount:0;
        }
        internal bool OwnsRod(int i) {
            return i>=0 && i<Rods.Length && (State.OwnedRods & (1<<i))!=0;
        }
        // Each tier is a cumulative price. Only the best owned rod counts
        // as credit. Equipping, switching or buying an older rod cannot stack it.
        internal int RodPrice(int i) {
            if(OwnsRod(i))return 0;
            for(int k=Rods.Length-1;k>0;k--)if(OwnsRod(k))
                return k<i?RodCost[i]-RodCost[k]:RodCost[i];
            return RodCost[i];
        }
        // Unlocking a rod and equipping it are two distinct, atomic actions.
        internal bool BuyRod(int i) {
            if(Damaged || i<0 || i>=Rods.Length || OwnsRod(i))return false;
            int price=RodPrice(i);
            if(State.Coins<price)return false;
            var n=State.Copy();
            n.Coins-=price;n.OwnedRods|=1<<i;
            return Save(n);
        }
        internal bool EquipRod(int i) {
            if(Damaged || !OwnsRod(i) || State.Rod==i)return false;
            var n=State.Copy();n.Rod=i;
            return Save(n);
        }
    }
}
