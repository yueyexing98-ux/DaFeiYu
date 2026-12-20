using System;
using System.IO;
using System.Windows;
namespace Pulse {
    partial class Program {
        static void CheckTouch(Fishery room){
            var a=new Face(room,new Random(19)){SampleTime=0};
            CheckTimelines();
            foreach(bool cabin in new[]{true,false}){
                if(cabin)a.ShowCabin();else a.CloseSea();
                a.Play("nap");a.SampleTime+=300;a.Animate();
                string file=cabin?"tests/sleep-room.png":"tests/sleep-pet.png";
                Render(a,file,2);
                a.Tap(new Point(99,84));Require(a.Napping,"background does not wake");
                a.Tap(new Point(148,211));Require(a.Waking,"tap to wake");
                a.SampleTime+=Whale.Duration("wake")+.01;a.Animate();Require(!a.InMotion,"wake ends");
                Render(a,"tests/touch-stand.png",2);
                a.Tap(new Point(163,115));Require(!a.InMotion,"head tap does not select an activity");
                a.SampleTime+=.36;Render(a,cabin?"tests/pat.png":"tests/pat-pet.png",2);
                a.SampleTime+=4;a.Animate();
                Render(a,"tests/touch-stand.png",2);
                a.Tap(new Point(163,184));Require(!a.InMotion,"body tap does not select an activity");
                a.SampleTime+=4;a.Animate();
                a.Tap(new Point(220,191));Require(!a.InMotion,"tail tap does not select an activity");
                a.Play("dictionary");a.SampleTime+=5;
                for(int loop=0;loop<6;loop++){
                    a.SampleTime+=18.5;a.Animate();
                    var before=a.EvaluatePose();
                    a.SampleTime+=.001;a.Animate();
                    var after=a.EvaluatePose();
                    Require(a.Reading && before.Book==1 && after.Book==1 &&
                        (before.Left-after.Left).Length<.1 && (before.Head-after.Head).Length<.1,"continuous reading");
                    a.SampleTime-=.501;
                }
                a.SampleTime+=3600;a.Animate();
                Render(a,"tests/book-"+cabin+".png",2);
                a.Tap(new Point(99,84));Require(a.Reading,"background does not close book");
                a.Tap(new Point(163,115));Require(!a.Reading && a.InMotion,"tap starts closing book");
                a.SampleTime+=2.3;a.Animate();
                Require(!a.InMotion && a.EvaluatePose().Book==0,"book put away");
            }
            if(Directory.Exists("tests/greetings")){
                a.ShowCabin();
                double start=a.SampleTime.Value;
                for(int j=0;j<315;j++){
                    a.SampleTime=start+j/30.0;a.Animate();
                    if(j==12)a.Tap(new Point(163,115));
                    if(j==103)a.Play("nap");
                    if(j==223){Require(a.Napping,"rest before wake");a.Tap(new Point(148,211));Require(a.Waking,"wake from click");}
                    if(j==278)a.Tap(new Point(220,191));
                    Render(a,"tests/greetings/"+j.ToString("D3")+".png",2);
                }
            }
            a.OpenSea();a.SampleTime+=3;a.Animate();
            foreach(bool left in new[]{false,true}){
                a.FishLeft=left;double stamp=a.CurrentCastStart;
                Render(a,"tests/deck-"+left+".png",2);
                a.Tap(new Point(left?175:151,120));a.SampleTime+=.4;
                Require(a.SmoothMotion && a.CurrentCastStart==stamp,"deck reaction without recast");
                Render(a,"tests/touch-deck-"+left+".png",2);
                a.SampleTime+=2;
            }
        }
        static void CheckPastimes(string folder,Fishery room){
            var actor=new Face(room,new Random(13)){SampleTime=0};
            actor.ShowCabin();
            foreach(bool cabin in new[]{true,false}){
                if(!cabin)actor.CloseSea();
                actor.EndTrial(); // measure a complete quiet period in each mode
                string last="";
                int count=0;double quiet=0,longest=0,shortest=121;
                for(int i=0;i<2600;i++){
                    actor.SampleTime+=.5;quiet+=.5;actor.Animate();
                    if(!actor.InMotion)continue;
                    Require(actor.CurrentAction!=last,"idle repeats immediately");
                    last=actor.CurrentAction;count++;
                    longest=Math.Max(longest,quiet);shortest=Math.Min(shortest,quiet);quiet=0;
                    if(actor.Napping || actor.Reading){
                        actor.SampleTime+=120;actor.Animate();
                        Require(actor.Napping || actor.Reading,"wait for a person");
                        actor.Wake();actor.SampleTime+=2.3;
                    }else actor.SampleTime+=Whale.Duration(last)+.01;
                    actor.Animate();Require(!actor.InMotion,"idle ends in standing pose");
                }
                Require(count>=10 && count<45 && shortest>=25 && longest>70 && longest<=120.5,"spaced irregular idle "+count+" "+shortest+" "+longest);
            }
            CheckTouch(room);
            actor.Play("hum");actor.SampleTime+=.85;actor.ShowCabin();
            Require(actor.CurrentAction=="hum","same action in cabin");
            actor.CloseSea();Require(actor.CurrentAction=="hum","same action on desktop");
            if(Directory.Exists("tests/pastimes")){
                int frame=0;actor.ShowCabin();
                foreach(string act in new[]{"stretch","hum","nap","walk","wave","dictionary","tail-sway"}){
                    if(act=="walk")actor.CloseSea();
                    double start=actor.SampleTime.Value;
                    actor.PlayClip(act);
                    for(int i=0;i<(Whale.Duration(act)+.48)*30;i++){
                        actor.SampleTime=start+i/30.0;if(act=="nap" && i==132)actor.Wake();actor.Animate();
                        Render(actor,"tests/pastimes/"+(frame++).ToString("D4")+".png",1);
                    }
                }
            }
            var pantry=new Fishery(Path.Combine(folder,"thought"));
            var f=new Face(pantry,new Random(12)){SampleTime=0,Data=new Snapshot{Lifetime=10000000}};
            f.OpenSea();Require(f.DineOnDeck(),"auto dine on deck");
            double due=f.NextBiteSample;
            bool nap=false,dream=false;int n=0;
            for(int j=1;j*.1<due-2;j++){
                f.SampleTime=j*.1;f.Animate();
                if(!f.Dreaming || (f.Nodding?nap:dream))continue;
                bool sleepy=f.Nodding;
                if(sleepy)nap=true;else dream=true;
                var stamp=f.CurrentCastStart;
                for(int k=0;k<156;k++){
                    f.SampleTime=j*.1+k/30.0;f.Animate();
                    if(k==15){f.IslandAction("creel");Require(f.Dreaming,"open creel during wait");f.IslandAction("tab0");}
                    if(k==60 || k==105)Render(f,"tests/"+(sleepy?"doze":"dream")+k+".png",2);
                    if(k==60){f.FishLeft=true;Render(f,"tests/"+(sleepy?"doze":"dream")+"-left.png",2);f.FishLeft=false;}
                    if(Directory.Exists("tests/thoughts"))
                        Render(f,"tests/thoughts/"+(n++).ToString("D3")+".png",1);
                    Require(stamp==f.CurrentCastStart,"reverie keeps line cast");
                }
                j+=52;
            }
            Require(nap && dream && pantry.State.Pending==10,"both waiting activities, no early catch");
            f.SampleTime=due-1;f.Animate();Require(!f.Dreaming,"bite overrides distraction");
            f.SampleTime=due+.01;f.Animate();Require(pantry.State.Pending==9 && !f.Dreaming,"catch on time");
        }
        static void CheckPanelContinuity(string folder){
            var pantry=new Fishery(Path.Combine(folder,"continuity"));
            var f=new Face(pantry){FloatingPanels=true,SampleTime=0,Data=new Snapshot{Lifetime=12000000}};
            f.OpenSea();Require(f.DineOnDeck(),"auto dine on deck");
            double due=f.NextBiteSample;
            f.SampleTime=4;f.Animate();
            double start=f.CurrentCastStart;
            foreach(bool left in new[]{true,false}){
                f.FishLeft=left;
                f.Hover=new Point(left?239:87,225);
                foreach(string key in new[]{"creel","tab2","tab3","tab1","tab0"}){
                    f.SampleTime+=.4;f.IslandAction(key);
                    f.LayoutFace(new Rect(-400,-300,1040,720));
                    Require(f.Stage==new Rect(0,0,326,306) && f.Width==326 && f.Height==306,"fixed stage while opening panel");
                    Require(f.CurrentCastStart==start,"no animation restart on "+key);
                    if(key=="tab0")continue;
                    var view=new IslandPanelView(f){Zoom=.8};
                    var size=new Size(f.Side.Width*view.Zoom,f.Side.Height*view.Zoom);
                    view.Measure(size);view.Arrange(new Rect(size));
                    f.Hover=f.LocalPoint(view.ToScene(new Point(106*.8,34*.8)));
                    Require(f.Hit()=="tab2","floating panel coordinate mapping");
                    var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)size.Width,(int)size.Height,
                        96,96,System.Windows.Media.PixelFormats.Pbgra32);
                    bmp.Render(view);
                    int[] pixel=new int[1];bmp.CopyPixels(new Int32Rect(30,40,1,1),pixel,4,0);
                    Require(((uint)pixel[0]>>24)>180,"panel visible in separate visual");
                }
            }
            f.IslandAction("tab3");f.SampleTime=due+.1;f.Animate();
            Require(pantry.State.Pending==9 && f.CurrentCastStart==due+.1,"catch behind history");
            f.SampleTime=due+1;f.IslandAction("tab0");
            Require(f.CurrentCastStart==due+.1,"return keeps catch animation");
        }
        static void CheckDeckProps(string folder){
            var stock=new Fishery(Path.Combine(folder,"props"));
            var f=new Face(stock){SampleTime=0};
            f.OpenSea();f.Update(new Snapshot{Lifetime=127654321});
            Require(f.Data.Charge==7654321 && f.FillCreel(false)==0,"first bowl remainder and empty basket");
            var b=stock.State;
            int[] ids={4,7,33,21,23,5,3,4};
            Render(f,"tests/creel-empty.png",2);
            for(int n=0;n<ids.Length;n++){
                b.LastFish=ids[n];b.Bag[ids[n]]++;b.Caught[ids[n]]++;
                Require(f.FillCreel(false)==n+1,"one sprite per fish");
                if(n==0 || n==2 || n==7)Render(f,"tests/creel-"+(n+1)+".png",2);
            }
            var packed=new Fishery(Path.Combine(folder,"packed"));
            var pile=new Face(packed){SampleTime=0,FishLeft=true,Data=f.Data};
            pile.OpenSea();
            for(int n=1;n<=63;n++){
                int id=ids[n%ids.Length];
                packed.State.Caught[id]++;packed.State.Bag[id]++;
                packed.State.LastFish=id;
                Require(pile.FillCreel(false)==Math.Min(50,n),"limit only the drawn fish");
                if(n==20 || n==50)Render(pile,"tests/creel-"+n+".png",2);
            }
            Require(packed.Value>0 && pile.FillCreel(true)==50,"full while arriving");
            if(Directory.Exists("tests/wriggle")){
                for(int j=0;j<105;j++){
                    pile.SampleTime=j/25.0;pile.Animate();
                    Render(pile,"tests/wriggle/"+j.ToString("D3")+".png",1);
                }
            }
            long packedValue=packed.Value;
            Require(packed.Sell(-1)==packedValue && pile.FillCreel(false)==0,"sell beyond display cap");
            foreach(bool left in new[]{false,true}){
                f.FishLeft=left;
                f.Hover=new Point(275,282);Require(f.Hit()=="tab4","fixed go-home shortcut");
                f.Hover=new Point(left?209:117,230);Require(f.Hit()=="creel","wide rim clickable");
                f.Hover=new Point(left?296:30,196);
                Require(f.Hit()=="bucket","barrel hit");f.IslandAction(f.Hit());
                f.SampleTime+=.3;f.Hover=new Point(-1,-1);
                Render(f,"tests/rice-panel"+(left?"-left":"")+".png",2);
                Require(f.SwitchTarget(new Point(left?246:80,228))=="creel","direct switch to fish");
                Require(f.SwitchTarget(new Point(left?296:30,196))=="","repeat tap closes bucket");
                f.LayoutFace(new Rect(-450,0,1226,540));
                f.Hover=f.LocalPoint(new Point(left?296:30,196));
                Require(f.Side.IsEmpty && f.OverFeedButton(f.Hover),"feed button under original click");
                Require(f.Hit()=="","barrel timer is read-only");f.ClearTools();
                f.Hover=new Point(left?246:80,228);
                Require(f.Hit()=="creel","creel hit");f.IslandAction(f.Hit());
                f.Hover=new Point(-1,-1);
                Render(f,"tests/creel-panel"+(left?"-left":"")+".png",1);
                f.LayoutFace(new Rect(-450,-350,1226,760));
                var popup=f.Side;popup.Offset(-f.Stage.X,-f.Stage.Y);
                Require(popup.Contains(new Point(left?246:80,228)),"fish panel anchored at click");
                f.Hover=new Point(43,34);Require(f.Hit()=="tab1","first panel tab opens creel");
                f.Hover=new Point(106,34);Require(f.Hit()=="tab2","second panel tab opens rods");
                f.IslandAction(f.Hit());
                f.Hover=new Point(245,34);Require(f.Hit()=="tab5","shipyard tab");
                f.Hover=new Point(169,34);Require(f.Hit()=="tab3","caught species tab");
                f.IslandAction(f.Hit());f.Hover=new Point(410,369);
                Require(f.Hit()=="","read only history");
                f.Hover=new Point(43,34);f.IslandAction(f.Hit());
                Require(!f.CompactStage,"return to creel");
                f.IslandAction("tab0");
            }
            f.IslandAction("creel");
            long value=stock.Value;
            f.Hover=new Point(141,164);Require(f.Hit()=="sell4","sell button on first card");
            f.IslandAction(f.Hit());
            Require(stock.State.Bag[4]==1 && f.FillCreel(false)==7,"update creel after sale");
            f.IslandAction("all");
            Require(stock.State.Coins==value && f.FillCreel(false)==0,"empty after sale");
            Render(f,"tests/creel-sold.png",1);
            f.IslandAction("tab3");f.Hover=new Point(79,140);
            Require(f.Hit()=="fish4","sold fish still in history");
            f.Hover=new Point(-1,-1);Render(f,"tests/history-sold.png",2);
            f.IslandAction("rank4");f.Hover=new Point(79,140);
            Require(f.Hit()=="","exclude unseen species");
            f.IslandAction("tab0");f.Hover=new Point(294,196);f.IslandAction("bucket");
            f.ClearTools();Require(f.DineOnDeck() && f.Stock==11 && !f.ToolsOpen,"one automatic bowl");
            f.SampleTime=4;f.Animate();f.FishLeft=false;
            long tokens=127654321;
            var rates=new[]{500,2000,10000,35000,90000};
            f.Update(new Snapshot{Lifetime=tokens});
            for(int tier=0;tier<rates.Length;tier++){
                f.SampleTime=7+tier*3;
                tokens+=3*rates[tier];f.Update(new Snapshot{Lifetime=tokens});
                Require(f.RainTier==tier && f.RiceFalling,"rain intensity "+tier);
                for(int n=0;n<60 && Directory.Exists("tests/rate-frames");n++){
                    f.SampleTime=7+tier*3+n/20.0;f.Animate();
                    Render(f,"tests/rate-frames/"+(60*tier+n).ToString("D3")+".png",1);
                }
            }
            f.SampleTime=22;f.Update(new Snapshot{Lifetime=tokens});
            Require(!f.RiceFalling && f.Data.Charge==tokens%Snapshot.Capacity,"idle after rain");
            f.Update(new Snapshot{Lifetime=130000000});
            Require(f.Data.Charge==0,"next bowl starts fresh");
            var empty=new Face(new Fishery(Path.Combine(folder,"empty"))){SampleTime=1};
            empty.OpenSea();empty.Update(new Snapshot{Lifetime=9999999});
            empty.Hover=new Point(30,196);empty.IslandAction("bucket");
            Require(empty.Hit()=="" && empty.Data.Charge==9999999,"no spending a partial bowl");
            Require(!empty.DineOnDeck() && empty.Stock==0 && empty.Data.Charge==9999999,"no free partial meal");
        }
        static void CheckBucket(string folder){
            var f=new Face(new Fishery(Path.Combine(folder,"barrel"))){SampleTime=0};
            foreach(int level in new[]{0,36,50}){
                var sample=new Face(new Fishery(Path.Combine(folder,"gauge"))){SampleTime=1,FishLeft=true};
                sample.OpenSea();sample.Update(new Snapshot{Lifetime=level*1000000L});
                string path="tests/gauge-"+level+".png";
                Render(sample,path,2);
                using(var bmp=new System.Drawing.Bitmap(path)){
                    var content=bmp.GetPixel(592,374);
                    Require(content.A==255 && content.R>content.B,"solid wood or rice behind clear scale");
                    Require((bmp.GetPixel(592,414).R>190)==(level!=0),"rice visible at bottom");
                    Require((bmp.GetPixel(592,335).R>190)==(level==50),"only full rice reaches the mouth");
                }
            }
            f.OpenSea();
            f.Update(new Snapshot{Lifetime=121500000});
            Require(!f.RiceFalling && Math.Abs(f.BucketAmount-12.15)<.00001,"load rice without replay");
            Require(Face.Gauge(0)==0 && Face.Gauge(2.25)==2.25 && Face.Gauge(5)==5 && Face.Gauge(5.01)==5 &&
                Face.Gauge(99.9)==5 && Face.Gauge(100.25)==5 && Face.Gauge(999999)==5,"five graduations");
            for(int j=0;j<192;j++){
                f.SampleTime=j/30.0;
                if(j==10)f.Update(new Snapshot{Lifetime=135000000});
                if(j==101)f.Update(new Snapshot{Lifetime=150000000});
                if(j==21)Require(f.RiceFalling && Math.Abs(f.BucketAmount-12.15)<.00001,"first grain still falling");
                if(j==60)Require(f.BucketAmount>12.15 && f.BucketAmount<13.5,"progress while landing");
                if(j==100)Require(!f.RiceFalling && f.BucketAmount==13.5,"partial bowl retained");
                f.Animate();
                if(j==55 || j==185){
                    Render(f,j==55?"tests/rain.png":"tests/full.png",2);
                    f.FishLeft=true;Render(f,j==55?"tests/rain-left.png":"tests/full-left.png",2);
                    f.FishLeft=false;
                }
                if(Directory.Exists("tests/rain-frames"))Render(f,"tests/rain-frames/"+j.ToString("D3")+".png",2);
            }
            f.Update(new Snapshot{Lifetime=150000000});
            Require(!f.RiceFalling && f.BucketAmount==15,"repeated reading earns nothing");
            Require(f.DineOnDeck() && f.BucketAmount==14,"subtract a real meal");
            Require(!f.DineOnDeck() && f.BucketAmount==14,"no second meal while fishing");
            f.Update(new Snapshot{Lifetime=150001000});
            Require(f.RiceFalling,"small usage");
            f.SampleTime+=.1;f.Update(new Snapshot{Lifetime=150002000});
            f.SampleTime+=3;
            Require(Math.Abs(f.BucketAmount-14.0002)<.00001,"overlapping refresh");
            f.ShowCabin();f.Update(new Snapshot{Lifetime=160000000});
            Require(!f.RiceFalling && f.Stock==15,"silent indoor accrual");
            Render(f,"tests/plain-room.png",2);
        }
        static void CheckDisplaySizes(Fishery inventory){
            var f=new Face(inventory){SampleTime=0};
            f.OpenSea();f.ToggleQuick();f.SampleTime=.4;f.LayoutFace();
            System.Windows.Media.RenderOptions.SetBitmapScalingMode(f,System.Windows.Media.BitmapScalingMode.HighQuality);
            var host=new System.Windows.Controls.Border{Child=f};
            try{
                foreach(int percent in new[]{60,80,100}){
                    f.Scale=percent;f.Invalidate();
                    double factor=percent/100.0;
                    f.LayoutFace(new Rect(0,0,2000,2000),factor);
                    Require(Math.Abs(f.Side.Width*factor-126)<.01,"legible menu at "+percent);
                    var bounds=new Size(f.Width*factor,f.Height*factor);
                    f.LayoutTransform=new System.Windows.Media.ScaleTransform(factor,factor);
                    host.Measure(bounds);host.Arrange(new Rect(bounds));host.UpdateLayout();
                    f.Hover=f.LocalPoint(host.TranslatePoint(new Point(f.Side.X*factor+77,f.Side.Y*factor+26),f));
                    Require(f.Hit()=="house","scaled menu hit "+percent);
                    f.Hover=new Point(-1,-1);
                    var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(bounds.Width),
                        (int)Math.Ceiling(bounds.Height),96,96,System.Windows.Media.PixelFormats.Pbgra32);
                    bmp.Render(host);
                    var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
                    png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                    using(var file=File.Create("tests/window-"+percent+".png"))png.Save(file);
                }
            }finally{
                host.Child=null;f.LayoutTransform=System.Windows.Media.Transform.Identity;
            }
        }
        static void CheckHouseAlignment(Fishery inventory){
            var f=new Face(inventory){SampleTime=1};
            System.Windows.Media.RenderOptions.SetBitmapScalingMode(f,System.Windows.Media.BitmapScalingMode.HighQuality);
            foreach(int scale in new[]{60,80,100}){
                f.Scale=scale;
                foreach(string path in new[]{"tab0","tab1","tab2"}){
                    f.OpenSea();f.IslandAction(path);f.IslandAction("tab4");f.SampleTime+=Face.EntryEnd+.1;f.Animate();
                    Require(f.Wide==326 && f.High==306,"room size from "+path);
                    var host=new System.Windows.Controls.Border{Child=f};
                    double zoom=scale*.01;
                    f.LayoutTransform=new System.Windows.Media.ScaleTransform(zoom,zoom);
                    var bounds=new Size(326*zoom,306*zoom);
                    int[] room=null;
                    foreach(bool show in new[]{true,false,true}){
                        if(!show)f.CloseSea();else if(room!=null)f.ShowCabin();
                        f.LayoutFace();host.Measure(bounds);host.Arrange(new Rect(bounds));host.UpdateLayout();
                        var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(bounds.Width),
                            (int)Math.Ceiling(bounds.Height),96,96,System.Windows.Media.PixelFormats.Pbgra32);
                        bmp.Render(host);
                        int w=bmp.PixelWidth;
                        var pixels=new int[w*bmp.PixelHeight];bmp.CopyPixels(pixels,w*4,0);
                        for(int y=(int)Math.Ceiling(274*zoom);y<303*zoom;y++)
                            for(int x=(int)(18*zoom);x<308*zoom;x++)
                                if(show?(uint)pixels[y*w+x]>>24<245:pixels[y*w+x]!=0)
                                    throw new InvalidOperationException("floor to bottom in cabin only "+scale+" "+show+" "+x+","+y+" alpha "+((uint)pixels[y*w+x]>>24));
                        if(room==null)room=pixels;
                        else if(!show){
                            var capture=new System.Windows.Media.Imaging.PngBitmapEncoder();
                            capture.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                            using(var output=File.Create("tests/align-pet-"+scale+".png"))capture.Save(output);
                            int matched=0;
                            for(int y=(int)(63*zoom);y<242*zoom;y++)for(int x=(int)(90*zoom);x<236*zoom;x++){
                                int p=y*w+x;
                                int transparent=255-(int)((uint)pixels[p]>>24);
                                if(transparent>8)continue;
                                // The room contributes at most the remaining alpha to each premultiplied channel.
                                for(int shift=0;shift<24;shift+=8){
                                    int difference=((room[p]>>shift)&255)-((pixels[p]>>shift)&255);
                                    Require(difference>=-2 && difference<=transparent+2,"actor alignment "+path+" "+scale+" "+x+","+y+" "+difference);
                                }
                                matched++;
                            }
                            Require(matched>3000,"visible sprite "+scale+" "+matched);
                        }else Require(System.Linq.Enumerable.SequenceEqual(room,pixels),"restored room "+path+" "+scale);
                        var corner=f.MenuButton;
                        f.Hover=host.TranslatePoint(new Point((corner.X+corner.Width/2)*zoom,(corner.Y+corner.Height/2)*zoom),f);
                        Require(f.Hit()=="quick","corner hit after toggle");
                        f.Hover=new Point(275,299);Require(f.Hit()=="","no action beyond arrow");
                        f.Hover=new Point(275,282);Require(f.Hit()==(show?"tab0":""),"fishing arrow inside room");
                        f.Hover=new Point(-1,-1);
                    }
                    host.Child=null;
                }
            }
            if(!Directory.Exists("tests/glass-frames"))return;
            f=new Face(inventory){SampleTime=0};f.ShowCabin();
            for(int j=0;j<144;j++){
                f.SampleTime=j/30.0;
                if(j==14 || j==84){f.Hover=new Point(299,27);f.ToggleQuick();}
                if(j==30 || j==100)f.Hover=new Point(268,77);
                if(j==45 || j==116){
                    Require(f.Hit()=="house","room toggle");
                    f.PrepareSwitch(false);
                    if(f.InCabin)f.CloseSea();else f.ShowCabin();
                    f.BeginSwitch();
                }
                f.Animate();Render(f,"tests/glass-frames/"+j.ToString("D3")+".png",1);
            }
        }
        static void CheckSidePanels(Fishery inventory){
            var face=new Face(inventory){SampleTime=1};
            face.ShowCabin();
            int original=inventory.State.Placed;
            long coins=inventory.State.Coins;
            face.ToggleQuick();
            foreach(var area in new[]{new Rect(0,0,960,540),new Rect(-630,-190,960,500),new Rect(-64,-352,460,670)}){
                face.LayoutFace(area);
                Require(Math.Abs(face.Side.Right-face.Stage.Right)<135,"menu near corner");
                var side=face.Side;side.Offset(-face.Stage.X,-face.Stage.Y);
                Require(area.Contains(side),"menu in work area");
                face.Hover=face.LocalPoint(new Point(face.Side.X+40,face.Side.Y+26));
                Require(face.Hit()=="house","mapped house switch");
            }
            face.Hover=new Point(240,117);
            Require(face.Hit()=="details","token usage in cabin");
            face.Hover=new Point(240,157);Require(face.Hit()=="music","cabin music");
            face.Hover=new Point(240,197);Require(face.Hit()=="effects","cabin effects");
            face.Hover=new Point(240,237);Require(face.Hit()=="menu","cabin settings last");
            face.Hover=new Point(240,277);Require(face.Hit()=="dismiss","no further cabin rows");
            face.Hover=new Point(240,77);
            Require(face.Hit()=="house","switch off in room");
            face.SampleTime+=.3;Render(face,"tests/room-menu.png",1);
            face.CloseSea();face.ToggleQuick();face.Hover=new Point(240,77);
            Require(face.Hit()=="house" && face.Wide==326 && face.High==306,"switch back from pet");
            face.Hover=new Point(-1,-1);
            face.SampleTime+=.65;Render(face,"tests/pet-menu.png",1);
            face.ClearTools();Render(face,"tests/house-off.png",1);
            face.ShowCabin();
            face.ToggleQuick();face.Hover=new Point(240,77);
            Require(face.Hit()=="house" && face.InCabin,"switch without doorway animation");
            face.Hover=new Point(-1,-1);
            face.ClearTools();Render(face,"tests/house-on.png",1);
            Require(inventory.State.Placed==original && inventory.State.Coins==coins,"toggle preserves home");
            foreach(bool left in new[]{false,true}){
                var pet=new Face(inventory){SampleTime=2,Data=new Snapshot{Lifetime=30000000}};
                pet.ToggleQuick();pet.LayoutFace(new Rect(left?-630:0,0,960,540));
                var start=new Point(pet.Side.X+25,pet.Side.Y+66);
                pet.Hover=pet.LocalPoint(start);
                Require(pet.Hit()=="details" && !pet.HoldingBowl && pet.Stock==3,
                    "usage shortcut from either side never spends rice");
            }
        }
        static void CheckCabin(string folder,Snapshot data){
            CheckPanelContinuity(folder);
            CheckDeckProps(folder);
            CheckBucket(folder);
            Directory.CreateDirectory("tests/entry");
            var stageDir=Path.Combine(folder,"stage");
            var stage=new Fishery(stageDir);
            stage.State.HullTier=stage.State.UnlockedHull=2;stage.State.Coins=100000;
            // Existing layouts must still load unchanged after removal of editing and sales.
            foreach(int id in new[]{0,1,2,3,13,17})stage.State.Placed|=1<<id;
            stage.State.OwnedItems=stage.State.Placed;
            Require(stage.State.Ready() && stage.State.OwnedItems==stage.State.Placed,"read-only furniture");
            CheckPastimes(folder,stage);
            CheckHouseAlignment(stage);
            CheckSidePanels(stage);
            var walk=new Face(stage){SampleTime=0,Data=data};
            walk.OpenSea();walk.ClearTools();
            double stageWidth=walk.Wide,stageHeight=walk.High;
            const int leave=155;
            for(int j=0;j<leave+153;j++){
                walk.SampleTime=j/30.0;
                if(j==15){
                    walk.Hover=new Point(275,282);
                    Require(walk.Hit()=="tab4","house entry target");
                    walk.IslandAction(walk.Hit());walk.Hover=new Point(-1,-1);
                }
                if(j==leave){
                    walk.Hover=new Point(275,282);
                    Require(walk.Hit()=="tab0","walk back control");walk.IslandAction(walk.Hit());
                    walk.Hover=new Point(-1,-1);
                }
                walk.Animate();Require(walk.Wide==stageWidth && walk.High==stageHeight && stageHeight==306,"fixed viewport");
                string frame="tests/entry/"+j.ToString("D3")+".png";
                Render(walk,frame,1);
                if(j==61 || j==92 || j==130 || j==143 || j==165 || j==207){
                    string flipped=Path.Combine(folder,"flipped.png");
                    walk.FishLeft=true;Render(walk,flipped,1);
                    walk.FishLeft=false;
                    bool indoor=j>=130 && j<=165;
                    Require(System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(frame),File.ReadAllBytes(flipped))==indoor,
                        "only the exterior changes direction "+j);
                }
                // Verify total occlusion on both sides of each layout change.
                if(j==117 || j==119 || j==183 || j==185){
                    var bitmap=new System.Windows.Media.Imaging.BitmapImage();
                    using(var input=File.OpenRead(frame)){
                        bitmap.BeginInit();bitmap.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                        bitmap.StreamSource=input;bitmap.EndInit();
                    }
                    var pixels=new int[bitmap.PixelWidth*bitmap.PixelHeight];
                    new System.Windows.Media.Imaging.FormatConvertedBitmap(bitmap,System.Windows.Media.PixelFormats.Bgra32,null,0)
                        .CopyPixels(pixels,bitmap.PixelWidth*4,0);
                    Require(Array.TrueForAll(pixels,p=>p==unchecked((int)0xff000000)),"full blackout "+j);
                }
                // The contents must stay invisible until the character crosses
                // the threshold. Check both the closed and the open doorway.
                if(j==61 || j==77 || j==92 || j==133){
                    int furnished=stage.State.Placed;
                    stage.State.Placed=0;
                    string empty=Path.Combine(folder,"without-items.png");
                    Render(walk,empty,1);
                    stage.State.Placed=furnished;
                    Require(System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(frame),File.ReadAllBytes(empty)),
                        "legacy items do not overlap the new rooms "+j);
                }
            }
            Require(!walk.Returning && walk.AtLake,"complete return");
            walk.IslandAction("tab4");
            walk.Hover=new Point(160,135);
            walk.IslandAction("skip");walk.IslandAction("tab0");
            Require(walk.Hit()=="" && walk.InCabin && walk.Travelling,"entrance cannot be interrupted");
            walk.SampleTime+=Face.EntryEnd+.04;walk.Animate();
            Require(!walk.Travelling && walk.InCabin,"full entrance");
            walk.Hover=new Point(-1,-1);Render(walk,"tests/cabin.png",2);
            walk.IslandAction("tab0");walk.IslandAction("tab4");walk.IslandAction("skip");
            Require(walk.AtLake && walk.Travelling && walk.Hit()=="","return cannot be interrupted");
            var save3=new Fishery.Ledger{Version=3,Coins=42,Meals=7,Pending=6,Next=630000000000000000L,
                OwnedItems=15,Placed=13,LastFish=44,Bag=new int[45],Caught=new int[45],LegacyBag=new int[45]};
            save3.Caught[44]=save3.Bag[44]=3;
            var data3=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(save3);
            var old=Directory.CreateDirectory(Path.Combine(folder,"stageOld")).FullName;
            var previous=Path.Combine(old,"island-v3.json");
            File.WriteAllText(previous,data3);
            var upgraded=new Fishery(old);
            Require(!upgraded.Damaged && upgraded.State.Bag.Length==Fishery.Count && upgraded.State.Bag[44]==3 &&
                upgraded.State.Coins==42 && upgraded.State.Placed==13 && upgraded.State.Pending==6 &&
                upgraded.Settle(save3.Next)==1 && File.ReadAllText(previous)==data3,"unchanged v3 inventory and queue");
        }
    }
}

