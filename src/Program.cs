using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Controls.Primitives;
using Tray=System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("大肥鱼干饭记")]
[assembly: System.Reflection.AssemblyProduct("大肥鱼干饭记")]
[assembly: System.Reflection.AssemblyDescription("本地 Token 用量与钓鱼挂件")]
[assembly: System.Reflection.AssemblyVersion("0.22.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.22.1.0")]

namespace Pulse {
    // WinForms hosts the tray. Reuse the exact WPF atlas and rounded type
    // so the native popup does not introduce a second set of symbols.
    sealed class TrayRenderer : Tray.ToolStripProfessionalRenderer {
        static readonly System.Drawing.Color line=System.Drawing.Color.FromArgb(40,55,81),
            stock=System.Drawing.Color.FromArgb(255,242,220),
            wood=System.Drawing.Color.FromArgb(215,179,139),
            ocean=System.Drawing.Color.FromArgb(36,93,92);
        static readonly System.Collections.Generic.Dictionary<Symbol,System.Drawing.Bitmap> icons=
            new System.Collections.Generic.Dictionary<Symbol,System.Drawing.Bitmap>();
        internal static System.Drawing.Bitmap Glyph(Symbol id){
            System.Drawing.Bitmap icon;
            if(icons.TryGetValue(id,out icon))return icon;
            // Resolve the very same frozen source used for the WPF keys.
            var source=Face.SymbolArt(id);
            int size=source.PixelWidth;
            var pixels=new byte[size*size*4];
            new FormatConvertedBitmap(source,PixelFormats.Pbgra32,null,0).CopyPixels(pixels,size*4,0);
            using(var image=new System.Drawing.Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
                var area=new System.Drawing.Rectangle(0,0,size,size);
                var data=image.LockBits(area,System.Drawing.Imaging.ImageLockMode.WriteOnly,image.PixelFormat);
                try{System.Runtime.InteropServices.Marshal.Copy(pixels,0,data.Scan0,pixels.Length);}
                finally{image.UnlockBits(data);}
                icon=new System.Drawing.Bitmap(40,40);
                using(var ctx=System.Drawing.Graphics.FromImage(icon)){
                    ctx.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    ctx.DrawImage(image,new System.Drawing.Rectangle(0,0,40,40),0,0,size,size,System.Drawing.GraphicsUnit.Pixel);
                }
            }
            icons[id]=icon;
            return icon;
        }
        internal static void Style(Tray.ContextMenuStrip menu){
            menu.Renderer=new TrayRenderer();
            menu.Font=new System.Drawing.Font(Face.UiFamily,10);
            menu.Padding=new Tray.Padding(3,5,3,5);
            int d=Math.Max(17,Math.Min(40,(int)Math.Round(menu.Font.GetHeight()*.92)));
            menu.ImageScalingSize=new System.Drawing.Size(d,d);
            Symbol[] glyphs={Symbol.Window,Symbol.Mini,Symbol.Power};
            for(int k=0;k<menu.Items.Count;k++){
                menu.Items[k].Image=Glyph(glyphs[k]);
                menu.Items[k].Padding=new Tray.Padding(1,4,2,4);
            }
        }
        protected override void OnRenderToolStripBackground(Tray.ToolStripRenderEventArgs e){
            e.Graphics.Clear(stock);
        }
        protected override void OnRenderImageMargin(Tray.ToolStripRenderEventArgs e){}
        protected override void OnRenderToolStripBorder(Tray.ToolStripRenderEventArgs e){
            using(var pen=new System.Drawing.Pen(line))
                e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
            using(var pen=new System.Drawing.Pen(wood,2))
                e.Graphics.DrawRectangle(pen,2,2,e.ToolStrip.Width-5,e.ToolStrip.Height-5);
        }
        protected override void OnRenderMenuItemBackground(Tray.ToolStripItemRenderEventArgs e){
            if(!e.Item.Selected)return;
            using(var brush=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(211,233,223)))
                e.Graphics.FillRectangle(brush,3,1,e.Item.Width-6,e.Item.Height-2);
        }
        protected override void OnRenderItemText(Tray.ToolStripItemTextRenderEventArgs e){
            e.TextColor=e.Item.Selected?ocean:e.Item.Text=="退出挂件"?System.Drawing.Color.FromArgb(158,67,62):line;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(Tray.ToolStripArrowRenderEventArgs e){
            e.ArrowColor=ocean;base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(Tray.ToolStripItemImageRenderEventArgs e){
            e.Graphics.DrawImage(Glyph(Symbol.Check),e.ImageRectangle);
        }
    }
    static class Launcher {
        [STAThread]
        static int Main(string[] args) {
            try {
                MeterDependencies.Ready();
                bool first;
                using (var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\CodexPulse_Show_1",out first)) {
                    if(!first) {signal.Set(); return 0;}
                    var app=new Application();
                    var panel=new Widget();panel.EnableAudio();
                    bool hidden=args.Contains("--hidden");
                    if(hidden)panel.Opacity=0;
                    RoutedEventHandler firstLoad=null;
                    firstLoad=(s,e)=>{
                        panel.Loaded-=firstLoad;
                        panel.OpenSavedScene(args);
                        if(hidden){panel.Hide();panel.Opacity=1;}
                        panel.EnableStartupNotice();
                    };
                    panel.Loaded+=firstLoad;
                    var wait=ThreadPool.RegisterWaitForSingleObject(signal,(obj,timeout)=>
                        panel.Dispatcher.BeginInvoke(new Action(panel.Restore)),null,-1,false);
                    app.Run(panel);
                    wait.Unregister(null);
                }
                return 0;
            } catch(Exception e) {
                try {
                    var logs=UsageReader.Local;
                    Directory.CreateDirectory(logs);
                    File.WriteAllText(Path.Combine(logs,"error.log"),e.ToString());
                } catch(Exception) {}
                return 1;
            }
        }
    }
    sealed class IslandPanelView : FrameworkElement {
        readonly Face face;
        public double Zoom=1;
        public IslandPanelView(Face owner){face=owner;}
        protected override void OnRender(DrawingContext context){face.RenderPanel(context,Zoom);}
        public Point ToScene(Point p){return new Point(face.Side.X+p.X/Zoom,face.Side.Y+p.Y/Zoom);}
    }
    partial class Widget : Window {
        readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        readonly DispatcherTimer waves=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(66)};
        readonly DispatcherTimer dismiss=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
        readonly Tray.NotifyIcon tray=new Tray.NotifyIcon();
        readonly Popup pop;
        readonly IslandPanelView popContent;
        public Widget() {
            Title="大肥鱼干饭记";
            face.FloatingPanels=true;
            popContent=new IslandPanelView(face);
            TextOptions.SetTextRenderingMode(popContent,TextRenderingMode.Grayscale);
            RenderOptions.SetBitmapScalingMode(popContent,BitmapScalingMode.HighQuality);
            pop=new Popup{PlacementTarget=this,Placement=PlacementMode.Absolute,AllowsTransparency=true,
                StaysOpen=true,Focusable=false,Child=popContent};
            popContent.MouseMove+=(s,e)=>{
                var raw=popContent.ToScene(e.GetPosition(popContent));
                if(face.PanelPressed){
                    if(e.LeftButton==MouseButtonState.Pressed)MovePanel(raw);
                    else CancelPanel();
                    e.Handled=true;return;
                }
                PointAt(face.LocalPoint(raw));
                popContent.Cursor=Cursor;
            };
            popContent.MouseLeave+=(s,e)=>PointAt(new Point(-1,-1));
            popContent.MouseLeftButtonDown+=(s,e)=>{
                dismiss.Stop();
                BeginPanel(popContent.ToScene(e.GetPosition(popContent)),popContent);
                e.Handled=true;
            };
            popContent.MouseLeftButtonUp+=(s,e)=>{
                if(face.PanelPressed)EndPanel(popContent.ToScene(e.GetPosition(popContent)),e);
                e.Handled=true;
            };
            popContent.LostMouseCapture+=(s,e)=>face.CancelPanelPress();
            popContent.MouseRightButtonUp+=(s,e)=>{DismissPanel();e.Handled=true;};
            RenderOptions.SetBitmapScalingMode(face,BitmapScalingMode.HighQuality);
            WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true;
            Background=Brushes.Transparent;
            ShowInTaskbar=false;
            ShowActivated=false;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Content=face;
            InstallPetHitTest();
            // A click inside a popup is a new interaction even while the
            // non-activating owner still reports the previous focus loss.
            face.Command=key=>{dismiss.Stop();Action(key);};
            face.MotionStarted=()=>FollowMotion(IsVisible && face.SmoothMotion);
            LoadPrefs();
            face.WarmArt();
            Topmost=face.Pinned;
            Resize(false);
            if(double.IsNaN(Left)) {
                Left=SystemParameters.WorkArea.Right-Width-26;
                Top=SystemParameters.WorkArea.Top+40;
            }
            Fit();
            MouseMove+=(s,e)=>{
                var raw=e.GetPosition(face);
                if(face.PanelPressed && IsMouseCaptured){
                    if(e.LeftButton==MouseButtonState.Pressed)MovePanel(raw);
                    else CancelPanel();
                    return;
                }
                if(face.EdgeHeld){
                    if(e.LeftButton==MouseButtonState.Pressed)PullFromEdge(face.StagePoint(raw));
                    else ReleaseEdge();
                    return;
                }
                if(face.EdgeSheltered){UpdatePeek(true);return;}
                if(held.HasValue && e.LeftButton==MouseButtonState.Released){
                    // A release outside the window may arrive only as a move.
                    // End the drag without ever synthesizing a button click.
                    if(draggingPet)DropPet();
                    else {face.CancelBucket();held=null;releaseTarget="";if(IsMouseCaptured)ReleaseMouseCapture();}
                    return;
                }
                if(held.HasValue && face.MoveBowl(face.StagePoint(raw)))return;
                if(held.HasValue && e.LeftButton==MouseButtonState.Pressed &&
                    (draggingPet || (face.StagePoint(raw)-held.Value).Length>4)) {
                    if(!face.Island && !face.PanelOpen){
                        DragPet(face.StagePoint(raw)-held.Value);return;
                    }
                    face.CancelBucket();held=null;releaseTarget="";
                    ReleaseMouseCapture();
                    try {
                        DragMove();Fit();
                        if(face.CompactStage)petPosition=ScenePosition;
                        SavePrefs();
                    } catch(InvalidOperationException) {}
                }
                else PointAt(face.LocalPoint(raw));
            };
            MouseLeave+=(s,e)=>{
                if(!face.HiddenPet)UpdatePeek(false);
                PointAt(new Point(-1,-1));
            };
            MouseLeftButtonDown+=(s,e)=>{
                var raw=e.GetPosition(face);
                if(!face.SeparatePanel && BeginPanel(raw,this)){e.Handled=true;return;}
                Down(raw,e);SyncPanels();
            };
            MouseLeftButtonUp+=(s,e)=>{
                if(face.PanelPressed)EndPanel(e.GetPosition(face),e);
                else if(ReleaseAt(e.GetPosition(face)))e.Handled=true;
            };
            LostMouseCapture+=(s,e)=>{
                if(!popContent.IsMouseCaptured)face.CancelPanelPress();
                if(face.HoldingBowl)face.CancelBucket();
                held=null;releaseTarget="";
                if(draggingPet)DropPet();
                if(face.EdgeHeld)ReleaseEdge();
            };
            MouseRightButtonUp+=(s,e)=>{
                if(face.Travelling)return;
                if(face.HoldingBowl){StopBucket();return;}
                face.ForgetEdge();
                if(face.PanelOpen){DismissPanel();return;}
                if(face.Island){LeaveIsland();return;}
                face.Select(face.Overlay==""?"menu":"back");
            };
            KeyDown+=(s,e)=>{
                if(face.Travelling){e.Handled=true;return;}
                if(e.Key==Key.Escape && face.HoldingBowl){StopBucket();e.Handled=true;return;}
                if(e.Key==Key.Escape && face.PanelOpen){DismissPanel();e.Handled=true;return;}
                if(e.Key==Key.F5 && face.Details){Refresh();e.Handled=true;return;}
                if(face.Island){
                    if(e.Key==Key.Escape){
                        if(face.CompactStage)LeaveIsland();else DismissPanel();
                    }
                    e.Handled=true;return;
                }
                if(e.Key==Key.Escape) {
                    if(face.EdgeSheltered)ReleaseEdge();
                    else if(face.Overlay!="") face.Select("back");
                    else if(face.Napping || face.Reading)face.Wake();else face.EndTrial();
                }
                if(e.Key==Key.F5) Refresh();
            };
            // Use the same rice bowl as the app, even when a launcher or a
            // test runner is the host process. Keep it alive until tray disposal.
            System.Drawing.Icon bowl;
            using(var stream=typeof(Widget).Assembly.GetManifestResourceStream("pulse.ico"))
                bowl=new System.Drawing.Icon(stream,Tray.SystemInformation.SmallIconSize);
            tray.Icon=bowl;
            tray.Text="大肥鱼干饭记 · 单击显示挂件";
            tray.MouseClick+=(s,e)=>{ if(e.Button==Tray.MouseButtons.Left) Restore(); };
            var menu=new Tray.ContextMenuStrip();
            // Windows activates the notification area before it asks us to
            // open the tray menu. Give that menu a chance to keep the panel.
            Activated+=(s,e)=>dismiss.Stop();
            dismiss.Tick+=(s,e)=>{
                if(Tray.Control.MouseButtons==Tray.MouseButtons.Right)return;
                dismiss.Stop();
                if(IsVisible && !IsActive && !menu.Visible){face.Overlay="";DismissPanel();}
            };
            Deactivated+=(s,e)=>{
                StopBucket();
                if(face.PanelOpen && !face.PanelPressed && !menu.Visible)dismiss.Start();
            };
            menu.Items.Add("显示挂件",null,(s,e)=>Restore());
            var miniItem=new Tray.ToolStripMenuItem("迷你模式");
            miniItem.Click+=(s,e)=>{if(face.Travelling)return;if(face.Island)LeaveIsland();Action("mini");Restore();};
            menu.Opening+=(s,e)=>{dismiss.Stop();miniItem.Enabled=!face.Travelling;miniItem.Checked=face.Mini;};
            menu.Items.Add(miniItem);
            menu.Items.Add("退出挂件",null,(s,e)=>Close());
            TrayRenderer.Style(menu);
            var uiFont=menu.Font;
            tray.ContextMenuStrip=menu;
            tray.Visible=true;
            timer.Tick+=(s,e)=>{face.CheckFishing();face.TickFleet();Refresh();};
            waves.Tick+=(s,e)=>{
                face.TickFleet();
                if(IsVisible){
                    // The UI timer handles idle work. Do not redraw the same
                    // active pose between two display presentations.
                    if(!followingMotion || (DateTime.UtcNow-lastMotionTick).TotalMilliseconds>120)face.Animate();
                    if(face.DineOnDeck())TrayInfo();
                    face.StepEdge();ObserveEdge();
                    SyncPanels();FollowMotion(face.SmoothMotion || face.MovingEdge);
                }
                var delay=TimeSpan.FromMilliseconds(!IsVisible?1000:face.FastUI?22:face.Island?face.IslandDelay:face.InMotion?66:98);
                if(waves.Interval!=delay) waves.Interval=delay;
            };
            IsVisibleChanged+=(s,e)=>{
                face.SetHostActive(IsVisible && WindowState!=WindowState.Minimized);
                SyncAudio();
                if(!IsVisible){HideStartupNotice();CancelPanel();StopBucket();face.ForgetEdge();pop.IsOpen=false;FollowMotion(false);}
                timer.Interval=TimeSpan.FromSeconds(IsVisible?1:10);
                waves.IsEnabled=IsVisible;
            };
            Loaded+=(s,e)=>{timer.Start();Dispatcher.BeginInvoke(new Action(face.CheckFishing));if(retiredFlag)SavePrefs();Refresh();};
            StateChanged+=(s,e)=>face.SetHostActive(IsVisible && WindowState!=WindowState.Minimized);
            Closed+=(s,e)=>{
                if(dshTimer!=null)dshTimer.Stop();
                timer.Stop();waves.Stop();dismiss.Stop();FollowMotion(false);pop.IsOpen=false;
                face.SetHostActive(false);face.TickFleet(true);SavePrefs();
                tray.Visible=false;tray.Dispose();bowl.Dispose();menu.Dispose();uiFont.Dispose();
                if(audio!=null)audio.Dispose();
            };
        }
        void WakeFrames(){waves.Interval=TimeSpan.FromMilliseconds(22);}
        bool followingMotion;
        TimeSpan lastPaint;
        DateTime lastMotionTick;
        double nextPaintMs;
        void FollowMotion(bool active){
            if(active==followingMotion)return;
            followingMotion=active;
            if(active){nextPaintMs=0;CompositionTarget.Rendering+=PaintMotion;}
            else CompositionTarget.Rendering-=PaintMotion;
        }
        void PaintMotion(object sender,EventArgs args){
            var time=((RenderingEventArgs)args).RenderingTime;
            // Schedule samples on an absolute 60 Hz grid. An occasional late
            // callback cannot change the animation clock or its end point.
            double ms=time.TotalMilliseconds;
            if(ms+.3<nextPaintMs)return;
            const double interval=1000.0/60;
            if(nextPaintMs==0 || ms-nextPaintMs>=interval)nextPaintMs=ms;
            nextPaintMs+=interval;
            lastMotionTick=DateTime.UtcNow;
            lastPaint=time;
            face.StepEdge();
            face.Animate();
            if(!face.SmoothMotion && !face.MovingEdge)FollowMotion(false);
        }
        Rect WorkArea(){
            Rect area=SystemParameters.WorkArea;
            if(IsLoaded) {
                var dpi=VisualTreeHelper.GetDpi(this);
                var bounds=Tray.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle).WorkingArea;
                area=new Rect(bounds.Left/dpi.DpiScaleX,bounds.Top/dpi.DpiScaleY,bounds.Width/dpi.DpiScaleX,bounds.Height/dpi.DpiScaleY);
            }else if(SystemParameters.VirtualScreenWidth>SystemParameters.PrimaryScreenWidth)
                area=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
            return area;
        }
        bool BeginPanel(Point raw,UIElement owner){
            if(!face.BeginPanelPress(raw,PanelScreen(raw),displayScale))return false;
            dismiss.Stop();
            if(!owner.CaptureMouse())face.CancelPanelPress();
            return true;
        }
        void CancelPanel(){
            if(!face.PanelPressed)return;
            face.CancelPanelPress();
            if(popContent.IsMouseCaptured)popContent.ReleaseMouseCapture();
            else if(IsMouseCaptured)ReleaseMouseCapture();
            popContent.Cursor=Cursor=Cursors.Arrow;
        }
        void EndPanel(Point raw,MouseButtonEventArgs e){
            bool click=face.FinishPanelPress(raw,PanelScreen(raw));
            if(popContent.IsMouseCaptured)popContent.ReleaseMouseCapture();
            else if(IsMouseCaptured)ReleaseMouseCapture();
            if(click)Down(raw,e);
            SyncPanels();
            if(face.PanelOpen)PointAt(face.LocalPoint(raw));else Cursor=Cursors.Arrow;
            popContent.Cursor=Cursor;e.Handled=true;
        }
        void PlacePanelHost(Point origin){
            Width=face.Width*displayScale;Height=face.Height*displayScale;
            Left=origin.X-face.Stage.X*displayScale;Top=origin.Y-face.Stage.Y*displayScale;
        }
        void UpdatePopup(){
            if(face.PanelHeld){
                if(face.SeparatePanel)popContent.Cursor=Cursors.SizeAll;
                else Cursor=Cursors.SizeAll;
            }
            if(!face.SeparatePanel || face.Side.IsEmpty || !IsVisible){
                if(pop.IsOpen)pop.IsOpen=false;
                return;
            }
            var side=face.Side;
            if(!pop.IsOpen || popContent.Zoom!=displayScale || popupBounds!=side){
                popContent.Zoom=displayScale;
                popContent.Width=side.Width*displayScale;
                popContent.Height=side.Height*displayScale;
                pop.HorizontalOffset=Left+side.X*displayScale;
                pop.VerticalOffset=Top+side.Y*displayScale;
                popupBounds=side;
                popContent.InvalidateVisual();
            }else if(face.QuickOpen || face.PanelDirty || face.FastUI)popContent.InvalidateVisual();
            face.PanelDirty=false;
            if(!pop.IsOpen)pop.IsOpen=true;
        }
        Rect popupBounds=Rect.Empty;
        void Resize(bool anchor) {
            face.ForgetEdge();
            Point origin=anchor?ScenePosition:new Point(Left,Top);
            double scale=face.Scale/100.0;
            var area=WorkArea();
            if(double.IsNaN(origin.X) || double.IsNaN(origin.Y))face.LayoutFace(new Rect(new Point(),area.Size),scale);
            else if(anchor && face.Stage.Size==face.StageSize && displayScale!=scale)
                origin=face.ResizeScene(area,origin,displayScale,scale);
            else {
                if(anchor)origin.X+=face.Stage.Width*displayScale-face.StageSize.Width*scale;
                origin.X=Math.Max(area.Left,Math.Min(origin.X,area.Right-face.StageSize.Width*scale));
                origin.Y=Math.Max(area.Top,Math.Min(origin.Y,area.Bottom-face.StageSize.Height*scale));
                face.LayoutFace(new Rect((area.X-origin.X)/scale,(area.Y-origin.Y)/scale,area.Width/scale,area.Height/scale),scale);
            }
            displayScale=scale;
            face.LayoutTransform=new ScaleTransform(scale,scale);
            Width=face.Width*scale;Height=face.Height*scale;
            if(!double.IsNaN(origin.X)){Left=origin.X-face.Stage.X*scale;Top=origin.Y-face.Stage.Y*scale;}
            UpdatePopup();
        }
        void PointAt(Point p) {
            string before=face.Hit();
            face.Hover=p;
            string hit=face.Hit();
            if(before!=hit){face.HoverChanged();if(pop.IsOpen)popContent.InvalidateVisual();}
            Cursor=face.Island && !face.Details?(hit==""?Cursors.Arrow:Cursors.Hand):face.Clickable(hit)?Cursors.Hand:hit=="chart"?Cursors.Cross:Cursors.Arrow;
            if(face.Details){face.Invalidate();if(pop.IsOpen)popContent.InvalidateVisual();}
            if(before!=hit || hit!="" || face.ToolsOpen || face.Overlay!="") {
                face.WakeUI();
                if(waves.Interval.TotalMilliseconds>30)waves.Interval=TimeSpan.FromMilliseconds(22);
            }
        }
        void Down(Point raw,MouseButtonEventArgs e) {
            dismiss.Stop();
            if(PressAt(raw,e.ClickCount,Keyboard.Modifiers,e.LeftButton==MouseButtonState.Pressed))
                e.Handled=true;
        }
        void TrayInfo() {
            if(face.Data==null)return;
            tray.Text="大肥鱼 · "+Face.Short(face.Data.Sum(face.Days).total_tokens,true)+" tokens · 单击显示挂件";
        }
        public void Restore() {
            face.ForgetEdge();
            if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
            if(!IsVisible)Show();
            Fit();Activate();
            if(!Topmost) {Topmost=true;Topmost=false;}
            ShowStartupNotice();
            Refresh();
        }
    }
}
