using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

namespace Pulse {
    partial class Program {
        [STAThread]
        static int Main(string[] args){
            try{
                MeterDependencies.Ready();
                if(args.Length!=1)throw new ArgumentException("Use --preview, --motion-check, --audio-check or --showreel.");
                switch(args[0]){
                    case "--preview":Preview();break;
                    case "--motion-check":CheckMotionFrames();break;
                    case "--audio-check":AudioProof.Run("audio");break;
                    case "--showreel":Showreel();break;
                    default:throw new ArgumentException(args[0]);
                }
                return 0;
            }catch(Exception e){
                Directory.CreateDirectory("tests");
                File.WriteAllText("tests/error.log",e.ToString());
                return 1;
            }
        }
        static void Render(Face face,string path,int scale) {
            RenderOptions.SetBitmapScalingMode(face,BitmapScalingMode.HighQuality);
            face.LayoutFace();
            var size=new Size(face.Width,face.Height);
            face.Measure(size);
            face.Arrange(new Rect(size));
            face.UpdateLayout();
            var bmp=new RenderTargetBitmap((int)size.Width*scale,(int)size.Height*scale,96*scale,96*scale,PixelFormats.Pbgra32);
            bmp.Render(face);
            if(face.AtLake && !face.Returning) {
                int w=bmp.PixelWidth,h=bmp.PixelHeight,opaque=0;
                var pixels=new byte[w*h*4];bmp.CopyPixels(pixels,w*4,0);
                for(int i=3;i<pixels.Length;i+=4)if(pixels[i]>0)opaque++;
                int menuArea=face.Side.IsEmpty?0:(int)(face.Side.Width*face.Side.Height*scale*scale);
                Require(opaque>0 && opaque-menuArea<w*h*.48,"transparent fishing stage "+path+" "+opaque);
                Func<int,int,byte> alpha=(x,y)=>pixels[4*(y*scale*w+x*scale)+3];
                Require(alpha(face.FishLeft?255:70,251)>220 && alpha(face.FishLeft?110:215,296)==0,"cropped fishing bow "+path);
                // The catch arcs over the character's head on the way to the creel.
                Require(alpha(78,8)==0 && alpha(299,27)>175,"transparent margin and corner button "+path);
                if(path.EndsWith("lake-menu.png"))Require(face.Side.Height==256 &&
                    alpha((int)face.Side.X+45,(int)face.Side.Y+28)>150 &&
                    alpha((int)face.Side.X+45,(int)face.Side.Y+69)>150,"deck toggles");
            }
            if(!face.Side.IsEmpty && !face.QuickOpen && face.Overlay!="menu" && (!face.Island || face.CompactStage))
                Require(face.PanelClear,"panel obscures scene "+path);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using(var fs=File.Create(path)) png.Save(fs);
        }
        static void Require(bool ok,string description) {
            if(!ok) throw new InvalidOperationException(description);
        }
        static void Preview() {
            Directory.CreateDirectory("tests");
            var folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var meters=SourceCheck.Run(Path.Combine(folder,"agent-fixtures"));
            var usageView=new Face(new Fishery(Path.Combine(folder,"agent-ui"))){SampleTime=3,Data=meters,Details=true};
            Render(usageView,"tests/usage-sum.png",2);
            usageView.Select("sources");Render(usageView,"tests/usage-sources.png",2);
            usageView.Select("sources-next");Render(usageView,"tests/usage-more.png",2);
            usageView.Select("sources-prev");usageView.Select("report-minimax");Render(usageView,"tests/usage-minimax.png",2);
            usageView.Data=new Snapshot{Now=DateTime.Now,Sources=new SourceReport[0]};
            usageView.Select("sources");usageView.Select("report-all");usageView.Select("sources");
            Render(usageView,"tests/usage-wait.png",2);
            var snap=new Snapshot{Lifetime=37421600,Now=DateTime.Now};
            var current=new Face(new Fishery(Path.Combine(folder,"preview"))){Data=snap};
            Render(current,"preview.png",2);
            Render(current,"tests/normal.png",1);
            current.Overlay="menu";Render(current,"tests/settings.png",1);current.Overlay="";
            current.Details=true;
            Render(current,"tests/detail.png",1);
            current.Details=false; current.Mini=true;
            Render(current,"mini.png",2);
            var demoActor=new Face(new Fishery(Path.Combine(folder,"pose-study"))){SampleTime=0};
            foreach(string act in Face.Acts) {
                demoActor.SampleTime=200;demoActor.PlayClip(act);
                demoActor.SampleTime=200+Whale.Duration(act)*.43;
                Render(demoActor,"tests/action-"+act+".png",1);
                if(act=="nap"){demoActor.SampleTime=204.41;demoActor.Wake();}
                demoActor.SampleTime=201+Whale.Duration(act);demoActor.Animate();Require(!demoActor.InMotion,"action "+act);
            }
            CheckIsland(folder);
            Directory.Delete(folder,true);
        }
        static void CheckIsland(string folder) {
            CheckParts(folder);
            CheckFleet(folder);
            CheckPassage(folder);
            using(var mix=new HarborMix()){
                mix.Prepare();
                var audioBuffer=new short[4096];
                mix.Play(Cue.Piano,62);
                mix.Render(audioBuffer,2048,true,true);
                Require(mix.Position==2048 && HarborMix.Cycle>400*HarborMix.Hz &&
                    audioBuffer.Any(v=>v!=0),"embedded recordings and decoder");
            }
            CheckRooms(folder);
            CheckFishingTiming(folder);
            string dir=Path.Combine(folder,"island");
            var pantry=new Fishery(dir);
            var f=new Face(pantry){SampleTime=0,Data=new Snapshot{Lifetime=30000000}};
            f.Overlay="menu";f.Hover=new Point(240,241);
            Require(f.Hit()=="back","no extra settings under exit");
            f.Overlay="";f.ToggleQuick();f.Hover=new Point(240,77);Require(f.Hit()=="house","pet house switch");
            f.Hover=new Point(240,117);Require(f.Hit()=="details","token usage on desktop");
            f.Hover=new Point(240,157);Require(f.Hit()=="effects","sound toggle in desktop mode");
            f.Hover=new Point(240,197);Require(f.Hit()=="menu","pet settings last");
            f.Hover=new Point(240,237);Require(f.Hit()=="dismiss","no music in desktop mode");
            f.OpenSea();f.ClearTools();Render(f,"tests/ready.png",1);
            f.Hover=new Point(299,27);Require(f.Hit()=="quick","fishing menu");
            f.ToggleQuick();f.SampleTime=.3;
            f.Hover=new Point(240,117);Require(f.Hit()=="details","usage on deck");
            f.Hover=new Point(240,197);Require(f.Hit()=="music","music on deck");
            f.Hover=new Point(240,237);Require(f.Hit()=="effects","effects on deck");
            f.Hover=new Point(240,277);Require(f.Hit()=="menu","settings last on deck");
            f.Hover=new Point(240,317);Require(f.Hit()=="dismiss","no hidden deck actions");
            f.Hover=new Point(-1,-1);
            Render(f,"tests/lake-menu.png",1);
            CheckDisplaySizes(pantry);
            foreach(var area in new[]{new Rect(0,0,960,540),new Rect(-630,0,960,540)}){
                f.LayoutFace(area);
                f.Hover=f.LocalPoint(new Point(f.Side.X+60,f.Side.Y+28));
                Require(f.Hit()=="house","desktop from either side");
                f.Hover=f.LocalPoint(new Point(f.Side.X+60,f.Side.Y+108));
                Require(f.Hit()=="autoFeed","feed switch from either side");
            }
            f.IslandAction("autoFeed");
            Require(!f.AutoFeed && f.QuickOpen && !f.DineOnDeck() && f.Stock==3,"automatic meal disabled");
            Render(f,"tests/display-menu.png",1);
            f.IslandAction("autoFeed");f.ClearTools();f.FishLeft=true;
            Render(f,"tests/fishing-left.png",1);
            f.FishLeft=false;
            f.SampleTime=0;
            f.Hover=new Point(-1,-1);
            Require(f.DineOnDeck() && !f.DineOnDeck(),"one automatic meal");
            Require(f.Stock==2 && pantry.State.Pending==10,"one meal starts 30 minutes");
            f.SampleTime=4;f.Animate();Render(f,"tests/lake.png",1);
            f.Hover=new Point(30,197);f.IslandAction("bucket");f.SampleTime+=.2;
            Require(f.TokensToNextBowl==10000000,"full bowl begins a new progress ring");
            f.Data.Lifetime+=8765433;
            Require(f.TokensToNextBowl==1234567,"exact tokens until next bowl");
            Render(f,"tests/rice-hint.png",2);
            f.ClearTools();f.FishLeft=true;f.Hover=new Point(296,197);f.IslandAction("bucket");f.SampleTime+=.2;
            Render(f,"tests/rice-hint-left.png",2);
            f.ClearTools();f.FishLeft=false;f.Data.Lifetime-=8765433;f.SampleTime=4;
            Render(f,"tests/swell.png",2);
            f.CloseSea();f.SampleTime=20;f.Animate();Render(f,"tests/auto-pet.png",1);
            Require(pantry.State.PausedAt!=0,"desktop pauses main rod");
            long deadline=pantry.State.Next;
            f.OpenSea();
            Require(pantry.State.Next==deadline+16*TimeSpan.TicksPerSecond,"resume the same bite");
            double firstBite=(pantry.State.Next-630000000000000000L)/(double)TimeSpan.TicksPerSecond;
            f.SampleTime=firstBite-1;f.Animate();Render(f,"tests/bite.png",1);
            Require(pantry.Value==0,"not early");
            f.SampleTime=firstBite+.001;f.Animate();f.SampleTime=firstBite+1.2;f.Animate();
            Render(f,"tests/catch.png",1);
            f.FishLeft=true;Render(f,"tests/catch-left.png",1);f.FishLeft=false;
            Require(pantry.State.Bag.Sum()==1 && pantry.State.Pending==9,"first fish");
            f.IslandAction("tab4");f.SampleTime=firstBite+12;f.Animate();
            Require(pantry.State.Bag.Sum()==1 && !f.DineOnDeck(),"cabin freezes next bite");
            f.CloseSea();f.OpenSea();
            f.SampleTime=(pantry.Until-630000000000000000L)/(double)TimeSpan.TicksPerSecond+.01;
            f.Animate();f.CloseSea();
            var real=new Fishery(dir);
            Require(real.State.Pending==0 && real.State.Bag.Sum()==10 && real.Value>=20 && real.Value<=402,"exactly 30 minutes");
            f.OpenSea();Render(f,"tests/finished.png",1);f.IslandAction("tab1");
            f.IslandAction("all");f.IslandAction("all");
            var sold=new Fishery(dir);
            Require(sold.Value==0 && sold.State.Coins==real.Value && sold.State.Caught.Sum()==10,"sell exactly once");
            Require(!sold.EquipRod(0) && !sold.EquipRod(2),"no duplicate or unowned equipment");
            f.CloseSea();f.SampleTime=1900;
            Require(!f.DineOnDeck() && f.Stock==2,"desktop never spends rice");
            f.OpenSea();
            Require(f.DineOnDeck(),"start a second meal on deck");
            f.SampleTime=1987;f.Animate();long before=pantry.Until;
            Render(f,"tests/prepaid.png",1);
            f.HoldBucket(new Point(30,173));f.SampleTime+=.5;
            var handoff=new Point(146,145);
            Require(f.MoveBowl(handoff) && f.DropBowl(handoff) && pantry.Until==before+Fishery.Duration &&
                f.Stock==0 && pantry.State.Pending==20,"stack a bowl from the rice bucket");
            f.CloseSea();
            var restart=new Fishery(dir);
            Require(restart.Settle(before+Fishery.Duration+1)==0 && restart.State.Pending==20 &&
                    restart.ResumeMain(630000000000000000L+2000L*TimeSpan.TicksPerSecond),"desktop pause survives restart");
            Require(restart.Settle(before+Fishery.Duration+101*TimeSpan.TicksPerSecond)==20 && restart.State.Bag.Sum()==20,"offline and stacked");
            Require(new Fishery(dir).Settle(before+2*Fishery.Duration)==0,"no duplicate awards");
            Require(!restart.Eat(3,before+2*Fishery.Duration),"no food");

            var simulation=Path.Combine(folder,"simulation");
            var sim=new Fishery(simulation,37);
            const long start=630000000000000000L;
            Require(sim.Value==0 && sim.State.Pending==0,"separate sandbox");
            for(int j=0;j<116;j++)Require(sim.Eat(128,start),"test meal");
            Require(sim.Settle(start+116*Fishery.Duration)==1160 && sim.Sell(-1)>=116*20,"bulk settle");
            long gold=sim.State.Coins;
            Require(!sim.EquipRod(1) && Enumerable.Range(1,Fishery.Rods.Length-1).All(i=>sim.BuyRod(i)) && !sim.BuyRod(2) && sim.State.Rod==0 &&
                sim.State.Coins==gold-Fishery.RodCost.Last(),"unlocking rods does not change equipment");
            Require(sim.EquipRod(1) && sim.EquipRod(2) && sim.EquipRod(0) && sim.EquipRod(2) && sim.State.Coins==gold-Fishery.RodCost.Last(),"reuse owned rods");
            Require(!sim.EquipRod(-1) && sim.State.Coins==gold-Fishery.RodCost.Last(),"negative rod index");
            long t=start+117*Fishery.Duration;
            for(int i=0;i<12;i++)Require(sim.Eat(128,t),"new pool");
            Require(sim.Settle(t+12*Fishery.Duration)==120,"new catches");
            Require(!sim.EquipRod(Fishery.Rods.Length) && sim.State.Coins==gold-Fishery.RodCost.Last(),"unknown rod index");
            var demo=new Face(new Fishery(simulation)){SampleTime=0,Data=f.Data};
            demo.OpenSea();
            demo.IslandAction("tab1");Render(demo,"tests/island1.png",1);
            demo.IslandAction("tab2");Render(demo,"tests/island2.png",1);
            demo.IslandAction("tab4");Require(demo.Wide==326 && demo.High==306,"same cabin from rod panel");
            demo.SampleTime=4;demo.Animate();Render(demo,"tests/island4.png",1);
            CheckCabin(folder,f.Data);
            CheckUi(folder);
            // Isolated full collection, rendered without changing the actual save.
            var gallery=new Fishery(Path.Combine(folder,"gallery"));
            for(int i=0;i<Fishery.Count;i++){
                for(int j=0;j<=i%4;j++)gallery.State.Land(i,482019);
            }
            var album=new Face(gallery){SampleTime=0,Data=f.Data};
            album.OpenSea();album.IslandAction("tab1");
            album.Hover=new Point(312,317);
            Require(album.Hit()=="next","next inventory page");album.IslandAction(album.Hit());
            album.Hover=new Point(175,317);
            Require(album.Hit()=="prev","previous inventory page");album.IslandAction(album.Hit());
            for(int tier=0;tier<5;tier++){
                album.Hover=new Point(122+tier*77,78);
                Require(album.Hit()=="","stock row has no grade targets");
                album.IslandAction("rank"+tier);
                Require(album.Hit()=="","ignore stale rank commands");
            }
            album.IslandAction("tab3");
            Render(album,"tests/history-full.png",1);
            for(int tier=0;tier<5;tier++){
                album.Hover=new Point(122+tier*77,78);
                Require(album.Hit()=="rank"+tier,"atlas rank selector");
                album.IslandAction(album.Hit());album.Hover=new Point(-1,-1);
                Render(album,"tests/catalog"+tier+".png",2);
            }
            // Walk all 68 inventory buttons in reverse order. Selling the
            // last of a species cannot displace an earlier card on its page.
            int[] ids=Enumerable.Range(0,Fishery.Count).OrderByDescending(i=>i==gallery.State.LastFish)
                .ThenByDescending(i=>Fishery.Rank[i]).ThenBy(i=>i).ToArray();
            album.IslandAction("tab1");
            for(int j=ids.Length-1;j>=0;j--){
                album.IslandAction("tab1");
                for(int pg=0;pg<j/9;pg++)album.IslandAction("next");
                int total=gallery.State.Bag.Count(q=>q>0);
                int id=ids[j],slot=j%9,count=Math.Min(9,total-j/9*9);
                double height=(total>9?201.0:228)/Math.Max(2,(count+2)/3);
                double bottom=102+(slot/3+1)*height+(count<=3?45:0);
                album.Hover=new Point(19+slot%3*150+59,bottom-14);
                Require(album.Hit()=="fish"+id,"species hit "+id);
                album.Hover=new Point(19+slot%3*150+122,bottom-14);
                Require(album.Hit()=="sell"+id,"species sale button "+id);
                int quantity=gallery.State.Bag[id];
                long balance=gallery.State.Coins;
                album.IslandAction(album.Hit());
                Require(gallery.State.Bag[id]==quantity-1 && gallery.State.Coins==balance+Fishery.Price[id],"sale "+id);
            }
            long remaining=gallery.Value;
            Require(gallery.Sell(-1)==remaining && new Fishery(Path.Combine(folder,"gallery")).Value==0,"sell all grades");
            demo.CloseSea();
            Require(new Fishery(dir).State.Coins==real.Value && demo.Stock==0,"back to real");
            var old=Directory.CreateDirectory(Path.Combine(folder,"migration")).FullName;
            File.WriteAllText(Path.Combine(old,"fed-v1.txt"),"14");
            File.WriteAllText(Path.Combine(old,"island-test-v1.json"),"{\"Coins\":42,\"Meals\":5,\"OwnedItems\":1,\"Placed\":1,\"Caught\":[3,0,1,0,0,0,0,0,0],\"Bag\":[1,0,0,0,0,0,0,0,0]}");
            var migrated=new Fishery(old);
            Require(migrated.State.Meals==14 && migrated.Left(142)==16 && migrated.State.Coins==0 && migrated.State.Placed==0 && migrated.Value==0,"legacy balance ignores trial files");
            Require(migrated.Eat(142,start) && new Fishery(old).Left(142)==15 && new Fishery(old).State.Meals==15,"one-time migration");
            var oldSave=new Fishery.Ledger{Version=2,Coins=42,Meals=7,Spot=1,OwnedSpots=3,Next=start,Pending=15,
                LastFish=8,LastValue=52,Caught=new[]{7,0,2,0,0,0,0,0,1},Bag=new[]{5,0,1,0,0,0,0,0,1},
                LegacyBag=new[]{1,0,0,0,0,0,0,0,0},Order=new[]{3,2,0,3,0,0,0,0,0,1}};
            var previous=Directory.CreateDirectory(Path.Combine(folder,"v2")).FullName;
            var oldPath=Path.Combine(previous,"island-v2.json");
            string text=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(oldSave);
            File.WriteAllText(oldPath,text);
            var converted=new Fishery(previous);
            Require(converted.State.Coins==42 && converted.State.OwnedSpots==3 && converted.Until==start+14*Fishery.Period &&
                converted.State.Bag.Length==Fishery.Count && converted.Value==12+4*8+28+30 && converted.UnitPrice(0)==12,"upgrade v2");
            Require(converted.Settle(start+14*Fishery.Period)==15 && new Fishery(previous).State.Bag.Sum()==22 &&
                File.ReadAllText(oldPath)==text,"v2 schedule, inventory and unchanged legacy save");
            File.WriteAllText(Path.Combine(old,"island-v7.json"),"invalid");
            var bad=new Fishery(old);
            Require(bad.Damaged && !bad.Eat(1000,start) && File.ReadAllText(Path.Combine(old,"island-v7.json"))=="invalid","protect broken save");
            if(Directory.Exists("tests/casting")) {
                var film=new Face(new Fishery(Path.Combine(folder,"movie"))){SampleTime=0,Data=new Snapshot{Lifetime=30000000}};
                film.OpenSea();
                for(int j=0;j<320;j++){
                    if(j==159)firstBite=film.NextBiteSample;
                    film.SampleTime=j<160?j/20.0:firstBite-2.5+(j-160)/20.0;
                    if(j==8)film.DineOnDeck();
                    film.Animate();
                    if(j==155)film.ClearTools();
                    Render(film,"tests/casting/"+j.ToString("D3")+".png",1);
                }
            }
        }
    }
}
