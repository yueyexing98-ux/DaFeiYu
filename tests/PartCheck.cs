using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace Pulse {
    partial class Program {
        static void CheckParts(string folder){
            var path=Path.Combine(folder,"rod-upgrade");
            Directory.CreateDirectory(path);
            string legacy=Path.Combine(path,"island-v6.json");
            const string data="{\"Version\":6,\"Rod\":2,\"OwnedRods\":7,\"GearLevel\":[2,1,0,1],\"Coins\":61,\"AutoProgress\":[15,0],\"HullTier\":3,\"UnlockedHull\":3,\"AutoRods\":1}";
            File.WriteAllText(legacy,data);
            var old=new Fishery(path);
            Require(!old.Damaged && old.State.Rod==4 && old.State.OwnedRods==21 && old.State.Coins==441 &&
                old.State.AutoProgress.SequenceEqual(new long[]{15,0,0}) && old.EquipRod(2),"legacy rods and refund");
            Require(new Fishery(path).State.Coins==441 && File.ReadAllText(legacy)==data &&
                !File.ReadAllText(Path.Combine(path,"island-v7.json")).Contains("Gear"),"refund once with old file preserved");
            path=Path.Combine(folder,"shop");
            var sea=new Fishery(path);
            sea.State.Coins=Fishery.RodCost.Last();
            var f=new Face(sea){SampleTime=0,Data=new Snapshot{Lifetime=100L*Snapshot.Capacity+1200000L}};
            f.OpenSea();
            Require(Face.Gauge(f.BucketAmount)==5 && f.Stock==100 && Face.BowlCount(99)=="99" && Face.BowlCount(f.Stock)=="99+" && Face.BowlCount(999999)=="99+","barrel display");
            Render(f,"tests/bucket-100.png",2);
            f.Hover=new Point(30,194);f.IslandAction("bucket");f.SampleTime+=.3;
            Render(f,"tests/stock-100.png",2);
            var prior=f.Data.Lifetime;
            f.Data.Lifetime=Fishery.BowlLimit*Snapshot.Capacity;
            Render(f,"tests/stock-max.png",2);
            f.Data.Lifetime=prior;f.ClearTools();
            f.IslandAction("creel");f.IslandAction("tab2");
            Render(f,"tests/six-rods.png",2);
            for(int i=1;i<6;i++){
                Require(Fishery.Expected(i)>Fishery.Expected(i-1),"rod payout increases");
                Require(sea.RodPrice(i)==Fishery.RodCost[i]-Fishery.RodCost[i-1],"highest tier credit");
                int y=113+i*49;
                f.Hover=new Point(120,y);Require(f.Hit()=="","no equip on row");
                f.Hover=new Point(400,y);Require(f.Hit()=="buyRod"+i,"buy hit");
                f.IslandAction(f.Hit());Require(sea.State.Rod==i-1 && f.Hit()=="use"+i,"purchase does not equip");
                f.IslandAction(f.Hit());Require(sea.State.Rod==i && f.PanelOpen && f.Hit()=="","equip stays open");
            }
            Require(sea.State.Coins==0 && !sea.BuyRod(6),"rod prices and limits");
            var direct=new Fishery(Path.Combine(folder,"direct-rod"));
            direct.State.Coins=Fishery.RodCost.Last()-1;
            Require(!direct.BuyRod(5) && direct.BuyRod(2) && !direct.BuyRod(5) &&
                direct.RodPrice(5)==Fishery.RodCost.Last()-Fishery.RodCost[2],"jump or upgrade costs the same");
            direct.State.Coins++;
            Require(direct.BuyRod(5) && direct.State.Coins==0 && !direct.BuyRod(5) && direct.EquipRod(2) &&
                direct.RodPrice(3)==Fishery.RodCost[3],"no stacking or free lower tier");
            const long earned=1000010;
            Require(sea.LimitRice(earned) && sea.Left(earned)==999999 && sea.Eat(earned,630000000000000000L),"bucket saturated");
            var saved=new Fishery(path);
            Require(saved.Left(earned)==999998 && saved.Left(earned+1)==999999 && saved.State.OverflowBowls==11,"overflow does not refill bucket");
        }
    }
}
