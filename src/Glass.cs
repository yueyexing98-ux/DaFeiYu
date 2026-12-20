using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // In the live island view the panel has its own window. Exported previews
        // use a single surface that contains both the panel and the stage.
        public Size StageSize {get{return !Island && Mini?new Size(SmallW,SmallH):new Size(RoomWidth,RoomHeight);}}
        string SideMessage {get{return AtLake?(sea.Damaged?"存档异常，已保护原文件":toast):!Island?hint:"";}}
        public Rect SideSource {
            get{
                if(QuickOpen)return QuickPanel;
                if(bucketMenu)return Rect.Empty;
                if(Details)return new Rect(0,0,W,H);
                if(Island && !CompactStage)return new Rect(0,0,Wide,High);
                if(Overlay!="")return MenuRect;
                if(SideMessage!="")return new Rect(0,0,242,30);
                return Rect.Empty;
            }
        }
        public bool PanelOpen {get{return ToolsOpen || Details || Overlay!="" || Island && !CompactStage;}}
        public Rect Stage {get;private set;}
        public Rect Side {get;private set;}
        // The desktop pet occupies only the middle of her transparent stage.
        // Reserve the full stride when opening a panel during a walk.
        Rect PanelExclusion {
            get{
                if(Island || EdgeSheltered)return new Rect(new Point(),StageSize);
                double k=PetBox.Width/SpriteSize,center=Mini?87:163;
                double path=Darting?76:CurrentAction=="walk"?StrollDistance:
                    blendSource==null?0:Math.Min(StrollDistance,Math.Abs(blendSource.X));
                double radius=(77+path)*k;
                var bounds=new Rect(center-radius,MenuButton.Top,2*radius,(Mini?137:246)-MenuButton.Top);
                bounds.Union(MenuButton);
                return bounds;
            }
        }
        internal bool PanelClear {
            get{
                if(Side.IsEmpty)return true;
                var protectedArea=PanelExclusion;
                protectedArea.Offset(Stage.X,Stage.Y);
                return !protectedArea.IntersectsWith(Side);
            }
        }
        public bool FloatingPanels;
        public bool SeparatePanel {get{return FloatingPanels && Island;}}
        Point fishAnchor;
        Rect source;
        double panelScale;
        double controlZoom=1;
        public bool LayoutPending {get{return (Stage.Size!=StageSize || !source.Equals(SideSource));}}
        // Keep the open panel in screen DIPs while the scene grows behind it.
        // Translate the artwork first, so even its new bounds avoid the panel.
        static Point FitScene(Point p,Rect area,Size size){
            return new Point(Math.Max(area.Left,Math.Min(p.X,area.Right-size.Width)),
                Math.Max(area.Top,Math.Min(p.Y,area.Bottom-size.Height)));
        }
        static Point DevicePoint(Point p,DpiScale dpi){
            return new Point(Math.Round(p.X*dpi.DpiScaleX)/dpi.DpiScaleX,Math.Round(p.Y*dpi.DpiScaleY)/dpi.DpiScaleY);
        }
        Point BesidePanel(Point origin,Rect area,Size size,Rect panel,double zoom){
            var keep=PanelExclusion;
            keep.Scale(zoom,zoom);
            var visible=keep;
            visible.Offset(origin.X,origin.Y);
            if(!visible.IntersectsWith(panel))return origin;
            double best=double.MaxValue;
            Point nearest=origin;
            // Prefer the original side. A taskbar or a second display can
            // make it necessary to grow to a different side of the panel.
            foreach(var candidate in new[]{
                new Point(panel.Left-keep.Right-3,origin.Y),
                new Point(panel.Right-keep.Left+3,origin.Y),
                new Point(origin.X,panel.Top-keep.Bottom-3),
                new Point(origin.X,panel.Bottom-keep.Top+3)}){
                var p=FitScene(candidate,area,size);
                visible=keep;visible.Offset(p.X,p.Y);
                double distance=(p-origin).LengthSquared;
                if(distance>=best || visible.IntersectsWith(panel))continue;
                nearest=p;best=distance;
            }
            return nearest;
        }
        internal Point ResizeScene(Rect area,Point origin,double oldZoom,double zoom){
            var size=new Size(StageSize.Width*zoom,StageSize.Height*zoom);
            var panel=Rect.Empty;
            if(bucketMenu)panel=FeedButton;
            else if(!Side.IsEmpty && source.Equals(SideSource)){
                panel=Side;
                panel.Offset(-Stage.X,-Stage.Y);
            }
            if(!panel.IsEmpty){
                panel.Scale(oldZoom,oldZoom);
                panel.Offset(origin.X,origin.Y);
                if(panel.Width>area.Width+.001 || panel.Height>area.Height+.001)panel=Rect.Empty;
                else panel.Location=FitScene(panel.Location,area,panel.Size);
            }
            // HWND locations are whole device pixels. Match that rounding
            // before taking differences or each 60/80/100 cycle drifts.
            bool native=PresentationSource.FromVisual(this)!=null;
            var dpi=VisualTreeHelper.GetDpi(this);
            var button=MenuButton;
            var oldAnchor=new Point(button.X*oldZoom,button.Y*oldZoom);
            controlZoom=1/zoom;
            var newAnchor=new Point(MenuButton.X*zoom,MenuButton.Y*zoom);
            origin+=native?DevicePoint(oldAnchor,dpi)-DevicePoint(newAnchor,dpi):oldAnchor-newAnchor;
            if(bucketMenu && !panel.IsEmpty){
                // The barrel is embedded in the deck. Preserve the rice hint
                // under the pointer, including on a mirrored deck.
                origin.X=FishLeft?panel.Right+(StageSize.Width-FeedButton.Right)*oldZoom-size.Width:
                    panel.Left-FeedButton.Left*oldZoom;
                origin.Y=panel.Y+panel.Height*.5-(FeedButton.Y+FeedButton.Height*.5)*zoom;
                origin.Y=Math.Max(panel.Bottom-size.Height+1,Math.Min(panel.Top-1,origin.Y));
            }
            origin=FitScene(origin,area,size);
            if(!panel.IsEmpty){
                if(!bucketMenu && (!Island || CompactStage))
                    origin=BesidePanel(origin,area,size,panel,zoom);
                if(native){
                    origin=DevicePoint(origin,dpi);
                    panel.Location=DevicePoint(panel.Location,dpi);
                }
                panel.Offset(-origin.X,-origin.Y);
                panel.Scale(controlZoom,controlZoom);
                if(bucketMenu){FeedButton=panel;panel=Rect.Empty;}
            }
            if(panel.IsEmpty)
                LayoutFace(new Rect((area.X-origin.X)/zoom,(area.Y-origin.Y)/zoom,area.Width/zoom,area.Height/zoom),zoom);
            else{
                panelScale=panel.Width/(source.Width+4);
                ArrangeScene(panel);
            }
            return origin;
        }
        public void LayoutFace(){LayoutFace(new Rect(0,0,2000,2000));}
        public void LayoutFace(Rect available,double displayZoom=1){
            // Window sizes change the artwork. Compensate for the outer WPF
            // scale on text panels, then shrink only to fit this monitor.
            double preferred=1/displayZoom;
            controlZoom=preferred;
            // available is the monitor work area relative to the scene, in logical units.
            const double gap=10;
            source=SideSource;panelScale=1;
            var stage=new Rect(new Point(),StageSize);
            Rect side=Rect.Empty;
            if(Island && (QuickOpen || Overlay=="menu")){
                double w=source.Width+4,h=source.Height+4;
                panelScale=Math.Min(preferred,Math.Min(available.Width/w,available.Height/h));
                w*=panelScale;h*=panelScale;
                // Prefer an adjacent edge, so a docked pet keeps her face clear.
                double x=Corner.Right-w,y=Corner.Bottom+3;
                if(available.Right>=stage.Right+w+3){x=stage.Right+3;y=Corner.Y;}
                else if(available.Top<=-h-3)y=-h-3;
                else if(available.Bottom>=stage.Bottom+h+3)y=stage.Bottom+3;
                else if(-available.Top-3>=h*.85){
                    // Keep the last row near the menu button on short screens.
                    double k=(-available.Top-3)/h;
                    panelScale*=k;w*=k;h*=k;x=Corner.Right-w;y=-h-3;
                }
                else if(available.Left<=-w-3){x=-w-3;y=Corner.Y;}
                x=Math.Max(available.Left,Math.Min(x,available.Right-w));
                y=Math.Max(available.Top,Math.Min(y,available.Bottom-h));
                side=new Rect(x,y,w,h);
            }else if(Island && !CompactStage){
                // Keep the clicked part of the deck fixed while the panel opens.
                double w=source.Width+4,h=source.Height+4;
                panelScale=Math.Min(preferred,Math.Min(available.Width/w,available.Height/h));
                w*=panelScale;h*=panelScale;
                double x=fishAnchor.X-(FishLeft?34*panelScale:w-70*panelScale);
                double y=fishAnchor.Y-34*panelScale;
                x=Math.Max(available.Left,Math.Min(x,available.Right-w));
                y=Math.Max(available.Top,Math.Min(y,available.Bottom-h));
                // Clamping at the taskbar can move the whole creel over the
                // rice barrel. Keep the barrel mouth available for switching
                // panels without moving the boat or shrinking the controls.
                var mouth=BucketMouth;
                if(y<mouth.Y+24 && x<mouth.X+15 && x+w>mouth.X-15){
                    double beside=FishLeft?Math.Min(available.Right-w,RoomWidth+3):Math.Max(available.Left,-w-3);
                    if(FishLeft?beside>=mouth.X+15:beside+w<=mouth.X-15)x=beside;
                    else{
                        // At the outer edge of a narrow display, open inwards
                        // from the click, leaving the barrel on the other side.
                        double inset=Math.Min(26,Math.Abs(fishAnchor.X-mouth.X)-4);
                        double inner=FishLeft?mouth.X-inset-w:mouth.X+inset;
                        x=Math.Max(available.Left,Math.Min(inner,available.Right-w));
                    }
                }
                side=new Rect(x,y,w,h);
            }else if(!source.IsEmpty){
                var keep=PanelExclusion;
                double right=available.Right-keep.Right-gap,left=keep.Left-available.Left-gap;
                double below=available.Bottom-keep.Bottom-gap,above=keep.Top-available.Top-gap;
                double w=source.Width+4,h=source.Height+4;
                double horizontal=Math.Min(available.Height/h,Math.Max(right,left)/w);
                double vertical=Math.Min(available.Width/w,Math.Max(above,below)/h);
                bool across=horizontal>=preferred || horizontal>=vertical;
                panelScale=Math.Max(.01,Math.Min(preferred,across?horizontal:vertical));
                w*=panelScale;h*=panelScale;
                double x,y;
                if(across){
                    x=right>=w-.001?keep.Right+gap:keep.Left-gap-w;
                    y=Math.Max(available.Top,Math.Min(MenuButton.Y,available.Bottom-h));
                    // A docked 80% deck on a narrow display can leave two
                    // strips that are both just too small for the full deck.
                    // Reserve one clear side before fixing the popup in place.
                    if(Island && Details && displayZoom<1){
                        double full=(RoomWidth+4)/displayZoom;
                        if(available.Width>=w+full && x-available.Left<full && available.Right-x-w<full)
                            x=x>0?available.Left+full:available.Right-full-w;
                    }
                }else{
                    x=Math.Max(available.Left,Math.Min(keep.Right-w,available.Right-w));
                    y=below>=h-.001?keep.Bottom+gap:keep.Top-gap-h;
                }
                side=new Rect(x,y,w,h);
            }
            ArrangeScene(side);
        }
        void ArrangeScene(Rect side){
            var stage=new Rect(new Point(),StageSize);
            var host=stage;
            if(!side.IsEmpty && !SeparatePanel){
                host.Union(side);
                side.Offset(-host.X,-host.Y);
            }
            stage.Offset(-host.X,-host.Y);
            Stage=stage;Side=side;
            Width=host.Width;Height=host.Height;Invalidate();
        }
        // Use screen DIPs for both hosts. The embedded canvas changes its own
        // origin while crossing a stage edge; local deltas would feed back.
        const double PanelHold=.20;
        double panelDown=-1;
        Point pointerStart,panelStart;
        string pressKey;
        bool panelMoved;
        internal bool PanelPressed {get{return panelDown>=0;}}
        internal bool PanelHeld {get{return PanelPressed && Now>=panelDown+PanelHold;}}
        internal bool BeginPanelPress(Point raw,Point screen,double zoom){
            if(!PanelOpen || Side.IsEmpty || !Side.Contains(raw) || Travelling)return false;
            Hover=LocalPoint(raw);
            pressKey=Hit();pointerStart=screen;
            panelStart=screen+(Side.Location-raw)*zoom;
            panelMoved=false;panelDown=Now;
            WakeUI();
            return true;
        }
        internal bool MovePanelPress(Point screen,Rect area,Point origin,double zoom){
            if(!PanelPressed || !PanelOpen || Side.IsEmpty || LayoutPending)return false;
            Vector delta=screen-pointerStart;
            panelMoved|=delta.LengthSquared>16;
            if(!PanelHeld || !panelMoved)return false;
            var side=Side;
            Point target=FitScene(panelStart+delta,area,new Size(side.Width*zoom,side.Height*zoom));
            side.Location=new Point((target.X-origin.X)/zoom,(target.Y-origin.Y)/zoom);
            if((side.Location-StagePoint(Side.Location)).LengthSquared<.000001)return false;
            Hover=new Point(-1,-1);
            if(SeparatePanel)Side=side;
            else ArrangeScene(side);
            return true;
        }
        internal void CancelPanelPress(){panelDown=-1;pressKey=null;}
        internal bool FinishPanelPress(Point raw,Point screen){
            bool tap=PanelPressed && !PanelHeld && !panelMoved && PanelOpen && !LayoutPending &&
                Side.Contains(raw) && (screen-pointerStart).LengthSquared<=16;
            if(tap){Hover=LocalPoint(raw);tap=!String.IsNullOrEmpty(pressKey) && Hit()==pressKey;}
            CancelPanelPress();
            return tap;
        }
        public Point StagePoint(Point point){return new Point(point.X-Stage.X,point.Y-Stage.Y);}
        internal void RenderPanel(DrawingContext context,double scale){
            if(!SeparatePanel || Side.IsEmpty)return;
            var previous=g;
            g=context;
            g.PushTransform(new ScaleTransform(scale,scale));
            g.PushTransform(new TranslateTransform(-Side.X,-Side.Y));
            try {PaintSide();}
            finally {g.Pop();g.Pop();g=previous;}
        }
        public Point LocalPoint(Point point){
            if(!PanelOpen || Side.IsEmpty)return StagePoint(point);
            if(!Side.Contains(point))return new Point(-1,-1);
            return new Point((point.X-Side.X)/panelScale+source.X-2,(point.Y-Side.Y)/panelScale+source.Y-2);
        }
        void PaintSide(){
            if(Side.IsEmpty || !source.Equals(SideSource))return;
            g.PushClip(new RectangleGeometry(Side));
            At(Side.X+(2-source.X)*panelScale,Side.Y+(2-source.Y)*panelScale,panelScale);
            if(ToolsOpen)QuickMenu();
            else if(Island && !CompactStage)IslandPanel();
            else if(Overlay!="")Menu();
            else if(Details)Statistics();
            else if(SideMessage!="")Bubble(SideMessage,121,0);
            g.Pop();g.Pop();
        }
        void UiTab(Rect r,string caption,bool active,bool hot){
            double cx=r.X+r.Width*.5,cy=r.Y+r.Height*.5;
            double height=Math.Min(32,r.Height);
            if(active || hot)KeyCap(new Rect(r.X+1,cy-height*.5,r.Width-2,height),active,hot,12.8);
            Text(caption,cx,cy-(active||hot?.9:0),14,active?UiCream:hot?UiInk:UiSoft,active?bold:medium,.5);
        }
        void UiClose(double cx,double cy,bool hot){Stud(cx,cy,25,Symbol.Close,hot);}
        void UiTile(Rect r,double radius,bool chosen,bool hot){
            Plate(chosen?9:hot?10:8,r,Math.Min(radius*1.09,r.Height*.38));
        }
        void UiDivider(double x1,double y,double x2){
            y=Math.Floor(y)+.5;
            Rule(x1,y,x2,y,"A0B9AA94",.93);
            Rule(x1,y+1,x2,y+1,"B3FFFDF2",.88);
        }
        void Switch(double x,double y,bool on){
            Box(x,y,30,16,8,B(on?"447A76":"B0A998"),"495465");
            Rule(x+6,y+1.49,x+24,y+1.49,on?"305954":"8E867A",1.28);
            Emblem(Symbol.Knob,x+(on?22:8),y+7.77,15.22);
        }

        static readonly string[] deckKeys={"house","details","autoFeed","music","effects","menu"};
        static readonly string[] shipKeys={"house","details","music","effects","menu"};
        static readonly string[] petKeys={"house","details","effects","menu"};
        string[] QuickKeys {get{return AtLake?deckKeys:Island?shipKeys:petKeys;}}
        bool SmallMenu {get{return !Island && Mini;}}
        double RowHeight {get{return SmallMenu?34:40;}}
        // Keep the control just above the hair. Its position stays fixed
        // through a step or a breath so it cannot slide out from under a tap.
        internal Rect MenuButton {
            get{
                if(EdgeSheltered)return Rect.Empty;
                double d=(Island?34:Mini?25:29)*controlZoom;
                if(Island){
                    double margin=10*controlZoom;
                    // Legacy 60% / 80% layouts still use a full-size button.
                    // Keep the glass, lamp and menu as separate hit targets.
                    if(InCabin && ViewTier==4){
                        if(CabinIndex!=2 && margin+d>49)margin=33;
                        if(CabinIndex==2)margin=Math.Min(margin,Math.Max(3,54-d));
                    }
                    return new Rect(StageSize.Width-margin-d,10*controlZoom,d,d);
                }
                double y=Mini?Math.Max(1,Math.Round(34/controlZoom-25))*controlZoom:62-d;
                return new Rect(Mini?Math.Max(104,131-d):236-d,y,d,d);
            }
        }
        Rect Corner {get{return MenuButton;}}
        Rect QuickPanel {get{return new Rect(Wide-132,51,122,QuickKeys.Length*RowHeight+12);}}
        Rect QuickRow(int i){return new Rect(Wide-127,57+RowHeight*i,112,RowHeight);}
        public bool QuickOpen {get;private set;}
        public bool ToolsOpen {get{return QuickOpen || bucketMenu;}}
        double quickSince=-10,activeUntil=-10;
        public bool FastUI {get{return Now<activeUntil || Switching;}}
        public void WakeUI(){activeUntil=Now+.23;Invalidate();}
        public void ToggleQuick(){
            QuickOpen=!ToolsOpen;bucketMenu=false;quickSince=Now;WakeUI();
        }
        public void ClearTools(){bucketMenu=QuickOpen=false;Hover=new Point(-1,-1);Invalidate();}
        string QuickHit(){
            if(bucketMenu)return "";
            // An open menu receives panel-local coordinates. Its row values
            // may overlap the stage coordinates of the button.
            if(!QuickOpen)return !EdgeSheltered && Corner.Contains(Hover)?"quick":"";
            var keys=QuickKeys;
            for(int i=0;i<keys.Length;i++)if(QuickRow(i).Contains(Hover))return keys[i];
            return "dismiss";
        }
        void QuickIcon(string key,double x,double y){
            if(key!="details"){Emblem(Symbol.Settings,x,y,21.7);return;}
            // Three raised enamel bars in the same colours as the chart.
            for(int i=0;i<3;i++){
                double height=i==0?7:i==1?16:11;
                Box(x-8+6*i,y+8-height,4.4,height,1.9,B(i==0?UiBlue:i==1?UiSea:UiLilac),UiInk);
            }
        }
        double OpenProgress {get{return Ease((Now-quickSince)/.15);}}
        void CornerButton(){
            var ball=Corner;
            bool hot=Hit()=="quick";
            double d=ball.Width/controlZoom;
            At(ball.X,ball.Y,controlZoom);
            Stud(d/2,d/2,d-1,PanelOpen?Symbol.Close:Symbol.More,hot);
            g.Pop();
        }
        void QuickMenu(){
            if(!QuickOpen)return;
            string hit=Hit();
            var panel=QuickPanel;
            double progress=OpenProgress;
            g.PushOpacity(progress);
            g.PushTransform(new TranslateTransform(0,-2.6*(1-progress)));
            if(!AtLake)Paper(panel,15.2);
            var keys=QuickKeys;
            for(int i=0;i<keys.Length;i++){
                string k=keys[i];
                Rect r=QuickRow(i);
                double y=r.Y+r.Height*.5;
                if(AtLake)Plate(hit==k?2:1,new Rect(r.X,r.Y+1,r.Width,38),15.8);
                else if(hit==k)Inlay(new Rect(r.X+2,r.Y+1,r.Width-4,r.Height-2),false,true);
                else if(i>0 && hit!=keys[i-1])UiDivider(r.X+10,r.Y,r.Right-10);
                bool toggle=k=="house" || k=="autoFeed" || k=="music" || k=="effects";
                if(!toggle)QuickIcon(k,r.X+17.6,y);
                string name="";
                switch(k){
                    case "house":name="桌宠模式";Switch(r.Right-39,y-8,!Island);break;
                    case "music":name="背景音乐";Switch(r.Right-39,y-8,MusicOn);break;
                    case "effects":name="互动音效";Switch(r.Right-39,y-8,EffectsOn);break;
                    case "autoFeed":name="自动吃饭";Switch(r.Right-39,y-8,AutoFeed);break;
                    case "details":name="Token 用量";break;
                    case "menu":name="更多设置";break;
                }
                Text(name,r.X+(toggle?9:31),y-.5,13.65,UiInk,medium);
            }
            g.Pop();g.Pop();
        }
    }
}
