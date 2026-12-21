using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using A=Avalonia;
using Media=Avalonia.Media;
using Point=System.Windows.Point;
using Rect=System.Windows.Rect;
using ModifierKeys=System.Windows.Input.ModifierKeys;

namespace Pulse {
    partial class Widget {
        readonly Window window;
        readonly ScreenView view;
        readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
        readonly DispatcherTimer waves=new(){Interval=TimeSpan.FromMilliseconds(66)};
        readonly DesktopShape shape;
        readonly Cursor hand=new(StandardCursorType.Hand),cross=new(StandardCursorType.Cross),arrow=new(StandardCursorType.Arrow),movePanel=new(StandardCursorType.SizeAll);
        readonly string request=Path.Combine(UsageReader.Local,"show.request");
        readonly bool selfCheck;
        TrayIcon tray;
        IPointer pointer;
        bool activated,windowDrag;
        bool IsLoaded=>activated;
        bool IsVisible=>window.IsVisible && window.WindowState!=WindowState.Minimized;
        bool IsMouseCaptured=>pointer!=null && pointer.Captured==view;
        bool Topmost {get=>window.Topmost;set=>window.Topmost=value;}
        double dpi=>window.RenderScaling;
        double Width=>window.Width;
        double Height=>window.Height;
        double initialX=double.NaN,initialY=double.NaN;
        double Left {
            get=>!activated?initialX:window.Position.X/dpi;
            set{if(!activated)initialX=value;else window.Position=new A.PixelPoint((int)Math.Round(value*dpi),window.Position.Y);}
        }
        double Top {
            get=>!activated?initialY:window.Position.Y/dpi;
            set{if(!activated)initialY=value;else window.Position=new A.PixelPoint(window.Position.X,(int)Math.Round(value*dpi));}
        }
        internal Widget(string[] args,bool check){
            selfCheck=check;
            using var icon=typeof(Widget).Assembly.GetManifestResourceStream("pulse.ico");
            window=new Window{
                Title="大肥鱼干饭记",Icon=new WindowIcon(icon),SystemDecorations=SystemDecorations.None,
                Background=Media.Brushes.Transparent,
                TransparencyLevelHint=[WindowTransparencyLevel.Transparent],
                CanResize=false,ShowActivated=false,ShowInTaskbar=OperatingSystem.IsLinux(),
                WindowStartupLocation=WindowStartupLocation.Manual
            };
            view=new ScreenView(face){Focusable=true};
            window.Content=view;
            shape=new DesktopShape(window,face);
            face.FloatingPanels=false;
            face.Command=Action;
            face.RequestRender=view.InvalidateVisual;
            face.MotionStarted=WakeFrames;
            view.MaskChanged=shape.Update;
            LoadPrefs();face.WarmArt();
            Topmost=face.Pinned;
            Resize(false);
            var work=WorkArea();
            if(!double.IsFinite(Left+Top)){Left=work.Right-Width-26;Top=work.Top+40;}
            Fit();
            window.Position=new A.PixelPoint((int)Math.Round(Left*dpi),(int)Math.Round(Top*dpi));
            view.PointerPressed+=Down;
            view.PointerMoved+=Move;
            view.PointerReleased+=Up;
            view.PointerExited+=(_,_)=>{PointAt(new Point(-1,-1));};
            view.PointerCaptureLost+=(_,_)=>{if(pointer!=null)LostCapture();};
            window.KeyDown+=KeyPress;
            window.Deactivated+=(_,_)=>{
                StopBucket();
                if(face.PanelOpen){face.Overlay="";DismissPanel();}
            };
            window.ScalingChanged+=(_,_)=>{if(activated)Resize(true);};
            window.PropertyChanged+=(_,e)=>{
                if(e.Property==Window.WindowStateProperty || e.Property==A.Visual.IsVisibleProperty){
                    if(!activated)return;
                    face.SetHostActive(IsVisible);
                    SyncAudio();
                    if(!IsVisible){HideStartupNotice();CancelPanel();StopBucket();face.ForgetEdge();waves.Stop();}
                    else{waves.Start();Refresh();ShowStartupNotice();}
                }
            };
            window.Opened+=(_,_)=>{
                // Showing an existing hidden window must not re-create the
                // tray icon, reopen a saved scene or attach a second mixer.
                if(activated)return;
                activated=true;
                Fit();
                if(!selfCheck){InstallTray();EnableAudio();}
                OpenSavedScene(args);
                if(retiredFlag)SavePrefs();
                face.CheckFishing();timer.Start();waves.Start();Refresh();
                if(!selfCheck && args.Contains("--hidden"))Hide();
                EnableStartupNotice();
                if(selfCheck)WindowChecks();
            };
            window.Closed+=(_,_)=>{
                if(dshTimer!=null)dshTimer.Stop();
                face.SetHostActive(false);
                timer.Stop();waves.Stop();
                face.TickFleet(true);SavePrefs();
                if(tray!=null){tray.IsVisible=false;tray.Dispose();}
                audio?.Dispose();shape.Dispose();view.Dispose();
                hand.Dispose();cross.Dispose();arrow.Dispose();movePanel.Dispose();
                activated=false;
            };
            timer.Tick+=(_,_)=>{
                if(File.Exists(request)){
                    try{File.Delete(request);Restore();}catch(IOException){}catch(UnauthorizedAccessException){}
                }
                face.CheckFishing();face.TickFleet();Refresh();
            };
            waves.Tick+=(_,_)=>{
                if(!IsVisible)return;
                face.TickFleet();face.StepEdge();face.Animate();
                if(face.DineOnDeck())TrayInfo();
                ObserveEdge();SyncPanels();shape.AdjustMouse(IsMouseCaptured);
                double delay=face.SmoothMotion || face.MovingEdge?1000.0/60:
                             face.FastUI?22:face.Island?face.IslandDelay:face.InMotion?66:98;
                var interval=TimeSpan.FromMilliseconds(delay);
                if(waves.Interval!=interval)waves.Interval=interval;
            };
        }
        internal Window MainWindow=>window;
        void InstallTray(){
            var menu=new NativeMenu();
            var show=new NativeMenuItem("显示挂件");show.Click+=(_,_)=>Restore();
            var exit=new NativeMenuItem("退出挂件");exit.Click+=(_,_)=>Close();
            var mini=new NativeMenuItem("迷你模式");
            mini.Click+=(_,_)=>{
                if(face.Travelling)return;
                if(face.Island)LeaveIsland();
                Action("mini");Restore();
            };
            menu.Items.Add(show);menu.Items.Add(mini);menu.Items.Add(exit);
            tray=new TrayIcon{Icon=window.Icon,ToolTipText="大肥鱼干饭记",Menu=menu,IsVisible=true};
            tray.Clicked+=(_,_)=>Restore();
        }
        void TrayInfo(){
            if(tray!=null && face.Data!=null)tray.ToolTipText="大肥鱼 · "+Face.Short(face.Data.Sum(face.Days).total_tokens,true)+" tokens";
        }
        void Close()=>window.Close();
        void Activate()=>window.Activate();
        void Hide(){
            if(tray==null || OperatingSystem.IsLinux())window.WindowState=WindowState.Minimized;
            else window.Hide();
        }
        internal void Restore(){
            face.ForgetEdge();
            if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;
            if(!window.IsVisible)window.Show();
            Fit();Activate();Refresh();
        }
        void WakeFrames()=>FollowMotion(true);
        void FollowMotion(bool active){
            if(active)waves.Interval=TimeSpan.FromMilliseconds(1000.0/60);
            view.InvalidateVisual();
        }
        Rect WorkArea(){
            var screen=window.Screens.ScreenFromWindow(window)??window.Screens.Primary;
            if(screen==null)return new Rect(0,0,1280,720);
            var r=screen.WorkingArea;
            return new Rect(r.X/dpi,r.Y/dpi,r.Width/dpi,r.Height/dpi);
        }
        void Resize(bool anchor){
            face.ForgetEdge();
            var origin=anchor?ScenePosition:new Point(Left,Top);
            var scale=face.Scale/100.0;var area=WorkArea();
            if(!double.IsFinite(origin.X+origin.Y))face.LayoutFace(new Rect(area.Size),scale);
            else{
                if(anchor)origin.X+=face.Stage.Width*displayScale-face.StageSize.Width*scale;
                origin.X=Math.Clamp(origin.X,area.Left,Math.Max(area.Left,area.Right-face.StageSize.Width*scale));
                origin.Y=Math.Clamp(origin.Y,area.Top,Math.Max(area.Top,area.Bottom-face.StageSize.Height*scale));
                face.LayoutFace(new Rect((area.X-origin.X)/scale,(area.Y-origin.Y)/scale,area.Width/scale,area.Height/scale),scale);
            }
            view.Scale=displayScale=scale;
            window.Width=face.Width*scale;window.Height=face.Height*scale;
            if(double.IsFinite(origin.X+origin.Y)){
                Left=origin.X-face.Stage.X*scale;Top=origin.Y-face.Stage.Y*scale;
            }
            shape.Invalidate();view.InvalidateVisual();
        }
        void CancelPanel(){
            if(!face.PanelPressed)return;
            face.CancelPanelPress();ReleaseMouseCapture();view.Cursor=arrow;
        }
        void PlacePanelHost(Point origin){
            window.Width=face.Width*displayScale;window.Height=face.Height*displayScale;
            window.Position=new A.PixelPoint((int)Math.Round((origin.X-face.Stage.X*displayScale)*dpi),
                (int)Math.Round((origin.Y-face.Stage.Y*displayScale)*dpi));
            shape.Invalidate();view.InvalidateVisual();
        }
        void UpdatePopup(){
            if(face.PanelHeld)view.Cursor=movePanel;
            if(face.QuickOpen || face.PanelDirty || face.FastUI)view.InvalidateVisual();
            face.PanelDirty=false;
        }
        void PointAt(Point p){
            string before=face.Hit();
            face.Hover=p;string hit=face.Hit();
            if(before!=hit)face.HoverChanged();
            view.Cursor=hit=="chart"?cross:face.Clickable(hit) || (face.Island && hit!="")?hand:arrow;
            if(before!=hit || hit!="" || face.ToolsOpen || face.Overlay!="" || face.Details){
                face.WakeUI();WakeFrames();
            }
        }
        Point DesktopPointer()=>shape.Pointer(displayScale);
        Point Position(PointerEventArgs e){
            var p=e.GetPosition(view);
            return new Point(p.X/displayScale,p.Y/displayScale);
        }
        bool CaptureMouse(){
            pointer?.Capture(view);
            return IsMouseCaptured;
        }
        void ReleaseMouseCapture(){
            var current=pointer;pointer=null;
            if(current?.Captured==view)current.Capture(null);
        }
        void LostCapture(){
            pointer=null;windowDrag=false;
            if(face.PanelPressed){face.CancelPanelPress();view.Cursor=arrow;}
            if(face.HoldingBowl)face.CancelBucket();
            held=null;releaseTarget="";
            if(draggingPet)DropPet();
            if(face.EdgeHeld)ReleaseEdge();
        }
        void Down(object sender,PointerPressedEventArgs e){
            if(!e.GetCurrentPoint(view).Properties.IsLeftButtonPressed)return;
            var mods=e.KeyModifiers==KeyModifiers.Control?ModifierKeys.Control:
                e.KeyModifiers==KeyModifiers.None?ModifierKeys.None:ModifierKeys.Other;
            pointer=e.Pointer;view.Focus();
            var raw=Position(e);
            if(face.BeginPanelPress(raw,PanelScreen(raw),displayScale)){
                if(!CaptureMouse())face.CancelPanelPress();
            }else PressAt(raw,e.ClickCount,mods,true);
            SyncPanels();WakeFrames();e.Handled=true;
        }
        void Move(object sender,PointerEventArgs e){
            var raw=Position(e);var stage=face.StagePoint(raw);
            bool pressed=e.GetCurrentPoint(view).Properties.IsLeftButtonPressed;
            if(face.PanelPressed){
                if(pressed)MovePanel(raw);else CancelPanel();
                return;
            }
            if(face.EdgeHeld){
                if(pressed)PullFromEdge(stage);else ReleaseEdge();return;
            }
            if(face.EdgeSheltered){UpdatePeek(true);return;}
            if(held.HasValue && !pressed){LostCapture();return;}
            if(held.HasValue && face.MoveBowl(stage))return;
            if(held.HasValue && pressed && (draggingPet || windowDrag || (stage-held.Value).Length>4)){
                var delta=stage-held.Value;
                if(!face.Island && !face.PanelOpen){DragPet(delta);return;}
                face.CancelBucket();releaseTarget="";windowDrag=true;
                Left+=delta.X*displayScale;Top+=delta.Y*displayScale;
                return;
            }
            PointAt(face.LocalPoint(raw));
        }
        void Up(object sender,PointerReleasedEventArgs e){
            if(e.InitialPressMouseButton==MouseButton.Right){
                if(face.Travelling)return;
                if(face.HoldingBowl){StopBucket();return;}
                face.ForgetEdge();
                if(face.PanelOpen)DismissPanel();
                else if(face.Island)LeaveIsland();
                else face.Select(face.Overlay==""?"menu":"back");
            }else if(windowDrag){
                held=null;releaseTarget="";windowDrag=false;
                ReleaseMouseCapture();Fit();
                if(face.CompactStage)petPosition=ScenePosition;
                SavePrefs();
            }else if(e.InitialPressMouseButton==MouseButton.Left){
                var raw=Position(e);
                if(face.PanelPressed){
                    bool click=face.FinishPanelPress(raw,PanelScreen(raw));
                    ReleaseMouseCapture();view.Cursor=arrow;
                    if(click)PressAt(raw,1,ModifierKeys.None,false);
                    if(face.PanelOpen)PointAt(face.LocalPoint(raw));
                }else{ReleaseAt(raw);ReleaseMouseCapture();}
            }
            SyncPanels();WakeFrames();e.Handled=true;
        }
        void KeyPress(object sender,KeyEventArgs e){
            if(face.Travelling){e.Handled=true;return;}
            if(e.Key==Key.F5){Refresh();e.Handled=true;return;}
            if(e.Key!=Key.Escape)return;
            if(face.HoldingBowl)StopBucket();
            else if(face.PanelOpen)DismissPanel();
            else if(face.Island)LeaveIsland();
            else if(face.EdgeSheltered)ReleaseEdge();
            else if(face.Napping || face.Reading)face.Wake();
            else face.EndTrial();
            SyncPanels();WakeFrames();e.Handled=true;
        }
    }
}
