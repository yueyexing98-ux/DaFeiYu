using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Pulse {
    partial class Program {
        static void CheckFishingTiming(string folder) {
            const long second=TimeSpan.TicksPerSecond, span=Fishery.Duration;
            const long start=630000000001234567L; // Keep the original subsecond anchor.
            const int count=8,seed=8642;
            string path=Path.Combine(folder,"bite-clock");
            var sea=new Fishery(path,seed);
            Require(!sea.ActiveAt(start) && !sea.Eat(0,start),"a clock cannot create food");
            Require(sea.Eat(count+2,start),"start a paid fishing clock");
            long first=sea.State.Next;
            for(int i=1;i<count;i++)
                Require(sea.Eat(count+2,start+i*second) && sea.State.Next==first &&
                    sea.Until==start+(i+1)*span,"queue without shifting earlier bites");

            // Pay the same queue all at once in a separate save. The clock
            // must not consume any random numbers used for species/rarity.
            var bulk=new Fishery(Path.Combine(folder,"bite-bulk"),seed);
            for(int i=0;i<count;i++)Require(bulk.Eat(count+2,start),"pay offline bowl");
            var gaps=new HashSet<long>();
            var tails=new HashSet<long>();
            long previous=start;
            for(int i=0;i<count*Fishery.PerMeal;i++){
                long due=sea.State.Next,wait=due-previous;
                long end=start+(i/Fishery.PerMeal+1)*span;
                Require(wait>=120*second && wait<=240*second &&
                    due>=end-span+120*second && due<end,"2-4 minutes including consecutive bowls");
                gaps.Add(wait);
                if(i%Fishery.PerMeal==Fishery.PerMeal-1){
                    Require(end-due>=5*second && end-due<=40*second,"last bite before expiration");
                    tails.Add(end-due);
                }
                Require(sea.Settle(due-1)==0 && sea.Settle(due)==1 && sea.Settle(due)==0 &&
                    sea.State.Bag.Sum()==i+1 && sea.Until==start+count*span,"each deadline paid exactly once");
                if(i%11==0){
                    var restart=new Fishery(path,seed+i+10);
                    Require(!restart.Damaged && restart.State.Next==sea.State.Next && restart.Until==sea.Until &&
                        restart.State.Caught.SequenceEqual(sea.State.Caught),"restart preserves the next deadline");
                    sea=restart;
                }
                if(i==23)Require(bulk.Settle(due)==24 && bulk.State.Next==sea.State.Next,"delayed settlement cannot drift");
                previous=due;
            }
            Require(gaps.Count>20 && tails.Count>2,"varied wait times and endings");
            long expiry=start+count*span;
            sea=new Fishery(path);
            Require(sea.State.Pending==0 && sea.State.Next==0 && sea.ActiveAt(previous) &&
                sea.ActiveAt(expiry-1) && !sea.ActiveAt(expiry),"last bite does not consume the remainder of the meal");
            Require(sea.Eat(count+2,previous) && sea.Until==expiry+span &&
                sea.State.Next>=expiry+120*second,"stack during final seconds");
            var offline=new Fishery(path);
            long later=expiry+150*span;
            Require(offline.Settle(later)==10 && offline.State.Bag.Sum()==(count+1)*Fishery.PerMeal &&
                offline.Left(count+2)==1 && !offline.ActiveAt(later),"offline catches use paid bowls only");
            Require(offline.Eat(count+2,later) && offline.Until==later+span && !offline.Eat(count+2,later),
                "next meal starts on return, never retroactively");
            Require(bulk.Settle(later)==count*Fishery.PerMeal-24,"finish offline queue");
            var reference=new Fishery.Ledger();
            var rolls=new Random(seed);
            for(reference.Pending=count*Fishery.PerMeal;reference.Pending>0;reference.Pending--)
                reference.Bag[Fishery.Draw(reference,rolls)]++;
            Require(reference.Bag.SequenceEqual(bulk.State.Bag),"unmodified fish distribution");

            // A v4 file from before clocks existed, with a partial bowl.
            string legacy=Directory.CreateDirectory(Path.Combine(folder,"bite-legacy")).FullName;
            string file=Path.Combine(legacy,"island-v4.json");
            var json=new JavaScriptSerializer();
            string text=json.Serialize(new {Version=4,Meals=2,Next=start,Pending=12,Coins=73});
            File.WriteAllText(file,text);
            var old=new Fishery(legacy,9);
            long oldEnd=start+11*Fishery.Period;
            Require(!old.Damaged && old.Until==oldEnd && File.ReadAllText(file)==text,
                "old saves open without rewriting");
            Require(old.Eat(3,start-second) && old.Until==oldEnd+span && old.State.Next==start,
                "new meal follows existing deadlines");
            old=new Fishery(legacy,13);
            Require(old.Settle(oldEnd-1)==11 && old.State.Next==oldEnd && old.Settle(oldEnd)==1 &&
                old.State.Next>=oldEnd+120*second && old.State.Next<=oldEnd+240*second &&
                old.Settle(oldEnd+span)==10 && old.State.Coins==73,"old and new schedules settle together");
        }
    }
}
