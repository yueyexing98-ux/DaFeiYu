using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using SkiaSharp;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Pulse {
    internal static class PortableCheck {
        internal static void Need(bool ok,string description){
            if(!ok)throw new InvalidDataException("Check failed: "+description);
        }
        static void Paint(Face face,string name,double zoom=2,StartupNotice note=null){
            face.LayoutFace();
            var w=note==null?face.Width:StartupNotice.Width;
            var h=note==null?face.Height:StartupNotice.Height;
            using var bitmap=new SKBitmap((int)Math.Ceiling(w*zoom),(int)Math.Ceiling(h*zoom),SKColorType.Bgra8888,SKAlphaType.Premul);
            using var canvas=new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);canvas.Scale((float)zoom);
            using(var dc=new System.Windows.Media.DrawingContext(canvas)){
                if(note==null)face.Paint(dc);else face.PaintNotice(dc,note);
            }
            canvas.Flush();
            if(name==null)return;
            Need(bitmap.Pixels.Count(x=>x.Alpha>127)>800,"empty frame "+name);
            using var data=bitmap.Encode(SKEncodedImageFormat.Png,96);
            using var file=File.Create(name+".png");
            data.SaveTo(file);
        }
        internal static int Run(){
            var temp=DesktopProgram.Sandbox;
            var data=SourceCheck.Run(Path.Combine(temp,"meters"));
            Need(data.Sources.Length==7 && data.Sum(30).total_tokens==125969,"usage totals");
            data.Lifetime+=10000000;
            var pantry=new Fishery(temp);
            var face=new Face(pantry,new Random(91)){SampleTime=3,Data=data};
            var note=new StartupNotice();
            Need(StartupNotice.Enabled,"reminder enabled by default");
            Paint(face,"startup",2,note);
            note.Toggle(true);
            Need(note.Muted && !StartupNotice.Enabled,"persist reminder preference");
            Paint(face,"startup-checked",2,note);
            note.Toggle(false);
            Need(StartupNotice.Enabled && !note.Muted,"reset reminder preference");
            foreach(var area in new[]{new Rect(-1920,-60,1920,1080),new Rect(0,0,320,255)}){
                var card=StartupNotice.Placement(area,new Rect(area.Left,area.Top,340,330));
                Need(card.X>=area.X && card.Y>=area.Y && card.Right<=area.Right+.01 && card.Bottom<=area.Bottom+.01,"notice fits screen");
            }
            Paint(face,"pet");
            Need(face.CanGrab(new Point(163,135)) && !face.CanGrab(new Point(10,20)),"pet hit map");
            face.Tap(new Point(163,135));face.SampleTime+=.48;Paint(face,"tap");
            face.Details=true;Paint(face,"usage");face.Select("sources");Paint(face,"sources");
            face.Select("sources-next");Paint(face,"sources-more");face.Select("sources-prev");
            face.Select("report-minimax");Need(face.Report.Lifetime==8400 && face.Data.Full==1,"filter");
            Paint(face,"minimax");face.Details=false;
            foreach(string routine in new[]{"walk","hum","stretch","dictionary","nap"}){
                face.EndTrial();face.Play(routine);
                for(int i=0;i<10;i++){
                    face.SampleTime+=.43;face.Animate();Paint(face,i==5?routine:null);
                }
            }
            face.EndTrial();face.OpenSea();
            face.SampleTime+=5;face.Animate();Paint(face,"deck");
            Need(face.DineOnDeck(),"auto feed");
            face.SampleTime+=3;face.Animate();Paint(face,"fishing");
            Need(pantry.State.Meals==1 && new Fishery(temp).State.Meals==1,"portable save");
            foreach(bool deck in new[]{true,false}){
                if(!deck){face.ShowCabin();face.Play("dictionary");face.SampleTime+=4;Paint(face,null);}
                face.PrepareSwitch(deck);face.CloseSea();face.BeginSwitch();
                face.SampleTime+=.29;face.Animate();Paint(face,deck?"switch-deck":"switch-room");
                Need(face.Switching && face.SmoothMotion,"mode change out");
                face.SampleTime+=.31;face.Animate();Paint(face,null);
                Need(!face.Switching && !face.Island && (deck || face.Reading),"settled on desktop");
                face.PrepareSwitch(deck);if(deck)face.OpenSea();else face.ShowCabin();face.BeginSwitch();
                face.SampleTime+=.29;face.Animate();Paint(face,null);
                Need(face.Switching && face.SmoothMotion,"mode change in");
                face.SampleTime+=.31;face.Animate();Paint(face,null);
                Need(!face.Switching && face.Island && (deck || face.Reading),"settled in ship");
            }
            face.EndTrial();face.OpenSea();
            for(int tier=1;tier<=4;tier++){
                pantry.State.HullTier=tier;pantry.State.UnlockedHull=4;
                face.IslandAction("tab4");face.SampleTime+=6;face.Animate();
                Paint(face,"cabin-"+tier);
                for(int room=1;room<tier-1;room++){
                    face.IslandAction("nextRoom");Need(face.Travelling,"crossing "+tier);
                    face.SampleTime+=1.65;face.Animate();Paint(face,null);
                    face.SampleTime+=1.75;face.Animate();Paint(face,"cabin-"+tier+"-"+room);
                    Need(face.CabinIndex==room && !face.Travelling,"arrival");
                }
                face.IslandAction("tab0");face.SampleTime+=5;face.Animate();
            }
            var migration=Path.Combine(temp,"harbor16");
            Directory.CreateDirectory(migration);
            File.WriteAllText(Path.Combine(migration,"island-v6.json"),
                "{\"Version\":6,\"HullTier\":4,\"UnlockedHull\":4,\"OwnedRods\":7,\"Rod\":2,\"GearLevel\":[1,2,0,0],\"Coins\":12000,\"AutoRods\":2,\"AutoProgress\":[123,0]}");
            var direct=new Fishery(Path.Combine(migration,"direct"));
            direct.State.Coins=Fishery.HullPrice[3];
            Need(direct.BuyHull(4) && direct.State.Coins==0 && direct.SwitchHull(1) &&
                !direct.SwitchHull(2) && !direct.SwitchHull(3) && direct.SwitchHull(4),"coin-only purchase");
            var bank=new Fishery(migration);
            Need(!bank.Damaged && bank.State.Coins==12240 && bank.State.Rod==4 && bank.State.AutoProgress[0]==123,"v6 credit");
            Need(bank.BuyAutoRod() && bank.UpgradeAutoRod(2) && new Fishery(migration).State.AutoLevels[2]==1,"upgrade");
            var trip=new Face(bank){SampleTime=2,Data=new Snapshot{Lifetime=100L*Snapshot.Capacity}};
            trip.OpenSea();Paint(trip,"three-rods");
            trip.IslandAction("tab4");trip.SampleTime+=1.24;trip.Animate();Paint(trip,"back");
            trip.Hover=new Point(274,282);Need(trip.Hit()=="walkBack","walkBack button");
            trip.IslandAction(trip.Hit());trip.SampleTime+=.23;trip.Animate();Paint(trip,"turn");
            Need(trip.Returning && trip.Travelling,"pivot lock");
            trip.SampleTime+=2;trip.Animate();Need(trip.AtLake && !trip.Travelling && trip.Stock==100,"arrival");
            trip.IslandAction("tab2");Paint(trip,"rods");trip.IslandAction("tab5");Paint(trip,"shipyard");
            var tab=trip.Side.Location+new Vector(125,36);
            Need(trip.BeginPanelPress(tab,tab,1) && trip.Hit()=="tab2","panel tap");
            trip.SampleTime+=.20;
            Need(trip.MovePanelPress(tab+new Vector(60,42),new Rect(0,0,1700,1200),new Point(),1) &&
                !trip.FinishPanelPress(tab,tab),"panel drag does not switch tabs");
            Need(Face.Gauge(100.12)==5 && Face.Gauge(1.35)==1.35,"full rice");
            face.IslandAction("tab3");Paint(face,"atlas");
            var mix=new HarborMix();mix.Prepare();mix.Play(Cue.Piano,62);
            var buffer=new short[4096];mix.Render(buffer,2048,false,true);
            Need(buffer.Any(x=>x!=0),"piano");
            mix.Render(buffer,2048,true,false);
            Need(mix.Position==2048 && HarborMix.Cycle>32000*400,"stream guitar");
            mix.Dispose();
            const string result="PASS: startup notice, dynamic sources, Codex, Claude Code, DSH, MiniMax, standard sessions, OTLP, shared meals, storage, click mask, actions, deck, all rooms, atlas, audio mix, v6 migration, third auto rod, turn and return.";
            File.WriteAllText("self-check.txt",result);Console.WriteLine(result);
            return 0;
        }
    }
    partial class Widget {
        async Task Until(Func<bool> done,string note){
            var t=Stopwatch.StartNew();
            while(!done() && t.Elapsed.TotalSeconds<40)await Task.Delay(60);
            PortableCheck.Need(done(),note);
        }
        async void WindowChecks(){
            int code=1;
            try{
                await Until(()=>view.FrameCount>0 && face.Data!=null,"startup");
                PortableCheck.Need(UsageReader.Local.StartsWith(DesktopProgram.Sandbox,StringComparison.Ordinal),"sandbox");
                await Until(()=>notice!=null && notice.Art.FrameCount>0,"startup notice window");
                var welcome=notice;
                var page=(Canvas)((Viewbox)welcome.Content).Child;
                await Until(()=>page.Opacity>.98,"notice fade in");
                string visited=null;
                welcome.OpenLink=url=>visited=url;
                Button KeyAt(int index){
                    var r=StartupNotice.Targets[index];
                    var hit=page.InputHitTest(new Avalonia.Point(r.X+r.Width/2,r.Y+r.Height/2));
                    var button=hit as Button??(hit as Avalonia.Visual)?.FindAncestorOfType<Button>();
                    PortableCheck.Need(button!=null && button==page.Children[index+1],"notice hit "+index);
                    return button;
                }
                void PressKey(int index){
                    var key=KeyAt(index);
                    PortableCheck.Need(key.Focus(),"notice keyboard focus "+index);
                    key.RaiseEvent(new KeyEventArgs{RoutedEvent=InputElement.KeyDownEvent,Key=Key.Space});
                    key.RaiseEvent(new KeyEventArgs{RoutedEvent=InputElement.KeyUpEvent,Key=Key.Space});
                }
                PressKey(StartupNotice.Author);
                PortableCheck.Need(visited==StartupNotice.AuthorUrl,"author destination");
                PressKey(StartupNotice.Project);
                PortableCheck.Need(visited==StartupNotice.ProjectUrl,"repository destination");
                PressKey(StartupNotice.Skip);
                PortableCheck.Need(welcome.Note.Muted && !StartupNotice.Enabled,"remember checkbox");
                KeyAt(StartupNotice.Close);
                PressKey(StartupNotice.Done);
                await Until(()=>notice==null,"reminder dismissed");
                Restore();
                PortableCheck.Need(notice==null,"restore without duplicate reminder");
                if(OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())PortableCheck.Need(shape.Active,"transparent window input support");
                PortableCheck.Need(face.Data.Sources.Length==0,"no default list");
                var path=Directory.CreateDirectory(Path.Combine(DesktopProgram.Sandbox,".claude","projects","test")).FullName;
                var line="{\"type\":\"assistant\",\"timestamp\":\""+DateTime.UtcNow.ToString("o")+"\",\"message\":{\"id\":\"live-1\",\"usage\":{\"input_tokens\":37,\"output_tokens\":5}}}\n";
                File.WriteAllText(Path.Combine(path,"example.jsonl"),line+line);
                await Until(()=>face.Data.Lifetime==42,"poll new usage");
                PortableCheck.Need(face.Data.Sources.Length==1 && face.Data.Sources[0].Id=="claude","auto-detected Claude");
                foreach(string scene in new[]{"deck","cabin","pet"}){
                    if(scene=="deck")OpenIsland();
                    if(scene=="cabin")OpenCabin();
                    if(scene=="pet")LeaveIsland();
                    long start=view.FrameCount;view.InvalidateVisual();
                    await Until(()=>view.FrameCount>start,"scene paint "+scene);
                    var key=face.MenuButton;
                    PressAt(new Point(face.Stage.X+key.X+key.Width/2,face.Stage.Y+key.Y+key.Height/2),1,System.Windows.Input.ModifierKeys.None,true);
                    SyncPanels();
                    PortableCheck.Need(face.QuickOpen,"quick panel "+scene);
                    var rect=face.Side;
                    PressAt(new Point(rect.X+rect.Width*.45,rect.Y+68/displayScale),1,System.Windows.Input.ModifierKeys.None,true);
                    SyncPanels();
                    PortableCheck.Need(face.Details && face.PanelClear,"usage "+scene);
                    face.Select("sources");face.Select("report-claude");
                    PortableCheck.Need(!face.SourcesOpen && face.Report==face.Data.Sources[0].Data,"usage selection");
                    DismissPanel();
                }
                ChangeMeter("claude");await Until(()=>face.MeterBusy=="" && !face.Data.Sources[0].Enabled,"pause source");
                ChangeMeter("claude");await Until(()=>face.MeterBusy=="" && face.Data.Sources[0].Enabled,"enable source");
                PortableCheck.Need(face.Data.Full==0 && face.Data.Report("claude").Lifetime==42,"active usage");
                var message="PASS: actual window, startup notice, links, checkbox, first-level menus on deck, cabin, pet, source switch, live 1 s scan, deduplication. Frames="+view.FrameCount;
                File.WriteAllText("window-check.txt",message);Console.WriteLine(message);
                code=0;
            }catch(Exception e){DesktopProgram.Log(e);}
            if(Avalonia.Application.Current.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)desktop.Shutdown(code);
        }
    }
}
