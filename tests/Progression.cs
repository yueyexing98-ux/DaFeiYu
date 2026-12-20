using System;
using System.Linq;
using System.Globalization;
using F=Pulse.Fishery;

// Compile with Fishery, Fleet, Rigging and Measurements. Simulate complete
// meals, cash out at bowl boundaries, and carry both cash and pity forward.
static class Progression {
    const int Trials=10000;
    static double MainRod(int mask,int seed){
        var n=new F.Ledger();
        var rng=new Random(seed);
        int bowls=0,cash=0;
        for(int i=1;i<=5;i++){
            if(i!=5 && (mask & (1<<(i-1)))==0)continue;
            int cost=F.RodCost[i]-F.RodCost[n.Rod];
            while(cash<cost){
                for(n.Pending=F.PerMeal;n.Pending>0;n.Pending--)cash+=F.Price[F.Draw(n,rng)];
                bowls++;
            }
            cash-=cost;n.Rod=i;
        }
        return bowls*.5;
    }
    // The new rod starts at level 1. When saving for the third rod the
    // first one is already maxed. Assume continuous online time, a spare
    // berth and immediate sales. No main-line catches or starting cash.
    static double Fleet(int owned,int cap,int seed){
        var rng=new Random(seed);
        int cash=0,level=0,elapsed=0,next=F.AutoMinutes[0],other=F.AutoMinutes.Last();
        while(cash<F.AutoRodPrice[owned]){
            elapsed++;
            if(owned==2 && --other==0){
                cash+=F.Price[F.AutoDraw(rng,F.AutoMinutes.Length-1)];
                other=F.AutoMinutes.Last();
            }
            if(--next==0){
                cash+=F.Price[F.AutoDraw(rng,level)];
                next=F.AutoMinutes[level];
            }
            if(level<cap && cash>=F.AutoUpgradePrice[level]){
                cash-=F.AutoUpgradePrice[level];
                next=(int)Math.Ceiling(next*(double)F.AutoMinutes[level+1]/F.AutoMinutes[level]);
                level++;
            }
        }
        return elapsed/60.0;
    }
    // Each half-hour online sells the actual main and automatic draws.
    // Buy at the end of the interval. No income accrues between sessions.
    static int[] Voyage(string plan,int bowls,int sessions,int seed){
        var main=new Random(seed);
        var extra=new Random(seed+97411);
        var n=new F.Ledger{HullTier=1,UnlockedHull=1};
        int action=0,cash=0;
        var days=new int[6];
        for(int slot=0;slot<sessions*180;slot++){
            int day=1+slot/sessions;
            if(slot%sessions<bowls)
                for(n.Pending=F.PerMeal;n.Pending>0;n.Pending--)cash+=F.Price[F.Draw(n,main)];
            for(int i=0;i<n.ActiveRods;i++){
                n.AutoProgress[i]+=F.Duration;
                while(n.AutoProgress[i]>=n.Interval(i)){
                    n.AutoProgress[i]-=n.Interval(i);
                    cash+=F.Price[F.AutoDraw(extra,n.AutoLevels[i])];
                }
            }
            while(action<plan.Length){
                char step=plan[action];
                if(step>='1' && step<='5'){
                    int rod=step-'0',cost=F.RodCost[rod]-F.RodCost[n.Rod];
                    if(cash<cost)break;
                    cash-=cost;n.Rod=rod;
                    if(rod==5)days[2]=day;
                }else if(step=='a' || step=='b'){
                    int i=step-'a';
                    if(i>=F.Capacity(n.HullTier))throw new Exception("no berth");
                    if(n.AutoRods==i){
                        if(cash<F.AutoRodPrice[i])break;
                        cash-=F.AutoRodPrice[i];n.AutoRods++;days[1+i*3]=day;
                    }
                    int level=n.AutoLevels[i];
                    if(cash<F.AutoUpgradePrice[level])break;
                    cash-=F.AutoUpgradePrice[level];
                    n.AutoProgress[i]=n.AutoProgress[i]*F.AutoMinutes[level+1]/F.AutoMinutes[level];
                    if(++n.AutoLevels[i]<F.AutoUpgradePrice.Length)continue;
                }else{
                    int tier=step=='S'?2:step=='Y'?3:4;
                    int cost=F.HullCost(n.UnlockedHull,tier);
                    if(cash<cost)break;
                    cash-=cost;n.UnlockedHull=n.HullTier=tier;
                    if(tier==4){days[5]=day;return days;}
                    days[tier==2?0:3]=day;
                }
                action++;
            }
        }
        throw new Exception("voyage stalled");
    }
    static double Compare(string plan,int bowls,int hours){
        var results=Enumerable.Range(0,Trials).Select(k=>Voyage(plan,bowls,2*hours,k+98)).ToArray();
        var cols=Enumerable.Range(0,6).Select(i=>results.Select(a=>a[i]).OrderBy(v=>v).ToArray()).ToArray();
        double average=cols[5].Average();
        Console.WriteLine("voyage {0} bowls={1} hours={2} medians={3} p10={4} p90={5} avg={6:F2}",
            plan,bowls,hours,string.Join(",",cols.Select(c=>c[Trials/2])),cols[5][Trials/10],cols[5][Trials*9/10],average);
        return average;
    }
    static void Main(){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var main=new double[16];
        for(int i=0;i<main.Length;i++){
            var hours=Enumerable.Range(0,Trials).Select(k=>MainRod(i,k+21915)).OrderBy(v=>v).ToArray();
            main[i]=hours.Average();
            Console.WriteLine("main {0} average={1:F3}h p10={2:F1}h p90={3:F1}h",
                Convert.ToString(i,2).PadLeft(4,'0'),main[i],hours[Trials/10],hours[Trials*9/10]);
        }
        for(int i=0;i<16;i++)for(int bit=1;bit<16;bit*=2)
            if((i&bit)==0 && main[i|bit]>=main[i])throw new Exception("skipping tier is faster");
        for(int n=1;n<=2;n++){
            double prior=double.MaxValue;
            for(int cap=0;cap<5;cap++){
                double result=Enumerable.Range(0,Trials).Average(k=>Fleet(n,cap,k+39235));
                Console.WriteLine("auto {0} level {1} to afford auto {2}: {3:F3}h",n,cap+1,n+1,result);
                if(result>=prior)throw new Exception("upgrade doesn't accelerate next automatic rod");
                prior=result;
            }
        }
        const string steady="12Sa345YbC";
        double standard=Compare(steady,3,4);
        double one=Compare("12Sa345C",3,4),none=Compare("12345C",3,4);
        if(standard<28 || standard>32 || standard>=one || one>=none)
            throw new Exception("ship pacing or automatic rods out of balance");
        Compare(steady,2,4);Compare(steady,4,4);
        Compare(steady,3,2);Compare(steady,3,8);
        Compare("12345SaYbC",3,4);
        Compare("C",3,4);
    }
}
