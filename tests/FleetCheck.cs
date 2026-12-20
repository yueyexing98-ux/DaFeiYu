using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace Pulse {
    partial class Program {
        static void CheckFleet(string folder){
            var wallet=new Fishery(Path.Combine(folder,"direct-ship"));
            var shop=new Face(wallet){SampleTime=0,Data=new Snapshot()};
            shop.OpenSea();shop.IslandAction("creel");shop.IslandAction("tab5");
            Render(shop,"tests/fleet-locked.png",2);
            wallet.State.Coins=Fishery.HullPrice[3]-1;
            shop.IslandAction("hull4");shop.Hover=new Point(300,352);
            Require(shop.Hit()=="" && !wallet.BuyHull(4) && !wallet.OwnsHull(4),"one short");
            wallet.State.Coins++;
            Require(shop.Hit()=="buyHull","coins alone enable purchase");
            Render(shop,"tests/direct-ship.png",2);
            shop.IslandAction(shop.Hit());
            Require(wallet.State.HullTier==4 && wallet.State.Coins==0 && wallet.State.Caught.Sum()==0 &&
                !wallet.SwitchHull(2) && !wallet.SwitchHull(3),"pay for only the selected ship");
            wallet.State.Coins=Fishery.HullPrice[3];
            Require(!wallet.BuyHull(4) && wallet.SwitchHull(1) && wallet.SwitchHull(4) &&
                wallet.State.Coins==Fishery.HullPrice[3] && wallet.BuyHull(2),"free switch and buy lower tier");
            var loaded=new Fishery(Path.Combine(folder,"direct-ship"));
            Require(!loaded.Damaged && loaded.OwnsHull(1) && loaded.OwnsHull(2) && !loaded.OwnsHull(3) &&
                loaded.SwitchHull(4) && loaded.State.Coins==Fishery.HullPrice[3]-Fishery.HullPrice[1],"retain nonconsecutive ships");
            string path=Path.Combine(folder,"fleet");
            var ladder=new Fishery(Path.Combine(folder,"upgrade-ship"));
            ladder.State.Coins=Fishery.HullPrice[3]-1;
            Require(ladder.BuyHull(2) && ladder.SwitchHull(1) &&
                ladder.HullCost(3)==Fishery.HullPrice[2]-Fishery.HullPrice[1] && ladder.BuyHull(3) &&
                ladder.SwitchHull(2) && ladder.HullCost(4)==Fishery.HullPrice[3]-Fishery.HullPrice[2] &&
                !ladder.BuyHull(4),"switching cannot duplicate trade-in credit");
            ladder.State.Coins++;
            Require(ladder.BuyHull(4) && ladder.State.Coins==0 && ladder.SwitchHull(1) &&
                Enumerable.Range(1,4).All(ladder.OwnsHull),"upgrading ships costs the same and keeps every ship");
            Directory.CreateDirectory(path);
            string save=Path.Combine(path,"island-v4.json");
            File.WriteAllText(save,"{\"Version\":4,\"Coins\":"+(Fishery.AutoRodPrice[0]-1)+"}");
            var sea=new Fishery(path);
            Require(!sea.Damaged && sea.State.HullTier==2 && sea.State.AutoRods==0 &&
                !sea.BuyAutoRod() && !sea.SwitchHull(0) && !sea.SwitchHull(5),"fleet legacy defaults");
            var f=new Face(sea){SampleTime=0,Data=new Snapshot{Lifetime=30000000}};
            f.OpenSea();f.TickFleet();
            Action<int,int,string> click=(x,y,key)=>{
                f.Hover=new Point(x,y);
                Require(f.Hit()==key,"fleet click "+key+" got "+f.Hit());
                f.IslandAction(key);
            };
            Action<int> change=tier=>{
                f.IslandAction("creel");click(257,34,"tab5");
                click(75+112*(tier-1),154,"hull"+tier);
                Require(f.AtLake && sea.State.HullTier==tier,"switch hull "+tier);
            };
            sea.State.UnlockedHull=4;
            Require(Enumerable.Range(1,4).All(sea.OwnsHull),"old saves keep consecutive ships");
            f.IslandAction("creel");f.IslandAction("tab5");
            click(92,356,"buyAuto");
            Require(sea.State.Coins==Fishery.AutoRodPrice[0]-1 && sea.State.AutoRods==0,"insufficient auto rod funds");
            sea.State.Coins=Fishery.AutoRodPrice.Take(2).Sum();
            f.IslandAction("tab5");f.Hover=new Point(92,356);
            Render(f,"tests/fleet-buy.png",2);
            click(92,356,"buyAuto");
            Require(sea.State.Coins==Fishery.AutoRodPrice[1] && sea.State.ActiveRods==1 &&
                !sea.BuyAutoRod(),"one berth on launch");
            var first=sea.State;
            f.SampleTime=350;change(3);
            f.IslandAction("tab5");click(243,356,"buyAuto");
            Require(sea.State.Coins==0 && sea.State.ActiveRods==2 && !sea.BuyAutoRod() &&
                first.AutoProgress[0]==0 && sea.RodElapsed(0)==350*TimeSpan.TicksPerSecond &&
                sea.RodElapsed(1)==0,"purchases start independently");
            f.SampleTime=599.99;f.TickFleet();
            Require(sea.State.Bag.Sum()==0,"not early");
            f.SampleTime=600;f.TickFleet();f.TickFleet();
            Require(sea.State.Bag.Sum()==1 && sea.State.Caught.Sum()==1 && sea.State.Meals==0 &&
                sea.State.Pending==0 && f.Stock==3,"exactly one, no rice, no duplicate");
            f.SampleTime=780;change(2);
            f.ShowCabin();f.SampleTime=1200;f.TickFleet();
            Require(sea.State.ActiveRods==1 && sea.State.Bag.Sum()==2 && sea.RodElapsed(1)==430*TimeSpan.TicksPerSecond,
                "covered berth paused in cabin");
            f.CloseSea();f.OpenSea();change(1);
            f.SampleTime=4800;f.TickFleet();
            Require(sea.State.AutoRods==2 && sea.State.ActiveRods==0 && sea.State.Bag.Sum()==2,"both paused on skiff");
            f.IslandAction("creel");f.IslandAction("tab5");
            Render(f,"tests/fleet-paused.png",2);
            f.IslandAction("tab0");
            change(4);f.CloseSea();f.SampleTime=4970;f.TickFleet();
            Require(sea.State.Bag.Sum()==3 && sea.RodElapsed(1)==0,"resume in pet mode");
            f.SampleTime=6770;f.TickFleet();
            Require(sea.State.Bag.Sum()==9 && sea.State.Caught.Sum()==9,"three catches each per half hour");
            f.SampleTime=6801.5;f.TickFleet(true);
            var restart=new Fishery(path);
            var actor=new Face(restart){SampleTime=0};
            actor.TickFleet();
            Require(!restart.Damaged && restart.State.Bag.Sum()==9 && restart.State.HullTier==4 &&
                restart.RodElapsed(0)==TimeSpan.FromSeconds(201.5).Ticks &&
                restart.RodElapsed(1)==TimeSpan.FromSeconds(31.5).Ticks,"quit flush and no offline fishing");
            actor.SampleTime=398.5;actor.TickFleet(true);
            Require(restart.State.Bag.Sum()==10,"auto catch before viewing statistics");
            actor.Details=true;actor.SampleTime=568.5;actor.TickFleet(true);
            Require(restart.State.Bag.Sum()==11 && restart.State.Meals==0,
                "viewing statistics does not pause automatic rods");
            actor.Details=false;
            actor.OpenSea();actor.IslandAction("tab5");actor.Hover=new Point(-1,-1);
            Render(actor,"tests/fleet.png",2);
            long payment=restart.Value;
            Require(payment>0 && restart.Sell(-1)==payment && restart.State.Caught.Sum()==11,"auto catches sell and remain recorded");
            const long start=630000000000000000L;
            Require(restart.Eat(1,start),"normal fishing alongside automatic rods");
            long deadline=restart.State.Next;
            actor.SampleTime+=1800;actor.TickFleet();
            Require(restart.State.Meals==1 && restart.State.Next==deadline && restart.State.Pending==10 &&
                restart.State.Bag.Sum()==6 && restart.Settle(start+Fishery.Duration)==10 && restart.State.Bag.Sum()==16 &&
                restart.State.LastValue>=20 && restart.State.LastValue<=402,"automatic rods leave main rod queue and value intact");
            actor.TickFleet(true);
            restart.State.Coins=12000;
            actor.IslandAction("tab5");
            Require(restart.BuyAutoRod() && restart.State.ActiveRods==3 && !restart.BuyAutoRod(),"third berth");
            actor.SampleTime+=90;actor.TickFleet(true);
            long before=restart.RodElapsed(2);
            actor.Hover=new Point(391,356);
            Require(actor.Hit()=="speed2","third upgrade hit");
            actor.IslandAction("speed2");
            Require(restart.State.AutoLevels[2]==1 && restart.RodElapsed(2)==before*9/10,"upgrade preserves elapsed percentage");
            for(int k=0;k<3;k++)Require(restart.UpgradeAutoRod(2),"speed upgrade");
            Require(!restart.UpgradeAutoRod(2) && restart.State.AutoLevels[0]==0 && restart.State.Coins==12000-Fishery.AutoRodPrice[2]-Fishery.AutoUpgradePrice.Sum(),"maxed and independent");
            Render(actor,"tests/fleet-max.png",2);
            actor.IslandAction("back");
            actor.OpenSea();
            Render(actor,"tests/three-rods.png",2);
            Require(restart.AdvanceFleet(TimeSpan.FromSeconds(actor.SampleTime.Value+306).Ticks,true)==1 && restart.RodElapsed(2)==0,"fast rod deadline");
            var copy=new Fishery(path);
            Require(!copy.Damaged && copy.State.AutoLevels[2]==4,"third rod level survives restart");
            save=Path.Combine(path,"island-v7.json");
            foreach(string json in new[]{"{\"Version\":7,\"OwnedHulls\":5}","{\"Version\":7,\"OwnedHulls\":2}","{\"Version\":7,\"AutoRods\":3}","{\"Version\":7,\"HullTier\":5}",
                "{\"Version\":7,\"AutoProgress\":[0,1]}","{\"Version\":7,\"AutoRods\":1,\"AutoProgress\":[6000000000,0]}"}){
                File.WriteAllText(save,json);
                var bad=new Fishery(path);
                Require(bad.Damaged && !bad.BuyAutoRod() && !bad.SwitchHull(3) &&
                    File.ReadAllText(save)==json,"fleet rejects corrupt ledger");
            }
        }
    }
}
