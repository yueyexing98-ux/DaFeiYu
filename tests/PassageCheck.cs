using System;
using System.IO;
using System.Linq;

namespace Pulse {
    partial class Program {
        static void CheckPassage(string folder){
            const long start=630000000000000000L,second=TimeSpan.TicksPerSecond;
            var dir=Path.Combine(folder,"deck-meals");
            var sea=new Fishery(dir);
            var f=new Face(sea,new Random(43)){SampleTime=0};
            // Follow the widget's order: advance the actual cast, then ask
            // whether it is time to start another bowl on the visible deck.
            Func<double,bool> tick=time=>{
                f.SampleTime=time;f.Animate();return f.DineOnDeck();
            };
            f.OpenSea();
            Require(!f.DineOnDeck(),"wait for token data");
            f.Update(new Snapshot{Lifetime=Snapshot.Capacity-1});
            Require(!f.DineOnDeck() && sea.State.Meals==0,"a partial bowl cannot start fishing");
            f.Update(new Snapshot{Lifetime=3*Snapshot.Capacity});
            Require(tick(0) && !f.DineOnDeck() && f.Stock==2 && sea.State.Meals==1 &&
                sea.State.Pending==10 && sea.Until==start+1800*second,"one bowl on arrival");
            Require(!tick(3),"eating animation ends without another debit");
            f.CloseSea();f.OpenSea();
            Require(!tick(4) && sea.State.Meals==1,"returning to a paid period does not stack meals");

            // Use the real random deadlines, including the 5-40 seconds left
            // after the last fish and after its catch animation has ended.
            for(int caught=1;caught<=10;caught++){
                double due=(sea.State.Next-start)/(double)second;
                Require(!tick(due) && sea.State.Bag.Sum()==caught && !tick(due+3.5) &&
                    sea.State.Meals==1,"no renewal on catch "+caught);
            }
            Require(sea.State.Pending==0 && !tick(1799.99) && f.Stock==2,"respect the paid tail");
            Require(tick(1800) && !tick(1800) && sea.State.Meals==2 && f.Stock==1 &&
                sea.State.Pending==10 && sea.Until==start+3600*second,"renew exactly at 30 minutes");
            Require(!tick(1803),"second bowl running");
            f.IslandAction("tab4");
            long next=sea.State.Next;
            Require(f.InCabin && !tick(3603) && sea.State.Bag.Sum()==10 && sea.State.Pending==10 &&
                sea.RemainingAt(start+3603*second)==1797*second &&
                sea.State.Meals==2 && f.Stock==1,"cabin freezes the paid queue immediately");
            f.CloseSea();
            Require(!f.Island && !tick(5403) && sea.State.Meals==2 && f.Stock==1,"desktop pet never renews");
            f.ShowCabin();f.IslandAction("tab0");
            Require(f.Returning && !tick(5403+Face.ExitEnd*.5),"wait for the walk back");
            double back=5403+Math.Ceiling(Face.ExitEnd);
            Require(!tick(back) && sea.State.Next==next+((long)back-1803)*second &&
                sea.RemainingAt(start+(long)back*second)==1797*second && sea.State.Meals==2,"resume on arrival");
            f.IslandAction("creel");f.IslandAction("tab5");
            Require(!tick(back+30) && sea.State.PausedAt==0,"shop does not interrupt fishing");
            f.IslandAction("tab0");f.SetHostActive(false);
            Require(!tick(back+3630) && sea.State.Pending==10 &&
                sea.RemainingAt(start+(long)(back+3630)*second)==1767*second,"hiding freezes main rod");
            var restored=new Fishery(dir);
            Require(restored.Settle(start+90000*second)==0 &&
                restored.RemainingAt(start+90000*second)==1767*second,"quit keeps remaining time");
            f.SetHostActive(true);
            double renewal=back+3630+1767;
            Require(!tick(renewal-4) && !tick(renewal-.1) && tick(renewal) && !tick(renewal) &&
                sea.State.Meals==3 && f.Stock==0 && sea.Until==start+((long)renewal+1800)*second,
                "unused seconds preserved across scenes, no early debit");

            // With no remaining stock, reopening the menu must not renew fishing.
            double trial=renewal+3;
            f.ToggleQuick();
            Require(!tick(trial) && sea.State.Pending==10 && sea.State.Meals==3 &&
                f.Stock==0 && sea.State.Bag.Sum()==20,"empty stock is never refilled by a menu");
            f.ClearTools();
            Require(!tick(trial+1804) && !tick(trial+1808) && sea.State.Bag.Sum()==30 &&
                sea.State.Pending==0 && sea.State.Meals==3,"no fourth bowl with empty inventory");

            // Leave during a bite, before the fish lands. A second paid bowl
            // must keep its place even if a full day passes on the desktop.
            var main=new Fishery(Path.Combine(folder,"interrupt-deck"));
            var pet=new Face(main){SampleTime=0,AutoFeed=false};
            pet.OpenSea();
            Require(main.Eat(2,start) && main.Eat(2,start),"two paid bowls");
            long bite=main.State.Next;
            pet.SampleTime=(bite-start)/(double)second-.5;
            pet.Animate();pet.PrepareSwitch(true);pet.CloseSea();pet.BeginSwitch();
            long left=main.RemainingAt(bite);
            Require(main.State.PausedAt==bite-second/2 && main.State.Pending==20,"immediate interrupt");
            pet.SampleTime+=86400;pet.Animate();
            Require(main.RemainingAt(bite+86400*second)==left && main.State.Bag.Sum()==0 &&
                !pet.DineOnDeck(),"no lost time, no catch while away");
            pet.PrepareSwitch(true);pet.OpenSea();pet.BeginSwitch();
            Require(main.State.Next==bite+86400*second && main.State.Meals==2,"resume without another debit");
            pet.SampleTime+=.51;pet.Animate();
            Require(main.State.Pending==19 && main.State.Bag.Sum()==1,"first bite lands only once on return");
        }
    }
}
