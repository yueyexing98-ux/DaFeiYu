using System;
using System.IO;
using System.Linq;
using Pulse;
class Check {
    static void Expect(bool ok,string message) { if(!ok) {Console.WriteLine("Failed: "+message);Environment.Exit(1);} }
    static string Record(DateTime at,int total) {
        return "{\"timestamp\":\""+at.ToUniversalTime().ToString("o")+"\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"total_token_usage\":{\"total_tokens\":"+total+"}},\"rate_limits\":{\"limit_id\":\"codex\",\"primary\":{\"used_percent\":37,\"window_minutes\":10080}}}}\n";
    }
    static void Main() {
        var temp = Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        var dir = Directory.CreateDirectory(Path.Combine(temp,"sessions"));
        var f = Path.Combine(dir.FullName,"session.jsonl");
        var now = DateTime.Now.Date.AddHours(16);
        var r = new UsageReader(temp,temp);
        var line = Record(now,500);
        File.WriteAllText(f,new string('x',700000)+"\n"+Record(now.AddDays(-8),50)+Record(now.AddDays(-1),100)+Record(now,300)+Record(now,300)+line.Substring(0,90));
        var a = r.Read(now);
        Expect(a.Sum(1).total_tokens == 200 && a.Sum(7).total_tokens == 250 && a.Sum(30).total_tokens == 300,"date window");
        File.AppendAllText(f,line.Substring(90));
        Expect(r.Read(now).Sum(1).total_tokens == 400,"append");
        r = new UsageReader(temp,temp);
        var b = r.Read(now);
        Expect(b.Sum(1).total_tokens == 400 && b.Quota.primary.Remaining()==63 && b.QuotaAt==now,"cache");
        File.WriteAllText(f,Record(now,19));
        Expect(r.Read(now).Sum(1).total_tokens == 19,"rotation");
        File.WriteAllText(f,Record(now.AddDays(-100),9999999));
        File.SetLastWriteTime(f,now.AddDays(-100));
        var early=r.Read(now);
        Expect(early.Full==0 && early.Charge==9999999 && early.Sum(30).total_tokens==0,"historical energy");
        File.AppendAllText(f,Record(now,10000000));
        var filled=r.Read(now);
        Expect(filled.Full==1 && filled.Charge==0 && filled.Sum(1).total_tokens==1,"exact threshold");
        File.AppendAllText(f,Record(now,347000001)+Record(now,347000001));
        var multi=r.Read(now);
        Expect(multi.Full==34 && multi.Charge==7000001,"overflow and duplicate");
        string moved=Path.Combine(Directory.CreateDirectory(Path.Combine(temp,"archived_sessions")).FullName,"session.jsonl");
        File.Move(f,moved);
        var archived=new UsageReader(temp,temp).Read(now.AddDays(45));
        Expect(archived.Lifetime==multi.Lifetime && archived.Sum(30).total_tokens==0,"archive across months");
        File.Delete(moved);
        File.Delete(Path.Combine(temp,"stats-v2.json"));
        var restored=new UsageReader(temp,temp).Read(now);
        Expect(restored.Lifetime==multi.Lifetime,"retention without logs or cache");
        File.WriteAllText(f,Record(now,347000010));
        Expect(new UsageReader(temp,temp).Read(now).Lifetime==347000010,"restore without duplicate credit");
        string cache=Path.Combine(temp,"stats-v2.json"),ledger=Path.Combine(temp,"energy.json");
        foreach(var broken in new[]{"null","{\"Bins\":null}","{\"Last\":null}","{\"Bins\":{\"202401010000\":null}}","{\"Offset\":-1}"}){
            File.WriteAllText(cache,"{\"session.jsonl\":"+broken+"}");
            var rebuilt=new UsageReader(temp,temp).Read(now);
            Expect(rebuilt.Errors==0 && rebuilt.Lifetime==347000010 && rebuilt.Sum(1).total_tokens==347000010,"rebuild bad cache");
        }
        var blank=Path.Combine(dir.FullName,"empty.jsonl");
        File.WriteAllText(blank,"");
        r=new UsageReader(temp,temp);r.Read(now);
        File.SetLastWriteTimeUtc(cache,now.ToUniversalTime().AddDays(-1));
        DateTime stamp=File.GetLastWriteTimeUtc(cache);
        r.Read(now);
        Expect(File.GetLastWriteTimeUtc(cache)==stamp,"empty logs do not rewrite cache");
        File.AppendAllText(blank,Record(now,5));
        Expect(r.Read(now).Lifetime==347000015,"resume empty log");
        string invalid="{\"session.jsonl\":-25}";
        File.WriteAllText(ledger,invalid);
        bool rejected=false;
        try{new UsageReader(temp,temp).Read(now);}catch(InvalidDataException){rejected=true;}
        Expect(rejected && File.ReadAllText(ledger)==invalid,"never replace a damaged credit ledger");
        Directory.Delete(temp,true);
        Console.WriteLine("Fixture tests OK");
        var rng=new Random(4183);
        for(int rod=0;rod<Fishery.Rods.Length;rod++){
            var game=new Fishery.Ledger{Rod=rod};
            var species=new int[Fishery.Count];var grades=new int[5];
            long sum=0;
            const int rounds=100000;
            for(int round=0;round<rounds;round++){
                int gold=0;
                int premium=0;
                for(game.Pending=10;game.Pending>0;game.Pending--){
                    int id=Fishery.Draw(game,rng);
                    species[id]++;grades[Fishery.Rank[id]]++;
                    if(Fishery.Rank[id]>=2)premium++;
                    gold+=Fishery.Price[id];
                }
                Expect(premium>=1 && premium<=10,"rare or better guaranteed");
                Expect(gold>=20 && gold<=402,"payout range");
                sum+=gold;
            }
            double avg=sum/(double)rounds;
            var expected=Fishery.ExpectedCounts(rod);
            Expect(Math.Abs(expected.Sum()-10)<1e-8 && expected[3]>expected[4] &&
                expected.Sum(n=>Math.Round(n*100))==1000,"rarity and rounded odds");
            Expect(Math.Abs(Fishery.Expected(rod)-(50+30*rod))<1,"rod target");
            Expect(Math.Abs(avg-Fishery.Expected(rod))<.6,"mean payout");
            Expect(Array.TrueForAll(species,v=>v>0),"every species reachable with every rod");
            Expect(Math.Abs((double)grades[4]/rounds*100-Fishery.ExpectedCounts(rod)[4]*100)<.5,"legend rate");
            Expect(Math.Abs((double)grades[3]/rounds*100-Fishery.ExpectedCounts(rod)[3]*100)<.5,"epic rate");
            Console.WriteLine("rod {0}: mean {1:F3} gold ({2} meals), ranks {3}",rod,avg,rounds,string.Join(",",grades));
        }
        for(int i=0;i<Fishery.AutoMinutes.Length;i++){
            const int samples=250000;
            long value=0;
            for(int j=0;j<samples;j++)value+=Fishery.Price[Fishery.AutoDraw(rng,i)];
            double avg=value*30.0/samples/Fishery.AutoMinutes[i],expected=Fishery.AutoIncomeAt(i);
            Expect(Fishery.AutoWeights[i].Sum()==1000 && Math.Abs(avg-expected)<.36,"auto income");
            Console.WriteLine("auto {0}: mean {1:F3} per 30 min, expected {2:F3}",i+1,avg,expected);
            if(i==0)continue;
            for(int k=1;k<=2;k++){
                double extra=k==2?Fishery.AutoIncomeAt(4):0;
                double before=extra+Fishery.AutoIncomeAt(i-1),after=extra+expected;
                Expect(Fishery.AutoUpgradePrice[i-1]/before+Fishery.AutoRodPrice[k]/after<
                    Fishery.AutoRodPrice[k]/before,"upgrade saves time to next automatic rod");
            }
        }
        // Compare all subsets of optional intermediate rods, using liquidated fish only.
        var hours=new double[16];
        for(int mask=0;mask<16;mask++){
            int level=0;
            for(int i=1;i<=5;i++){
                if(i<5 && (mask & (1<<(i-1)))==0)continue;
                hours[mask]+=(Fishery.RodCost[i]-Fishery.RodCost[level])/(2*Fishery.Expected(level));
                level=i;
            }
        }
        Expect(hours.Take(15).All(t=>t>hours[15]),"all four intermediate rods save time");
        Console.WriteLine("16 routes: all {0:F2}h, straight {1:F2}h",hours[15],hours[0]);
        var basket=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        Directory.CreateDirectory(basket);
        try{
            var old=new Fishery.Ledger{Version=7};old.Land(0,14);old.Land(0,14);
            var json=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(old).Replace("\"Stock16\":null,","");
            File.WriteAllText(Path.Combine(basket,"island-v7.json"),json);
            var game=new Fishery(basket);game.State.Land(0,14);
            Expect(game.Value==16 && game.Sell(0)==7,"protect old catches");
            game=new Fishery(basket);
            Expect(game.Sell(0)==7 && game.UnitPrice(0)==2 && game.Sell(-1)==2 && game.State.Coins==16,"FIFO across restart");
        }finally{Directory.Delete(basket,true);}
    }
}
