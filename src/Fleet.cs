using System;

namespace Pulse {
    sealed partial class Fishery {
        internal static readonly int[] HullPrice={0,420,3600,16500};
        internal static readonly int[] AutoRodPrice={360,1050,2050};
        internal static readonly int[] AutoUpgradePrice={60,90,140,200};
        internal static readonly int[] AutoMinutes={10,9,8,7,6};
        // Per thousand automatic catches, independent of the player's setup.
        // Each row is a separate 1,000-point distribution for that level.
        internal static readonly int[][] AutoWeights={
            new[]{821,143,31,4,1},
            new[]{774,172,46,7,1},
            new[]{721,203,65,10,1},
            new[]{671,230,84,13,2},
            new[]{621,261,98,18,2},
        };
        internal static int AutoDraw(Random rng,int level){
            var weights=AutoWeights[level];
            int roll=rng.Next(1000),tier=0;
            while(tier<weights.Length-1 && roll>=weights[tier])roll-=weights[tier++];
            var pool=Pools[tier];
            return pool[rng.Next(pool.Length)];
        }
        internal static double AutoIncomeAt(int level){
            double value=0;
            for(int i=0;i<AutoWeights[level].Length;i++)value+=AutoWeights[level][i]*MeanPrice(i);
            return value/1000*(Duration/TimeSpan.TicksPerMinute)/AutoMinutes[level];
        }
        internal static int Capacity(int tier){return Math.Max(0,tier-1);}

        public partial class Ledger {
            // Older ledgers start on the original boat with no purchased rods.
            public int HullTier=2,UnlockedHull=2,AutoRods;
            // Old saves unlocked every tier through UnlockedHull. A purchase
            // materializes that set and adds only the selected ship.
            public int OwnedHulls;
            internal int HullMask {get{return OwnedHulls==0?(1<<UnlockedHull)-1:OwnedHulls;}}
            internal bool HasHull(int tier){return tier>=1 && tier<=4 && (HullMask & (1<<(tier-1)))!=0;}
            public long[] AutoProgress=new long[3];
            public int[] AutoLevels=new int[3];
            internal long Interval(int i){return AutoMinutes[AutoLevels[i]]*TimeSpan.TicksPerMinute;}
            internal int ActiveRods {get{return Math.Min(AutoRods,Capacity(HullTier));}}
            internal bool FleetReady(){
                if(HullTier<1 || HullTier>UnlockedHull || UnlockedHull>4 || AutoRods<0 || AutoRods>Capacity(UnlockedHull) ||
                   AutoProgress==null || AutoProgress.Length!=3 || AutoLevels==null || AutoLevels.Length!=3)return false;
                if(!HasHull(1) || !HasHull(HullTier) || !HasHull(UnlockedHull) ||
                    (HullMask>>UnlockedHull)!=0)return false;
                for(int i=0;i<3;i++)if(AutoLevels[i]<0 || AutoLevels[i]>=AutoMinutes.Length ||
                    AutoProgress[i]<0 || AutoProgress[i]>=Interval(i) ||
                    (i>=AutoRods && (AutoLevels[i]!=0 || AutoProgress[i]!=0)))return false;
                return true;
            }
            internal void CopyFleet(){AutoLevels=(int[])AutoLevels.Clone();AutoProgress=(long[])AutoProgress.Clone();}
        }

        // Each save has its own monotonic session clock. Store elapsed work
        // only, never a wall-clock deadline that runs while the app is closed.
        long fleetStamp,fleetPending;
        readonly Random autoCatch=new Random();
        internal void ResumeFleet(long now){fleetStamp=now;}
        internal long RodElapsed(int index){
            return State.AutoProgress[index]+(index<State.ActiveRods?fleetPending:0);
        }
        internal int AdvanceFleet(long now,bool flush){
            if(now>fleetStamp){
                if(State.ActiveRods>0)fleetPending+=now-fleetStamp;
                fleetStamp=now;
            }
            if(State.ActiveRods==0 || fleetPending==0)return 0;
            if(Damaged)return -1;
            if(!flush && fleetPending<TimeSpan.TicksPerMinute){
                bool due=false;
                for(int i=0;i<State.ActiveRods;i++)if(RodElapsed(i)>=State.Interval(i))due=true;
                if(!due)return 0;
            }
            var next=State.Copy();
            int count=0;
            for(int i=0;i<next.ActiveRods;i++){
                next.AutoProgress[i]+=fleetPending;
                long period=next.Interval(i);
                while(next.AutoProgress[i]>=period){
                    // Independent rolls leave the bowl's ten draws,
                    // deadlines and earnings total unchanged.
                    next.Land(AutoDraw(autoCatch,next.AutoLevels[i]),sizeSeed);
                    next.AutoProgress[i]-=period;
                    count++;
                }
            }
            if(!Save(next))return -1;
            fleetPending=0;
            return count;
        }
        // The caller settles elapsed time on the old configuration first.
        // Reject a change after a failed save to prevent sharing that time.
        internal bool OwnsHull(int tier){
            return State.HasHull(tier);
        }
        internal bool SwitchHull(int tier){
            if(Damaged || fleetPending!=0 || !OwnsHull(tier))return false;
            if(tier==State.HullTier)return true;
            var next=State.Copy();
            next.HullTier=tier;
            return Save(next);
        }
        // Like a main rod, an upward purchase credits the best owned tier once.
        // Switching ships or filling a gap in the collection cannot stack credits.
        internal static int HullCost(int highest,int tier){
            return HullPrice[tier-1]-(tier>highest?HullPrice[highest-1]:0);
        }
        internal int HullCost(int tier){
            return OwnsHull(tier)?0:HullCost(State.UnlockedHull,tier);
        }
        internal bool BuyHull(int tier){
            if(Damaged || fleetPending!=0 || tier<2 || tier>4 ||
                OwnsHull(tier))return false;
            int cost=HullCost(tier);
            if(State.Coins<cost)return false;
            var next=State.Copy();
            next.Coins-=cost;
            next.OwnedHulls=State.HullMask | (1<<(tier-1));
            next.UnlockedHull=Math.Max(next.UnlockedHull,tier);
            next.HullTier=tier;
            return Save(next);
        }
        internal int AutoRodCost {get{return State.AutoRods>=AutoRodPrice.Length?0:AutoRodPrice[State.AutoRods];}}
        internal bool UpgradeAutoRod(int i){
            if(Damaged || fleetPending!=0 || i<0 || i>=State.ActiveRods)return false;
            int level=State.AutoLevels[i];
            if(level>=AutoUpgradePrice.Length || State.Coins<AutoUpgradePrice[level])return false;
            var next=State.Copy();
            next.Coins-=AutoUpgradePrice[level];
            next.AutoLevels[i]++;
            next.AutoProgress[i]=next.AutoProgress[i]*AutoMinutes[level+1]/AutoMinutes[level];
            return Save(next);
        }
        internal bool BuyAutoRod(){
            if(Damaged || fleetPending!=0 || State.AutoRods>=Capacity(State.HullTier) ||
                State.Coins<AutoRodCost)return false;
            var next=State.Copy();
            next.Coins-=AutoRodCost;
            next.AutoRods++;
            return Save(next);
        }
    }
}
