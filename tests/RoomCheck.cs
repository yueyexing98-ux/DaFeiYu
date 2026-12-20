using System;
using System.IO;
using System.Windows;

namespace Pulse {
    partial class Program {
        static void CheckReturnTrips(string folder){
            foreach(bool left in new[]{false,true})for(int tier=1;tier<=4;tier++){
                var inventory=new Fishery(Path.Combine(folder,"walk-back-"+tier+left));
                inventory.State.HullTier=inventory.State.UnlockedHull=tier;
                var f=new Face(inventory){SampleTime=10,Data=new Snapshot{Lifetime=90000000},FishLeft=left};
                string capture=Path.Combine(folder,"turn.png");
                Action<string,double> reverse=(command,seconds)=>{
                    bool deck=f.AtLake;int start=f.CabinIndex;
                    f.IslandAction(command);f.SampleTime+=seconds;f.Animate();
                    f.Hover=new Point(272,282);
                    Render(f,capture,1);
                    Require(f.Hit()=="walkBack","return hit "+command+" "+seconds);
                    f.IslandAction(f.Hit());f.IslandAction("walkBack");f.IslandAction("tab0");
                    Require(f.Travelling && !f.DineOnDeck() && f.Hit()=="","turn remains locked");
                    f.SampleTime+=.16;f.Animate();Render(f,capture,1);
                    Require(f.Travelling,"no jump");
                    f.SampleTime+=5;f.Animate();
                    Require(!f.Travelling && f.AtLake==deck && (deck || f.CabinIndex==start) && f.Stock==9,"origin restored");
                };
                f.OpenSea();
                foreach(double time in new[]{.15,1.7,3.18})reverse("tab4",time);
                if(tier>1)reverse("tab4",3.82);
                f.ShowCabin();
                reverse("tab0",.37);reverse("tab0",2.52);
                if(tier>=3){
                    reverse("nextRoom",1.35);
                    f.IslandAction("nextRoom");f.SampleTime+=4;f.Animate();
                    reverse("prevRoom",1.56);reverse("tab0",2.3);
                }
                if(tier==4){
                    reverse("nextRoom",2.87);
                    f.IslandAction("nextRoom");f.SampleTime+=4;f.Animate();
                    reverse("prevRoom",1.31);reverse("tab0",4.12);
                }
            }
        }
        static void CheckRooms(string folder){
            CheckReturnTrips(folder);
            foreach(bool left in new[]{false,true}){
                for(int tier=1;tier<=4;tier++){
                    var inventory=new Fishery(Path.Combine(folder,"voyage"+tier+left));
                    inventory.State.HullTier=2;inventory.State.UnlockedHull=4;inventory.State.Coins=9000;
                    var f=new Face(inventory,new Random(33)){SampleTime=0,FishLeft=left,Scale=100};
                    f.OpenSea();
                    f.Update(new Snapshot{Lifetime=37860000});
                    f.IslandAction("creel");f.IslandAction("tab5");
                    if(tier!=2)f.IslandAction("hull"+tier);else f.IslandAction("tab0");
                    Require(f.AtLake && inventory.State.HullTier==tier && inventory.State.Coins==9000,"owned hull "+tier);
                    if(tier>1){
                        f.IslandAction("tab5");
                        for(int i=0;i<tier-1;i++)f.IslandAction("buyAuto");
                        f.IslandAction("tab0");
                    }
                    Require(inventory.State.ActiveRods==tier-1,"filled all bow slots");
                    string suffix=left?"-left.png":".png";
                    f.SampleTime=3;f.Animate();
                    Render(f,"tests/hull-"+tier+suffix,3);
                    f.Hover=new Point(273,282);Require(f.Hit()=="tab4","entry on "+tier);
                    f.IslandAction(f.Hit());f.Hover=new Point(-1,-1);
                    f.SampleTime=4.64;f.Animate();
                    Render(f,"tests/approach-"+tier+suffix,2);
                    f.SampleTime=6.45;f.Animate();
                    string cut=Path.Combine(folder,"threshold.png");
                    Render(f,cut,1);
                    using(var bmp=new System.Drawing.Bitmap(cut)){
                        Require(bmp.Width==326 && bmp.Height==306,"scene dimensions");
                        Require(bmp.GetPixel(111,10).A==(tier==1?0:255),"open stern or fade at threshold");
                    }
                    f.SampleTime=7.5;f.Animate();
                    int last=Math.Max(0,tier-2);
                    for(int i=0;i<=last;i++){
                        f.Hover=new Point(-1,-1);
                        Render(f,"tests/room-"+tier+"-"+i+suffix,3);
                        Require(f.InCabin && !f.Crossing && f.CabinIndex==i,"camera arrival "+tier+" "+i);
                        f.Hover=new Point(20,153);Require((f.Hit()=="prevRoom")==(i>0),"left link");
                        f.Hover=new Point(306,153);Require((f.Hit()=="nextRoom")==(i<last),"right link");
                        if(i==last)break;
                        f.IslandAction(f.Hit());
                        f.SampleTime+=Face.RoomWalk*.5;f.Animate();
                        f.IslandAction("skip");f.IslandAction("prevRoom");f.IslandAction("tab0");
                        Require(f.Crossing && f.Hit()=="" && f.CabinIndex==i+1,"walk cannot be skipped or reversed");
                        Render(f,"tests/pass-"+tier+"-"+i+suffix,2);
                        f.SampleTime+=Face.RoomWalk*.5+.02;f.Animate();
                    }
                    f.CloseSea();f.ShowCabin();
                    Require(f.CabinIndex==last && f.InCabin,"return from desktop to selected cabin");
                    if(!left)for(int i=last;i>0;i--){
                        f.Hover=new Point(20,153);f.IslandAction(f.Hit());
                        f.SampleTime+=Face.RoomWalk+.02;f.Animate();
                        Require(!f.Crossing && f.CabinIndex==i-1,"return along the same corridor");
                    }
                    f.Hover=new Point(273,282);Require(f.Hit()=="tab0","exit button");
                    f.IslandAction(f.Hit());
                    Require(f.Returning,"walk to deck");
                    f.SampleTime+=5;f.Animate();
                    Require(!f.Returning && f.AtLake && f.FishLeft==left,"complete trip");
                }
            }
        }
    }
}
