using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pulse {
    partial class Face {
        // The film and seam measurements need a finite clip, including the
        // original closing gesture. Interactive reading waits for the user.
        internal void PlayClip(string name){Play(name);holdBook=false;}
        internal static readonly string[] Acts={"wave","walk","stretch","hum","nap","tail-sway","think","dictionary"};
        static readonly string[] labels={"招手","散步","伸懒腰","哼歌","打盹与醒来","摆尾","思考","看书"};
        internal PuppetPose LastDrawnPose {get{return visiblePose;}}
        internal double NextBiteSample {get{return (book.Next-630000000000000000L)/(double)TimeSpan.TicksPerSecond;}}
        internal void DrawFrontRoom(DrawingContext context){
            var prior=g;g=context;
            try{PaintInterior(0);}
            finally{g=prior;}
        }
        // Only the demo's private fishery runs on a shortened wait. Each
        // character action and doorway transition keeps its normal wall time.
        long reelTimeSkip;
        internal void VoyageCue(int frame){
            switch(frame){
                case 0: Data=new Snapshot{Lifetime=36820000};ShowCabin();break;
                case 26: IslandAction("tab0");break;
                case 287: Hover=new Point(30,189);IslandAction("bucket");break;
                case 318: ClearTools();DineOnDeck();Hover=new Point(-1,-1);
                    reelTimeSkip=book.Next-FishingUtc-15*TimeSpan.TicksPerSecond;break;
                case 600: distraction=Distraction.Snack;thoughtStart=Now;break;
                case 898: distraction=Distraction.Doze;thoughtStart=Now;break;
                case 1515: IslandAction("tab4");break;
            }
            Animate();LayoutFace();
        }
        internal void ReverseCue(int frame){
            if(frame==0){
                SampleTime=0;Data=new Snapshot{Lifetime=1002876543};
                book.HullTier=book.UnlockedHull=4;book.AutoRods=3;book.Land(4,93);
                FishLeft=true;OpenSea();
            }
            SampleTime=6+frame/60.0;
            switch(frame){
                case 30:case 285:IslandAction("tab4");break;
                case 143:case 663:case 956:IslandAction("walkBack");break;
                case 560:IslandAction("nextRoom");break;
                case 803:IslandAction("tab0");break;
            }
            Animate();LayoutFace();
        }
        internal void SternCue(int frame){
            if(frame==0){
                SampleTime=0;Data=new Snapshot{Lifetime=968765433};
                book.HullTier=1;book.Land(4,93);FishLeft=true;OpenSea();DineOnDeck();
            }
            SampleTime=6+frame/60.0;
            switch(frame){
                case 102:IslandAction("tab4");break;
                case 382:IslandAction("tab0");break;
                case 665:Hover=new Point(296,196);IslandAction("bucket");break;
                case 773:ClearTools();break;
            }
            Animate();LayoutFace();
        }
        internal void ModeCue(int frame){
            if(frame==0){
                Data=new Snapshot{Lifetime=36820000};
                book.HullTier=book.UnlockedHull=2;FishLeft=true;
                for(int i=0;i<19;i++)book.Land(i,93);
                OpenSea();
                if(!DineOnDeck())throw new InvalidOperationException("Could not prepare reel meal");
                reelTimeSkip=book.Next-FishingUtc-6*TimeSpan.TicksPerSecond;
            }
            if(frame==707 || frame==1260){
                PrepareSwitch(AtLake);CloseSea();BeginSwitch();
            }
            if(frame==789 || frame==1341){
                PrepareSwitch(frame==789);
                if(frame==789)OpenSea();else ShowCabin();
                BeginSwitch();
            }
            if(frame==963)IslandAction("tab4");
            Animate();LayoutFace();
        }
        internal void DrawVoyage(DrawingContext dc){OnRender(dc);}
        internal static string ReelTitle(int index) {
            return labels[index];
        }
    }
    partial class Program {
        // Feed opaque pixels straight to FFmpeg. This code runs only for --showreel.
        static void Showreel() {
            var target=Environment.GetEnvironmentVariable("PULSE_REEL_OUTPUT");
            if(String.IsNullOrWhiteSpace(target))
                target=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"original-motion.mp4");
            target=Path.GetFullPath(target);
            if(!String.Equals(Path.GetExtension(target),".mp4",StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Showreel output must be an MP4 file.");
            var directory=Path.GetDirectoryName(target);
            Directory.CreateDirectory(directory);
            var temp=Path.Combine(directory,".reel-"+Guid.NewGuid().ToString("N")+".mp4");
            var encoder=Environment.GetEnvironmentVariable("PULSE_FFMPEG");
            string frontMode=Environment.GetEnvironmentVariable("PULSE_REEL_FRONT");
            string action=Environment.GetEnvironmentVariable("PULSE_REEL_STROLL")=="1"?"walk":
                          Environment.GetEnvironmentVariable("PULSE_REEL_WAVE")=="1"?"wave":null;
            bool front=action!=null || frontMode=="1" || frontMode=="room";
            bool voyage=Environment.GetEnvironmentVariable("PULSE_REEL_SCENES")=="1";
            bool walk=Environment.GetEnvironmentVariable("PULSE_REEL_WALK")=="1";
            bool large=front || !(voyage || walk);
            int pixels=large?MotionReel.FrontPixels:MotionReel.Size;
            string resize=large?MotionReel.Size+":"+MotionReel.Size+":flags=lanczos:":"";
            var reel=new MotionReel();
            var start=new ProcessStartInfo {
                FileName=String.IsNullOrWhiteSpace(encoder)?"ffmpeg.exe":encoder,
                UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardError=true,
                Arguments="-hide_banner -loglevel error -nostdin -n -f rawvideo -pixel_format bgra"+
                    " -video_size "+pixels+"x"+pixels+" -framerate "+MotionReel.Fps+
                    " -i pipe:0 -an -vf scale="+resize+"out_color_matrix=bt709:out_range=tv,format=yuv420p"+
                    " -color_primaries bt709 -color_trc bt709 -colorspace bt709"+
                    " -c:v libx264 -crf 14 -preset fast -movflags +faststart \""+temp+"\""
            };
            try {
                using(var process=Process.Start(start)) {
                    var errors=process.StandardError.ReadToEndAsync();
                    IOException brokenPipe=null;
                    try {
                        using(var sink=process.StandardInput.BaseStream){
                            if(front)reel.Front(sink,frontMode=="room",action);
                            else if(voyage)reel.Voyage(sink);
                            else if(walk)reel.Walk(sink);
                            else reel.Play(sink,Environment.GetEnvironmentVariable("PULSE_REEL_SAMPLE")=="1");
                        }
                    } catch(IOException e) {
                        brokenPipe=e;
                    } finally {process.WaitForExit();}
                    if(process.ExitCode!=0 || brokenPipe!=null)
                        throw new IOException("FFmpeg: "+errors.Result,brokenPipe);
                }
                if(File.Exists(target))File.Replace(temp,target,null);
                else File.Move(temp,target);
                if(reel.Cues.Count>0 && Environment.GetEnvironmentVariable("PULSE_REEL_CUES")=="1")
                    File.WriteAllLines(Path.ChangeExtension(target,".csv"),reel.Cues,System.Text.Encoding.UTF8);
            } finally {
                if(File.Exists(temp))File.Delete(temp);
            }
        }

        sealed class MotionReel {
            internal const int Size=864,Fps=60,FrontPixels=Size*2;
            const double Zoom=3.12,Ground=707;
            static readonly Rect Canvas=new Rect(0,0,Size,Size);
            readonly Face actor;
            readonly DrawingVisual scene=new DrawingVisual();
            readonly byte[] bgra=new byte[Size*Size*4];
            readonly RenderTargetBitmap frame=Surface();
            readonly RenderTargetBitmap background=Backdrop();
            internal readonly System.Collections.Generic.List<string> Cues=new System.Collections.Generic.List<string>();
            byte[] largeBuffer;
            RenderTargetBitmap largeFrame;
            int sample;

            public MotionReel() {
                var mock=Path.Combine(Path.GetTempPath(),"PulseReel-"+Guid.NewGuid().ToString("N"));
                actor=new Face(new Fishery(mock),new Random(17)){SampleTime=0};
                actor.LayoutFace();
                RenderOptions.SetBitmapScalingMode(scene,BitmapScalingMode.HighQuality);
            }
            static RenderTargetBitmap Surface() {
                return new RenderTargetBitmap(Size,Size,96,96,PixelFormats.Pbgra32);
            }
            static RenderTargetBitmap Backdrop() {
                var stage=new DrawingVisual();
                using(var dc=stage.RenderOpen()) {
                    var light=new RadialGradientBrush(Color.FromRgb(70,116,149),Color.FromRgb(15,32,55)){
                        Center=new Point(.5,.46),GradientOrigin=new Point(.5,.46),RadiusX=.68,RadiusY=.72
                    };
                    light.GradientStops.Add(new GradientStop(Color.FromRgb(41,77,108),.62));
                    dc.DrawRectangle(light,null,Canvas);
                    var floor=new RadialGradientBrush(Color.FromArgb(39,129,226,245),Color.FromArgb(0,129,226,245));
                    dc.DrawEllipse(floor,null,new Point(Size/2,Ground),356,59);
                }
                var bitmap=Surface();bitmap.Render(stage);bitmap.Freeze();
                return bitmap;
            }
            static Geometry Lettering(string text,double size) {
                var typeface=new Typeface(new FontFamily(Face.UiFamily+", Microsoft YaHei UI"),
                    FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
                var type=new FormattedText(text,CultureInfo.GetCultureInfo("zh-CN"),
                    FlowDirection.LeftToRight,typeface,size,Brushes.White,1);
                return type.BuildGeometry(new Point());
            }
            static Drawing Caption(int index,string name) {
                var group=new DrawingGroup();
                var number=Lettering((index+1).ToString("00",CultureInfo.InvariantCulture),32);
                var title=Lettering(name,39);
                var gold=new SolidColorBrush(Color.FromRgb(255,218,150));
                var white=new SolidColorBrush(Color.FromRgb(255,249,237));
                double center=Size/2,mid=786;
                double divider=center+(number.Bounds.Width-title.Bounds.Width)/2;
                using(var dc=group.Open()) {
                    dc.PushTransform(new TranslateTransform(divider-25-number.Bounds.Right,
                        mid-number.Bounds.Y-number.Bounds.Height/2));
                    dc.DrawGeometry(gold,new Pen(gold,.55),number);
                    dc.Pop();
                    dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(154,144,236,225)),2),
                        new Point(divider,mid-13),new Point(divider,mid+13));
                    dc.PushTransform(new TranslateTransform(divider+25-title.Bounds.Left,
                        mid-title.Bounds.Y-title.Bounds.Height/2));
                    dc.DrawGeometry(white,new Pen(white,.78),title);
                    dc.Pop();
                }
                group.Freeze();
                return group;
            }
            static double Fade(double u) {
                u=Math.Max(0,Math.Min(1,u));
                return u*u*(3-2*u);
            }
            void Emit(Stream sink,Drawing label,double opacity,bool walk=false) {
                using(var dc=scene.RenderOpen()) {
                    dc.DrawImage(background,Canvas);
                    // Centre the whole path, including the hair behind both
                    // shoulders. The camera stays fixed during the turn.
                    double z=walk?3.08:Zoom,centre=163+(walk?Face.StrollDistance/2:12);
                    dc.PushTransform(new MatrixTransform(z,0,0,z,Size/2-centre*z,Ground-238*z));
                    actor.DrawShowcase(dc);
                    dc.Pop();
                    if(opacity>0){
                        dc.PushOpacity(opacity);dc.DrawDrawing(label);dc.Pop();
                    }
                }
                if(walk){
                    frame.Render(scene);
                    frame.CopyPixels(bgra,Size*4,0);
                    sink.Write(bgra,0,bgra.Length);
                }else EmitLarge(sink);
                // Neither preview rendering cost nor encoder backpressure changes playback speed.
                actor.SampleTime=++sample/(double)Fps;
                actor.Animate();
            }
            void EmitLarge(Stream sink){
                if(largeFrame==null){
                    largeBuffer=new byte[FrontPixels*FrontPixels*4];
                    largeFrame=new RenderTargetBitmap(FrontPixels,FrontPixels,192,192,PixelFormats.Pbgra32);
                }
                largeFrame.Render(scene);
                largeFrame.CopyPixels(largeBuffer,FrontPixels*4,0);
                sink.Write(largeBuffer,0,largeBuffer.Length);
            }
            public void Front(Stream sink,bool room,string action){
                bool stroll=action=="walk";
                double z=room?2.60:stroll?3.08:3.29,centre=163+(stroll && !room?Face.StrollDistance/2:0);
                var placement=new MatrixTransform(z,0,0,z,Size/2-centre*z,room?Size/2-155*z:Ground-238*z);
                DrawingGroup cabin=null;
                if(room){
                    cabin=new DrawingGroup();
                    using(var dc=cabin.Open())actor.DrawFrontRoom(dc);
                    cabin.Freeze();
                }
                // Supersample very small changes in the sleeve and eyelid
                // outlines. Each output picture still uses one instant in time.
                int cue=(int)Math.Round((stroll?.60:.85)*Fps);
                int tail=(int)Math.Round((stroll?.60:1.15)*Fps);
                int count=action==null?(int)Math.Round(Face.FrontLoop*Fps)
                                      :cue+(int)Math.Ceiling(Whale.Duration(action)*Fps)+tail;
                for(int i=0;i<count;i++){
                    double seconds=i/(double)Fps;
                    actor.SampleTime=seconds;
                    if(action!=null && i==cue)actor.Play(action);
                    actor.Animate();
                    using(var dc=scene.RenderOpen()){
                        dc.DrawImage(background,Canvas);
                        dc.PushTransform(placement);
                        if(room)dc.DrawDrawing(cabin);
                        // Exercise the same pose evaluation and transitions as the widget.
                        actor.DrawShowcase(dc);
                        dc.Pop();
                    }
                    EmitLarge(sink);
                }
                if(action!=null && actor.InMotion)throw new InvalidOperationException(action+" did not settle");
            }
            public void Walk(Stream sink){
                for(int i=0;i<12;i++)Emit(sink,null,0,true);
                actor.Play("walk");
                while(actor.InMotion && sample<(Whale.Duration("walk")+.5)*Fps)Emit(sink,null,0,true);
                if(actor.InMotion)throw new InvalidOperationException("Walk did not settle");
                for(int i=0;i<12;i++)Emit(sink,null,0,true);
            }
            public void Voyage(Stream sink){
                const double scale=2.48;
                bool reverse=Environment.GetEnvironmentVariable("PULSE_REEL_REVERSE")=="1";
                bool stern=Environment.GetEnvironmentVariable("PULSE_REEL_STERN")=="1";
                bool modes=Environment.GetEnvironmentVariable("PULSE_REEL_MODES")=="1";
                for(int i=0;i<(reverse?1150:modes?1436:stern?822:1788);i++){
                    actor.SampleTime=i/(double)Fps;
                    if(reverse)actor.ReverseCue(i);else if(modes)actor.ModeCue(i);else if(stern)actor.SternCue(i);else actor.VoyageCue(i);
                    using(var dc=scene.RenderOpen()){
                        dc.DrawImage(background,Canvas);
                        dc.PushTransform(new MatrixTransform(scale,0,0,scale,Size/2-163*scale,Size/2-153*scale));
                        actor.DrawVoyage(dc);dc.Pop();
                    }
                    frame.Render(scene);frame.CopyPixels(bgra,Size*4,0);sink.Write(bgra,0,bgra.Length);
                }
            }
            public void Play(Stream sink,bool sampleOnly) {
                Cues.Add("action,label,start_frame,end_frame,fps");
                for(int f=0;f<15;f++)Emit(sink,null,0);
                for(int index=0;index<=(sampleOnly?2:Face.Acts.Length);index++) {
                    bool feed=index==Face.Acts.Length;
                    var title=Caption(index,feed?"喂饭":Face.ReelTitle(index));
                    bool nap=!feed && Face.Acts[index]=="nap";
                    actor.PlayClip(feed?"meal-break":Face.Acts[index]);
                    int started=sample;
                    int wake=nap?(int)Math.Ceiling((Whale.Duration("sleep")+.72)*Fps):-1;
                    if(!actor.InMotion)throw new InvalidOperationException("Missing motion "+index);
                    while(actor.InMotion) {
                        int age=sample-started;
                        if(age==wake)actor.Wake();
                        if(age>Fps*(3+Whale.Duration(feed?"meal-break":Face.Acts[index])))
                            throw new InvalidOperationException("Motion did not settle "+index);
                        Emit(sink,title,Fade((age+1)/8.0));
                    }
                    // Let the actual idle rig settle between cues. No frame holds or image blends.
                    Cues.Add((feed?"meal-break":Face.Acts[index])+","+(feed?"喂饭":Face.ReelTitle(index))+","+started+","+sample+","+Fps);
                    for(int f=0;f<(feed?32:20);f++)Emit(sink,title,Fade((13-f)/13.0));
                }
            }
        }
    }
}
