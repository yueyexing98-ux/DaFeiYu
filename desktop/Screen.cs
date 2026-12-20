using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

namespace Pulse {
    // The game clock lives on the UI thread. A render pass draws a single
    // consistent pose and transfers it as premultiplied BGRA at screen DPI.
    internal sealed class ScreenView(Action<System.Windows.Media.DrawingContext,double> paint):Control,IDisposable {
        internal ScreenView(Face face):this((dc,dpi)=>{face.DeviceScale=dpi;face.Paint(dc);}){}
        WriteableBitmap frame;
        internal Action<ILockedFramebuffer> MaskChanged;
        internal double Scale=1;
        internal long FrameCount;
        public override void Render(DrawingContext context){
            var dpi=TopLevel.GetTopLevel(this)?.RenderScaling??1;
            if(Bounds.Width<=0 || Bounds.Height<=0)return;
            var size=new PixelSize((int)Math.Ceiling(Bounds.Width*dpi),(int)Math.Ceiling(Bounds.Height*dpi));
            if(frame==null || frame.PixelSize!=size){
                frame?.Dispose();
                frame=new WriteableBitmap(size,new Vector(96*dpi,96*dpi),PixelFormat.Bgra8888,AlphaFormat.Premul);
            }
            using(var pixels=frame.Lock()){
                var info=new SKImageInfo(size.Width,size.Height,SKColorType.Bgra8888,SKAlphaType.Premul);
                using var surface=SKSurface.Create(info,pixels.Address,pixels.RowBytes);
                var canvas=surface.Canvas;
                canvas.Clear(SKColors.Transparent);
                canvas.Scale((float)(Scale*dpi));
                using(var dc=new System.Windows.Media.DrawingContext(canvas))paint(dc,dpi);
                canvas.Flush();
                MaskChanged?.Invoke(pixels);
            }
            context.DrawImage(frame,new Rect(Bounds.Size));
            FrameCount++;
        }
        public void Dispose(){frame?.Dispose();frame=null;}
    }
}
