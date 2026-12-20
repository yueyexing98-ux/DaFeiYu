using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Pulse {
    static class CheckSizes {
        const long Now=630000000000000000L, S=TimeSpan.TicksPerSecond;
        const int Samples=8192;
        static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
        static string root;
        static List<string> log=new List<string>();
        static void Need(bool x,string name){if(!x)throw new Exception(name);}
        static bool Same(Fishery.Specimen a,Fishery.Specimen b){return a.Millimetres==b.Millimetres && a.Grams==b.Grams;}
        static string Dir(string part){var name=Path.Combine(root,part);Directory.CreateDirectory(name);return name;}
        static void Report(string text){log.Add(text);Console.WriteLine(text);}
        static void Distribution(string output){
            Need(Fishery.Curves.Length==68 && Fishery.Count==68 && Fishery.Species.Distinct().Count()==68,"catalog");
            Need(Fishery.Pools.SelectMany(p=>p).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,68)),"pools");
            var csv=new List<string>{"id,species,rarity,samples,min_mm,mean_mm,max_mm,min_grams,mean_grams,max_grams,length_weight_corr,maxima_different_individuals"};
            int distinct=0;
            var n=new Fishery.Ledger{Version=Fishery.VersionNow};
            double minR=1;
            for(int id=0;id<Fishery.Count;id++){
                var c=Fishery.Curves[id];
                int longest=0,heaviest=0,shortest=int.MaxValue,lightest=int.MaxValue,il=0,ih=0;
                double x=0,y=0,xx=0,yy=0,xy=0;
                for(int i=0;i<Samples;i++){
                    n.Land(id,80337);
                    var f=n.InBasket(id);
                    int l=f.Millimetres,m=f.Grams;
                    Need(f.Known && l>=c.Min && l<=c.Max && m<=c.Limit && m>0,"limits "+id);
                    double expected=c.A*Math.Pow(l/10d,c.B);
                    Need(Math.Abs(m-expected)<=.095*expected+.51,"length/weight "+id);
                    if(l>longest){longest=l;il=i;}
                    if(m>heaviest){heaviest=m;ih=i;}
                    shortest=Math.Min(shortest,l);lightest=Math.Min(lightest,m);
                    x+=l;y+=m;xx+=(double)l*l;xy+=(double)l*m;yy+=(double)m*m;
                }
                var r=(Samples*xy-x*y)/Math.Sqrt((Samples*xx-x*x)*(Samples*yy-y*y));
                Need(r>.89 && shortest<longest && lightest<heaviest,"weak relation "+id+" "+r);
                minR=Math.Min(minR,r);
                Need(n.Measured[id]==Samples && n.LongestMm[id]==longest && n.HeaviestG[id]==heaviest && n.Ready(),"album records "+id);
                Need(n.InBasket(id,Samples-1-il).Millimetres==longest && n.InBasket(id,Samples-1-ih).Grams==heaviest && !n.InBasket(id,Samples).Known,"serial "+id);
                if(il!=ih)distinct++;
                csv.Add(String.Join(",",id,Fishery.Species[id],Fishery.RankNames[Fishery.Rank[id]],Samples,shortest,Math.Round(x/Samples,2),longest,lightest,Math.Round(y/Samples,2),heaviest,Math.Round(r,5),il!=ih));
            }
            Need(distinct>10,"no independent records");
            var copied=n.Copy();
            copied.Land(1,999);copied.HeaviestG[0]=1;copied.LongestMm[0]=0;
            Need(!copied.Ready() && n.Ready() && n.Measured[1]==Samples && n.HeaviestG[0]>1,"copy private");
            File.WriteAllLines(Path.Combine(output,"distribution.csv"),csv,Encoding.UTF8);
            Report(String.Format("PASS 68 species x {0} = {1} specimens. Bounds + body condition + record reconstruction. Min Pearson r {2:F4}. Different record holders in {3} species.",Samples,68*Samples,minR,distinct));
        }
        static void Migration(){
            var d=Dir("migration");var path=Path.Combine(d,"island-v4.json");
            var old=new {Version=4,Coins=133,Meals=45,LastFish=59,Bag=new int[60],Caught=new int[60],LegacyBag=new int[60]};
            old.Bag[59]=2;old.Caught[59]=3;
            var v4=Json.Serialize(old);File.WriteAllText(path,v4);
            var f=new Fishery(d,92);var n=f.State;
            Need(!f.Damaged && n.Ready() && n.Caught[59]==3 && n.Bag[59]==2 && n.Coins==133 && !n.InBasket(59,0).Known && n.Measured.Sum()==0 && n.SizeSeed==0,"migration");
            n.Land(59,321);var first=n.InBasket(59);
            n.Land(59,654);var second=n.InBasket(59);
            n.Land(67,789);var whale=n.InBasket(67);
            Need(Same(first,n.InBasket(59,1)) && !n.InBasket(59,2).Known && !Same(first,second) && whale.Known,"old and new coexist");
            Need(f.Sell(59)==Fishery.Price[59] && f.Sell(59)==Fishery.Price[59],"old sale");
            f=new Fishery(d,991);n=f.State;
            Need(!f.Damaged && n.SizeSeed==321 && n.Bag[59]==2 && Same(n.InBasket(59,1),first) && Same(n.InBasket(67),whale),"reload");
            Need(f.Sell(59)==Fishery.Price[59] && Same(f.State.InBasket(59),second) && !f.State.InBasket(59,1).Known,"oldest first");
            int[] lengths=(int[])f.State.LongestMm.Clone(),weights=(int[])f.State.HeaviestG.Clone();
            Need(f.Sell(-1)==Fishery.Price[59]+Fishery.Price[67] && f.Sell(-1)==0 && f.State.Coins==133+4*Fishery.Price[59]+Fishery.Price[67],"all");
            f=new Fishery(d,27);
            Need(!f.Damaged && !f.State.InBasket(67).Known && f.State.Bag.Sum()==0 && f.State.Caught[59]==5 && lengths.SequenceEqual(f.State.LongestMm) && weights.SequenceEqual(f.State.HeaviestG) && File.ReadAllText(path)==v4,"sold records");
            f.State.Land(59,444);
            Need(f.State.InBasket(59).Known && !f.State.InBasket(59,1).Known,"refill");
            var other=Dir("other");var x=new Fishery(other,900);
            Need(x.State.Caught.Sum()==0 && x.Eat(1,Now) && x.Settle(Now+Fishery.Duration)==10 && x.State.Measured.Sum()==10 && !File.ReadAllText(Path.Combine(d,"island-v7.json")).Contains("island-test"),"test split");
            Need(new Fishery(d).State.Bag.Sum()==0 && new Fishery(other).State.Bag.Sum()==10,"reload isolated");
            for(int i=0;i<6;i++){
                var bad=f.State.Copy();
                switch(i){
                    case 0:bad.LongestMm=null;break;
                    case 1:bad.HeaviestG[67]=Int32.MaxValue;break;
                    case 2:bad.Measured[67]=bad.Caught[67]+1;break;
                    case 3:bad.Measured=new int[60];break;
                    case 4:bad.SizeSeed=0;break;
                    case 5:bad.Bag[66]=-1;break;
                }
                var name=Path.Combine(d,"island-v7.json");var content=Json.Serialize(bad);
                File.WriteAllText(name,content);
                f=new Fishery(d);
                Need(f.Damaged && !f.Eat(999,Now) && f.Sell(-1)==0 && File.ReadAllText(name)==content,"corruption "+i);
                f=new Fishery(other);
            }
            Report("PASS v4 to v7, 60 to 68, unknown old sizes, oldest sale first, sell all, refill, isolated save, 6 corrupt saves blocked.");
        }
        static void Timeline(){
            var d=Dir("pause");var g=new Fishery(Dir("reference"),92);
            var f=new Fishery(d,92);
            f.State.UnlockedHull=4;
            Need(f.SwitchHull(4),"hull");
            f.State.Coins=Fishery.AutoRodPrice.Sum();Need(f.BuyAutoRod() && f.BuyAutoRod(),"buy");
            Need(f.Eat(3,Now) && g.Eat(3,Now),"start");
            long pause=0;
            for(int j=0;j<10;j++){
                long due=f.State.Next;
                Need(due==g.State.Next+pause && f.State.Pending==10-j,"deadline drift "+j);
                long at=due-S/3;
                Need(f.PauseMain(at),"pause");
                var remaining=f.RemainingAt(at);
                var wait=1201*S+j*87+1;
                f=new Fishery(d,92);
                Need(!f.Damaged && f.State.PausedAt==at && f.Settle(at+wait)==0 && f.RemainingAt(at+wait)==remaining,"paused reload");
                if(j==1){
                    f.ResumeFleet(272);
                    Need(f.AdvanceFleet(272+Fishery.Duration,true)==6,"auto rods");
                    Need(f.State.Meals==1 && f.State.Pending==9 && f.State.Measured.Sum()==7,"only auto");
                    f=new Fishery(d,92);f.ResumeFleet(4500*S);
                    Need(f.AdvanceFleet(4500*S,true)==0 && f.State.Measured.Sum()==7,"offline rods stopped");
                }
                Need(f.ResumeMain(at+wait),"resume");
                pause+=wait;
                Need(f.State.Next==due+wait && f.Settle(f.State.Next-1)==0 && f.Settle(f.State.Next)==1 && g.Settle(g.State.Next)==1,"bite once");
            }
            Need(f.State.Measured.Sum()==16 && f.State.Caught.Sum()==16 && f.Left(3)==2,"totals");
            long tail=f.Until-3*S;
            Need(f.PauseMain(tail) && f.RemainingAt(tail+Fishery.Duration)==3*S,"tail hold");
            f=new Fishery(d);
            Need(f.ResumeMain(tail+999*S) && f.RemainingAt(tail+999*S)==3*S && !f.ActiveAt(tail+1002*S),"tail resume");
            Need(f.Eat(3,tail+1003*S,true) && f.State.PausedAt!=0 && f.Settle(tail+9999*S)==0,"desktop prepay");
            Need(f.Eat(3,tail+2023*S,true) && f.State.Pending==20 && f.ResumeMain(tail+9999*S) && f.RemainingAt(tail+9999*S)==2*Fishery.Duration,"stack prepay");
            f=new Fishery(d);
            Need(f.Settle(f.Until)==20 && f.State.Measured.Sum()==36 && f.State.Ready() && f.Left(3)==0,"offline");
            var file=Path.Combine(d,"island-v7.json.new");Directory.CreateDirectory(file);
            Need(!f.Eat(4,tail+20000*S) && f.State.Meals==3,"write rejection");
            Directory.Delete(file);
            Need(f.Eat(4,tail+20000*S) && f.State.Meals==4,"retry");
            Directory.CreateDirectory(file);
            Need(!f.PauseMain(tail+20001*S) && f.State.PausedAt==0,"pause failed");
            Directory.Delete(file);
            Need(f.PauseMain(tail+20001*S) && f.State.PausedAt==tail+20001*S,"pause retry");
            Directory.CreateDirectory(file);
            Need(!f.ResumeMain(tail+20010*S) && f.State.PausedAt==tail+20001*S,"resume failed");
            Directory.Delete(file);
            Need(f.ResumeMain(tail+20010*S),"resume retry");
            Report("PASS main line through 10 restarts, exact deadlines, tail, two prepaid bowls, offline main, both auto rods while paused, no offline auto, write failures + retries.");
        }
        static void Opportunities(){
            var n=new Fishery.Ledger{Version=Fishery.VersionNow};
            var random=new Random(80206);
            for(int meal=0;meal<50000;meal++){
                n.Pending=10;
                while(n.Pending>0){
                    var id=Fishery.Draw(n,random);
                    n.Caught[id]++;n.Pending--;
                }
            }
            Need(n.Caught.All(i=>i>0),"every species obtainable");
            Report("PASS all 68 species available on the basic rod. Whale counts from 50000 meals "+String.Join(", ",Enumerable.Range(60,8).Select(i=>Fishery.Species[i]+" "+n.Caught[i]))+".");
        }
        public static void Main(string[] args){
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            root=Path.Combine(Path.GetFullPath(args[1]),"sizes-"+Guid.NewGuid().ToString("N"));
            Distribution(args[0]);Migration();Timeline();Opportunities();
            File.WriteAllLines(Path.Combine(args[0],"sizes.txt"),log,Encoding.UTF8);
        }
    }
}
