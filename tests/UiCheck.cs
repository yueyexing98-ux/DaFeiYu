using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pulse {
    partial class Program {
        // All samples are drawn from the real WPF controls with a synthetic ledger.
        static void CheckUi(string folder){
            var inventory=new Fishery(Path.Combine(folder,"interface"));
            var ledger=inventory.State;
            ledger.HullTier=ledger.UnlockedHull=2;ledger.Coins=768;ledger.Placed=1|2|8|16;ledger.Meals=14;
            int[] ids={4,5,7,8,3,15,18,13,23};
            foreach(int id in ids)ledger.Bag[id]=ledger.Caught[id]=id%3+1;
            ledger.LastFish=ids[0];
            var now=new DateTime(2026,12,18,19,25,30);
            var data=new Snapshot{Lifetime=266825000,Now=now,Files=3,
                Quota=new Limits{secondary=new WindowLimit{window_minutes=10080,used_percent=32,
                    resets_at=new DateTimeOffset(now.Date.AddDays(3)).ToUnixTimeSeconds()}}};
            int[] series={1,1,4,3,4,8,12,7,6,9,5,2,1,2,6,11,7,14,19,8,7,11,9,4,3,5,9};
            for(int i=0;i<series.Length;i++){
                long total=85000*series[i];
                data.Bins[now.Date.AddMinutes(360+30*i)]=new Usage{total_tokens=total,
                    input_tokens=total*9/10,cached_input_tokens=total*7/10,output_tokens=total/10};
            }
            var room=new Face(inventory){SampleTime=0,Data=data,Scale=100};
            room.ShowCabin();room.ToggleQuick();room.SampleTime=2;
            var deck=new Face(inventory){SampleTime=1,Data=data,Scale=100};
            deck.OpenSea();
            var pet=new Face(inventory){SampleTime=0,Data=data,Scale=100};
            pet.ToggleQuick();pet.SampleTime=1;
            var fish=new Face(inventory){SampleTime=0,Data=data};
            fish.FloatingPanels=true;fish.OpenSea();fish.IslandAction("tab1");
            var settings=new Face(inventory){SampleTime=0,Data=data,Overlay="menu"};
            var quick=new Face(inventory){SampleTime=0,Data=data};
            quick.OpenSea();quick.ToggleQuick();quick.SampleTime=.3;
            var details=new Face(inventory){SampleTime=0,Data=data,Details=true};
            // Keep a compact review image of the actual first-level menus.
            var strip=new DrawingVisual();
            using(var dc=strip.RenderOpen()){
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(236,242,246)),null,new Rect(0,0,1280,346));
                Action<Face,double> place=(view,x)=>{
                    view.LayoutFace();
                    view.Measure(new Size(view.Width,view.Height));
                    view.Arrange(new Rect(0,0,view.Width,view.Height));view.UpdateLayout();
                    dc.PushTransform(new TranslateTransform(x,20));
                    var bounds=new Rect(0,0,view.Width,view.Height);
                    dc.DrawRectangle(new VisualBrush(view){AutoLayoutContent=false,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=bounds},null,bounds);
                    dc.Pop();
                };
                place(quick,18);place(room,495);place(pet,880);
            }
            var stripImage=new RenderTargetBitmap(1920,519,144,144,PixelFormats.Pbgra32);
            stripImage.Render(strip);
            var review=new PngBitmapEncoder();review.Frames.Add(BitmapFrame.Create(stripImage));
            using(var file=File.Create("tests/menus.png"))review.Save(file);
            var report=new Face(inventory){SampleTime=2,Data=data,Scale=100};
            report.ShowCabin();report.Details=true;
            Render(report,"tests/usage.png",2);
            CheckPetControls(inventory);
            CheckResize(inventory);
            foreach(bool light in new[]{true,false}){
                var board=new DrawingVisual();
                using(var ctx=board.RenderOpen()){
                    ctx.DrawRectangle(new SolidColorBrush(light?Color.FromRgb(240,244,249):Color.FromRgb(12,24,42)),
                        null,new Rect(0,0,1320,840));
                    Action<Face,double,double,bool> draw=(face,x,y,panel)=>{
                        RenderOptions.SetBitmapScalingMode(face,BitmapScalingMode.HighQuality);
                        face.LayoutFace();
                        if(panel && face.SeparatePanel){
                            ctx.PushTransform(new TranslateTransform(x,y));
                            face.RenderPanel(ctx,1);
                            ctx.Pop();
                            return;
                        }
                        face.Measure(new Size(face.Width,face.Height));
                        var full=new Rect(0,0,face.Width,face.Height);
                        face.Arrange(full);face.UpdateLayout();
                        var src=panel?face.Side:full;
                        var brush=new VisualBrush(face){AutoLayoutContent=false,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=src};
                        ctx.DrawRectangle(brush,null,new Rect(x,y,src.Width,src.Height));
                    };
                    draw(room,27,22,false);draw(deck,502,22,false);draw(pet,845,22,false);
                    draw(fish,18,369,true);draw(quick,545,419,true);draw(settings,706,419,true);draw(details,927,349,true);
                }
                var bitmap=new RenderTargetBitmap(1980,1260,144,144,PixelFormats.Pbgra32);
                bitmap.Render(board);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                using(var file=File.Create(light?"tests/ui-light.png":"tests/ui-dark.png"))png.Save(file);
            }
            CheckPanelGestures(inventory);
            // Popups retain logical type size at all three artwork scales, including
            // on a monitor whose origin is to the left of the primary display.
            foreach(int percent in new[]{60,80,100}){
                double zoom=percent/100.0;
                foreach(var bounds in new[]{new Rect(-640,-525,976,840),new Rect(-640,0,976,840)}){
                    pet.LayoutFace(bounds,zoom);
                    Require(pet.PanelClear,"keep docked pet clear "+percent);
                    pet.Hover=pet.LocalPoint(new Point(pet.Side.Left+46/zoom,pet.Side.Top+26/zoom));
                    Require(pet.Hit()=="house","docked menu mapping "+percent);
                }
                foreach(bool left in new[]{true,false}){
                    fish.FishLeft=left;
                    fish.IslandAction("tab0");fish.Hover=new Point(left?246:80,228);
                    fish.IslandAction("creel");
                    var area=new Rect(-560,-330,1240,1260);
                    fish.LayoutFace(area,zoom);
                    Require(area.Contains(fish.Side) && fish.Side.Contains(fish.Hover),"fish panel on monitor");
                    Require(Math.Abs(fish.Side.Width*zoom-492)<.01,"fish panel readable "+percent);
                    foreach(var size in new[]{new Size(1280,752),new Size(1240,900),new Size(1024,700)}){
                        double width=size.Width/zoom,height=size.Height/zoom;
                        var work=new Rect((326-width)/2,(306-height)/2,width,height);
                        fish.LayoutFace(work,zoom);
                        var barrel=new Point(left?297:29,168);
                        Require(work.Contains(fish.Side) && !fish.Side.Contains(barrel),"accessible barrel after clamping");
                        Require(Math.Abs(fish.Side.Width*zoom-492)<.01,"creel retains control size");
                        var gap=Math.Max(fish.Hover.X-fish.Side.Right,fish.Side.Left-fish.Hover.X);
                        Require(gap<=84 && fish.Side.Top<=fish.Hover.Y && fish.Side.Bottom>=fish.Hover.Y,"near creel click");
                    }
                    var view=new IslandPanelView(fish){Zoom=zoom};
                    fish.Hover=fish.LocalPoint(view.ToScene(new Point(106,34)));
                    Require(fish.Hit()=="tab2","rod tab under cursor "+percent);
                }
            }
        }
        static void CheckPanelGestures(Fishery inventory){
            foreach(bool separate in new[]{true,false})foreach(int percent in new[]{60,80,100}){
                double zoom=percent*.01;
                var fish=new Face(inventory){SampleTime=1,Scale=percent,FloatingPanels=separate};
                fish.OpenSea();fish.IslandAction("creel");
                var area=new Rect(-1400,0,1400,940);
                var origin=new Point(-730,290);
                fish.LayoutFace(new Rect((area.X-origin.X)/zoom,(area.Y-origin.Y)/zoom,area.Width/zoom,area.Height/zoom),zoom);
                Func<Point,Point> screen=raw=>origin+(raw-fish.Stage.Location)*zoom;
                Func<double,double,Point> local=(x,y)=>fish.Side.Location+new Vector((x+2)/zoom,(y+2)/zoom);
                var before=screen(fish.Side.Location);
                var sale=local(390,374);
                Require(fish.BeginPanelPress(sale,screen(sale),zoom),"short press");
                fish.SampleTime+=.18;
                Require(fish.FinishPanelPress(sale,screen(sale)),"normal click stays responsive");
                Require(fish.BeginPanelPress(sale,screen(sale),zoom) && fish.Hit()=="all","press sale");
                fish.SampleTime+=.19;
                Require(!fish.PanelHeld && !fish.MovePanelPress(screen(sale)+new Vector(12,0),area,origin,zoom) &&
                    !fish.FinishPanelPress(sale,screen(sale)),"fast sweep is not a sale");
                Require(fish.BeginPanelPress(sale,screen(sale),zoom),"hold without dragging");
                fish.SampleTime+=.20;
                Require(fish.PanelHeld && !fish.MovePanelPress(screen(sale)+new Vector(2,1),area,origin,zoom) &&
                    !fish.FinishPanelPress(sale,screen(sale)),"holding with jitter cannot sell or move");
                Require(fish.BeginPanelPress(sale,screen(sale),zoom),"hold sale");
                fish.SampleTime+=.20;
                Vector shift=new Vector(-119,-86);
                Require(fish.MovePanelPress(screen(sale)+shift,area,origin,zoom) &&
                    (screen(fish.Side.Location)-before-shift).Length<.01,"only panel follows drag");
                var end=local(390,374);
                Require(!fish.FinishPanelPress(end,screen(end)),"no sale after drag");
                var tab=local(125,34);
                Require(fish.BeginPanelPress(tab,screen(tab),zoom) && fish.Hit()=="tab2" &&
                    fish.FinishPanelPress(tab,screen(tab)),"tab at moved position");
                fish.IslandAction("tab2");
                Require(!fish.LayoutPending && (screen(fish.Side.Location)-before-shift).Length<.01,"panel stays through tab change");
                var buy=local(400,162);
                Require(fish.BeginPanelPress(buy,screen(buy),zoom) && fish.Hit()=="buyRod1","purchase button");
                fish.SampleTime+=.5;
                Require(fish.MovePanelPress(new Point(3000,-500),area,origin,zoom),"offscreen drag");
                var corner=screen(fish.Side.Location);
                Require(Math.Abs(corner.X+492)<.01 && Math.Abs(corner.Y)<.01,"clamp to work area");
                fish.CancelPanelPress();
                Require(!fish.FinishPanelPress(buy,screen(buy)),"lost capture cancels purchase");
            }
        }
        static void CheckPetControls(Fishery inventory){
            foreach(int percent in new[]{60,80,100})foreach(bool mini in new[]{false,true}){
                double zoom=percent/100.0;
                var pet=new Face(inventory){SampleTime=0,Scale=percent,Mini=mini};
                var area=new Rect(0,0,1500,920);
                pet.LayoutFace(area,zoom);
                var button=pet.MenuButton;
                Require(button.Left>(mini?87:163) && button.Right<=(mini?146:239) &&
                    button.Top>0 && button.Bottom<=(mini?44:64),"pet menu close to hair");
                Require(Math.Abs(button.Width*zoom-(mini?25:29))<.001,"constant menu diameter");
                pet.Hover=new Point(button.X+button.Width*.5,button.Y+button.Height*.5);
                Require(pet.Hit()=="quick","pet button mapping");
                pet.ToggleQuick();pet.LayoutFace(area,zoom);
                Require(pet.PanelClear && pet.Side.X-button.Right<=26,"pet menu beside button");
                string[] rows={"house","details","effects","menu"};
                for(int i=0;i<rows.Length;i++){
                    pet.Hover=pet.LocalPoint(new Point(pet.Side.X+60/zoom,pet.Side.Y+(8+(i+.5)*(mini?34:40))/zoom));
                    Require(pet.Hit()==rows[i],"pet menu row "+rows[i]);
                }
                pet.Hover=new Point(pet.Wide-68,57+4*(mini?34:40)+9);
                Require(pet.Hit()=="dismiss","no retired controls");
                pet.ClearTools();
            }
            var actor=new Face(inventory){SampleTime=0};
            string command="";
            actor.Command=item=>command=item;
            actor.Select("act0");actor.Select("try");
            Require(command=="","previews only in tests");
            string[] choices={"pin","mini","hide","exit"};
            for(int i=0;i<choices.Length;i++){
                actor.Select("menu");actor.LayoutFace();
                Require(actor.PanelClear && actor.Side.Height==136,"exactly four settings");
                actor.Hover=actor.LocalPoint(new Point(actor.Side.X+50,actor.Side.Y+23+30*i));
                actor.Select(actor.Hit());Require(command==choices[i],"setting "+choices[i]);
            }
        }
        static Rect PanelOnScreen(Face f,Point scene,double zoom){
            var side=f.Side;
            side.Offset(-f.Stage.X,-f.Stage.Y);
            side.Scale(zoom,zoom);
            side.Offset(scene.X,scene.Y);
            return side;
        }
        // Exercise the same layout path as the tray, quick menu and settings.
        // All coordinates are monitor DIPs, including negative monitor origins.
        static int CheckResize(Fishery inventory){
            int checks=0;
            string[] screens={"pet","mini","cabin","lake","menu","miniMenu","lakeDetails","cabinDetails","miniDetails","details","creel","tab2","tab3","tab5","bucket"};
            foreach(string screen in screens)foreach(int percent in new[]{60,80,100})
            foreach(var area in new[]{new Rect(0,0,1920,1040),new Rect(-960,-110,960,540)})
            foreach(double x in new[]{0,.5,1})foreach(double y in new[]{0,.5,1}){
                var f=new Face(inventory){SampleTime=0,Scale=percent,FloatingPanels=true,Mini=screen.StartsWith("mini"),FishLeft=x>.4};
                switch(screen){
                    case "lake": f.OpenSea();f.ToggleQuick();break;
                    case "cabin": f.ShowCabin();f.ToggleQuick();break;
                    case "pet": case "mini": f.ToggleQuick();break;
                    case "lakeDetails": f.OpenSea();f.Details=true;break;
                    case "cabinDetails": f.ShowCabin();f.Details=true;break;
                    case "miniDetails": case "details": f.Details=true;break;
                    case "miniMenu":f.Overlay="menu";break;
                    case "creel": case "tab2": case "tab3": case "tab5": case "bucket": f.OpenSea();break;
                    default:f.Overlay=screen;break;
                }
                double zoom=percent*.01;
                var scene=new Point(area.Left+x*(area.Width-f.StageSize.Width*zoom),area.Top+y*(area.Height-f.StageSize.Height*zoom));
                var available=new Rect((area.X-scene.X)/zoom,(area.Y-scene.Y)/zoom,area.Width/zoom,area.Height/zoom);
                f.LayoutFace(available,zoom);
                var cursor=new Point();
                if(f.AtLake && !f.QuickOpen && !f.Details){
                    f.Hover=new Point(screen=="bucket"?30:87,201);
                    if(f.FishLeft)f.Hover=new Point(326-f.Hover.X,f.Hover.Y);
                    cursor=new Point(scene.X+f.Hover.X*zoom,scene.Y+f.Hover.Y*zoom);
                    f.IslandAction(screen);f.LayoutFace(available,zoom);
                }
                var panel=screen=="bucket"?Rect.Empty:PanelOnScreen(f,scene,zoom);
                if(f.QuickOpen || f.Details || screen=="menu")
                    cursor=new Point(panel.Left+(f.Details?123:59),panel.Top+(screen=="menu"?53:f.Mini && !f.Details?59:68));
                foreach(int command in new[]{60,80,100,60,100,80}){
                    string tag=screen+" "+f.Scale+" "+command+" "+scene+" "+area;
                    f.Scale=command;f.WakeUI();
                    double next=f.Scale*.01;
                    if(zoom!=next)scene=f.ResizeScene(area,scene,zoom,next);
                    zoom=next;
                    checks++;
                    var full=area;full.Inflate(.001,.001);
                    Require(full.Contains(new Rect(scene,new Size(f.Stage.Width*zoom,f.Stage.Height*zoom))),"scene on monitor "+tag);
                    Require(!f.LayoutPending && Math.Abs(f.MenuButton.Width*zoom-(f.Island?34:f.Mini?25:29))<.001,"stable controls "+tag);
                    var local=new Point((cursor.X-scene.X)/zoom,(cursor.Y-scene.Y)/zoom);
                    if(screen=="bucket"){
                        Require(f.OverFeedButton(local),"barrel under pointer "+tag);
                        continue;
                    }
                    var updated=PanelOnScreen(f,scene,zoom);
                    Require((panel.TopLeft-updated.TopLeft).Length<.001 && (panel.BottomRight-updated.BottomRight).Length<.001,
                        "fixed panel "+tag+" "+panel+" "+updated);
                    Require(full.Contains(updated),"panel on monitor "+tag);
                    if(!f.Island || f.CompactStage)Require(f.PanelClear,"visible scene "+tag+" "+panel);
                    if(f.QuickOpen || f.Details || screen=="menu"){
                        f.Hover=f.LocalPoint(new Point(local.X+f.Stage.X,local.Y+f.Stage.Y));
                        Require(f.Hit()==(screen=="menu"?"item1":f.Details?"7":"details"),"repeat click at same position "+tag);
                    }
                }
            }
            return checks;
        }
    }
}
