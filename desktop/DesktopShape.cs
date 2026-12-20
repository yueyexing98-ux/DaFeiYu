using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using Avalonia.Controls;
using Avalonia.Platform;

namespace Pulse {
    // Transparent pixels must leave the desktop usable. X11 accepts a set
    // of input rectangles. AppKit supports passing the whole window through
    // while the cursor is outside the current pose.
    internal sealed class DesktopShape(Window window,Face face):IDisposable {
        [StructLayout(LayoutKind.Sequential)]
        struct Area {public short X,Y;public ushort W,H;}
        [StructLayout(LayoutKind.Sequential)]
        readonly struct NSPoint {public readonly double X,Y;}
        const string X11="libX11.so.6",Xext="libXext.so.6",ObjC="/usr/lib/libobjc.A.dylib";
        [DllImport(X11)]static extern IntPtr XOpenDisplay(IntPtr displayName);
        [DllImport(X11)]static extern int XCloseDisplay(IntPtr display);
        [DllImport(X11)]static extern int XFlush(IntPtr display);
        [DllImport(X11)]static extern int XQueryPointer(IntPtr display,IntPtr window,out IntPtr root,out IntPtr child,out int rootX,out int rootY,out int x,out int y,out uint mask);
        [DllImport(Xext)]static extern int XShapeQueryExtension(IntPtr display,out int evt,out int error);
        [DllImport(Xext)]static extern void XShapeCombineRectangles(IntPtr display,IntPtr window,int destKind,int x,int y,[In] Area[] areas,int count,int op,int ordering);
        [DllImport(ObjC)]static extern IntPtr sel_registerName(string name);
        [DllImport(ObjC,EntryPoint="objc_msgSend")]static extern NSPoint MousePosition(IntPtr obj,IntPtr selector);
        [DllImport(ObjC,EntryPoint="objc_msgSend")]static extern IntPtr GetWindow(IntPtr obj,IntPtr selector);
        [DllImport(ObjC,EntryPoint="objc_msgSend")]static extern void IgnoreMouse(IntPtr obj,IntPtr selector,byte value);
        IntPtr handle,display,mouseSelector,ignoreSelector;
        bool checkedSystem,available,ignoring;
        internal bool Active=>Ensure();
        long last;
        readonly List<Area> bands=new();
        int width,height;
        bool[] pixels;
        bool Ensure(){
            if(checkedSystem)return available;
            var native=window.TryGetPlatformHandle();
            if(native==null || native.Handle==IntPtr.Zero)return false;
            checkedSystem=true;handle=native.Handle;
            try{
                if(OperatingSystem.IsLinux() && native.HandleDescriptor=="XID"){
                    display=XOpenDisplay(IntPtr.Zero);
                    available=display!=IntPtr.Zero && XShapeQueryExtension(display,out _,out _)!=0;
                }else if(OperatingSystem.IsMacOS()){
                    if(native.HandleDescriptor=="NSView")handle=GetWindow(handle,sel_registerName("window"));
                    else if(native.HandleDescriptor!="NSWindow")return false;
                    mouseSelector=sel_registerName("mouseLocationOutsideOfEventStream");
                    ignoreSelector=sel_registerName("setIgnoresMouseEvents:");
                    available=handle!=IntPtr.Zero;
                }
            }catch(DllNotFoundException){available=false;}
            catch(EntryPointNotFoundException){available=false;}
            return available;
        }
        internal Point Pointer(double zoom){
            if(!Ensure())return new Point(-100,-100);
            if(OperatingSystem.IsMacOS()){
                var p=MousePosition(handle,mouseSelector);
                return new Point(p.X/zoom,(window.ClientSize.Height-p.Y)/zoom);
            }
            if(XQueryPointer(display,handle,out _,out _,out _,out _,out int x,out int y,out _)!=0)
                return new Point(x/zoom/window.RenderScaling,y/zoom/window.RenderScaling);
            return new Point(-100,-100);
        }
        internal void AdjustMouse(bool captured){
            if(!OperatingSystem.IsMacOS() || !Ensure())return;
            var p=Pointer(1);
            int x=(int)Math.Floor(p.X*window.RenderScaling),y=(int)Math.Floor(p.Y*window.RenderScaling);
            bool pass=!captured && pixels!=null && !face.PanelOpen &&
                (x<0 || y<0 || x>=width || y>=height || !pixels[x+y*width]);
            if(pass==ignoring)return;
            IgnoreMouse(handle,ignoreSelector,(byte)(pass?1:0));ignoring=pass;
        }
        internal void Invalidate()=>last=0;
        internal unsafe void Update(ILockedFramebuffer frame){
            if(!Ensure())return;
            var time=Environment.TickCount64;
            if(time-last<55 && width==frame.Size.Width && height==frame.Size.Height)return;
            last=time;width=frame.Size.Width;height=frame.Size.Height;
            if(OperatingSystem.IsMacOS() && pixels?.Length!=width*height)pixels=new bool[width*height];
            bands.Clear();
            var origin=(byte*)frame.Address;
            double zoom=window.RenderScaling*face.Scale/100.0;
            var menu=face.MenuButton;var stage=face.Stage;
            var side=face.Side;
            // Group neighboring pixels per scanline. Filling very small gaps
            // avoids missing a thin stroke on the edge of a button or a curl.
            for(int y=0;y<height;y++){
                var row=origin+y*frame.RowBytes;
                int start=-1,end=-1;
                double py=(y+.5)/zoom;
                for(int x=0;x<width;x++){
                    double px=(x+.5)/zoom;
                    bool hit=row[4*x+3]>=18 || menu.Contains(px-stage.X,py-stage.Y) ||
                        !side.IsEmpty && side.Contains(px,py) ||
                        face.EdgeSheltered && face.CurlGrip(new Point(px-stage.X,py-stage.Y));
                    if(pixels!=null){pixels[y*width+x]=hit;continue;}
                    if(hit){if(start<0)start=x;end=x;}
                    else if(start>=0 && x-end>2){Band(start,end,y);start=-1;}
                }
                if(start>=0)Band(start,end,y);
            }
            if(display!=IntPtr.Zero && bands.Count<30000){
                XShapeCombineRectangles(display,handle,2,0,0,bands.ToArray(),bands.Count,0,0);
                XFlush(display);
            }
        }
        void Band(int x,int right,int y){
            if(bands.Count>0){
                var previous=bands[^1];
                if(previous.X==x && previous.W==right-x+1 && previous.Y+previous.H==y){
                    previous.H++;bands[^1]=previous;return;
                }
            }
            bands.Add(new Area{X=(short)x,Y=(short)y,W=(ushort)(right-x+1),H=1});
        }
        public void Dispose(){
            if(display!=IntPtr.Zero){XCloseDisplay(display);display=IntPtr.Zero;}
            available=false;
        }
    }
}
