using System;
using SkiaSharp;
using System.Windows.Media.Imaging;

namespace System.Windows.Media {
    internal class DrawingGroup:IDisposable {
        internal SKPicture Picture;
        internal Rect Bounds=Rect.Empty;
        public DrawingContext Open()=>new(this);
        public void Freeze(){}
        public void Dispose(){Picture?.Dispose();Picture=null;}
    }
    public sealed class DrawingContext:IDisposable {
        readonly SKCanvas canvas;
        readonly DrawingGroup group;
        readonly SKPictureRecorder recorder;
        readonly SKPaint paint=new();
        readonly SKPaint layer=new();
        readonly SKPaint image=new(){FilterQuality=SKFilterQuality.Medium,IsAntialias=true};
        int depth;
        internal DrawingContext(SKCanvas surface){canvas=surface;}
        internal DrawingContext(DrawingGroup target){
            group=target;
            recorder=new SKPictureRecorder();
            canvas=recorder.BeginRecording(new SKRect(-8192,-8192,8192,8192));
        }
        public void Dispose(){
            while(depth>0)Pop();
            if(recorder!=null){
                group.Picture=recorder.EndRecording();
                recorder.Dispose();
            }
            paint.Dispose();layer.Dispose();image.Dispose();
        }
        void Include(SKRect box,float inflate=0){
            if(group==null)return;
            if(inflate>0)box.Inflate(inflate,inflate);
            var rect=canvas.TotalMatrix.MapRect(box);
            var clip=canvas.DeviceClipBounds;
            var l=Math.Max(rect.Left,clip.Left);var t=Math.Max(rect.Top,clip.Top);
            var r=Math.Min(rect.Right,clip.Right);var b=Math.Min(rect.Bottom,clip.Bottom);
            if(l<=r && t<=b)group.Bounds.Union(new Rect(l,t,r-l,b-t));
        }
        SKPaint Ink(Brush fill,Pen pen,SKRect bounds){
            paint.Reset();paint.IsAntialias=true;
            if(pen!=null){
                paint.Style=SKPaintStyle.Stroke;
                paint.StrokeWidth=pen.Width;
                paint.StrokeCap=pen.StartLineCap==PenLineCap.Round?SKStrokeCap.Round:SKStrokeCap.Butt;
                paint.StrokeJoin=pen.LineJoin==PenLineJoin.Round?SKStrokeJoin.Round:SKStrokeJoin.Miter;
                if(pen.DashStyle!=null){
                    using var dashes=SKPathEffect.CreateDash(Array.ConvertAll(pen.DashStyle.Dashes,x=>x*pen.Width),pen.DashStyle.Offset);
                    paint.PathEffect=dashes;
                }
                fill=pen.Brush;
            }
            fill.Apply(paint,bounds);
            return paint;
        }
        internal void PushTransform(Transform transform){
            canvas.Save();depth++;
            var m=transform.Matrix;canvas.Concat(ref m);
        }
        internal void PushClip(Geometry region){
            canvas.Save();depth++;
            canvas.ClipPath(region.Path,SKClipOperation.Intersect,true);
        }
        internal void PushOpacity(double opacity){
            depth++;
            if(opacity>=.9999){canvas.Save();return;}
            layer.Color=SKColors.White.WithAlpha((byte)Math.Round(255*Math.Clamp(opacity,0,1)));
            canvas.SaveLayer(layer);
        }
        public void Pop(){
            if(depth==0)throw new InvalidOperationException("Unbalanced drawing state");
            canvas.Restore();depth--;
        }
        internal void DrawDrawing(DrawingGroup drawing){
            if(drawing.Bounds.IsEmpty)return;
            Include(drawing.Bounds.Native);
            canvas.DrawPicture(drawing.Picture);
        }
        internal void DrawImage(BitmapSource source,Rect target){
            if(target.Width<=0 || target.Height<=0)return;
            Include(target.Native);
            image.FilterQuality=source.PixelWidth<=192?SKFilterQuality.Low:SKFilterQuality.Medium;
            source.Draw(canvas,target.Native,image);
        }
        internal void DrawGeometry(Brush fill,Pen pen,Geometry geometry){
            var r=geometry.Path.Bounds;
            Include(r,(pen?.Width??0)/2);
            if(fill!=null)canvas.DrawPath(geometry.Path,Ink(fill,null,r));
            if(pen!=null)canvas.DrawPath(geometry.Outline??geometry.Path,Ink(null,pen,r));
        }
        internal void DrawLine(Pen pen,Point a,Point b){
            var r=new SKRect((float)Math.Min(a.X,b.X),(float)Math.Min(a.Y,b.Y),(float)Math.Max(a.X,b.X),(float)Math.Max(a.Y,b.Y));
            Include(r,pen.Width/2);
            canvas.DrawLine(a.Native,b.Native,Ink(null,pen,r));
        }
        internal void DrawEllipse(Brush fill,Pen pen,Point center,double rx,double ry){
            var r=new SKRect((float)(center.X-rx),(float)(center.Y-ry),(float)(center.X+rx),(float)(center.Y+ry));
            Include(r,(pen?.Width??0)/2);
            if(fill!=null)canvas.DrawOval(r,Ink(fill,null,r));
            if(pen!=null)canvas.DrawOval(r,Ink(null,pen,r));
        }
        internal void DrawRectangle(Brush fill,Pen pen,Rect bounds)=>DrawRoundedRectangle(fill,pen,bounds,0,0);
        internal void DrawRoundedRectangle(Brush fill,Pen pen,Rect bounds,double rx,double ry){
            var r=bounds.Native;
            Include(r,(pen?.Width??0)/2);
            if(fill!=null)canvas.DrawRoundRect(r,(float)rx,(float)ry,Ink(fill,null,r));
            if(pen!=null)canvas.DrawRoundRect(r,(float)rx,(float)ry,Ink(null,pen,r));
        }
    }
    internal sealed class DrawingVisual:DrawingGroup {
        public DrawingContext RenderOpen()=>Open();
        // Rasterize just the hit region in the coordinates of the last
        // painted pose. No new motion sample is taken during a press.
        internal bool Hit(Point point,double radius){
            int range=(int)Math.Ceiling(radius);
            using var patch=new SKBitmap(2*range+1,2*range+1,SKColorType.Bgra8888,SKAlphaType.Premul);
            using var ctx=new SKCanvas(patch);
            ctx.Clear(SKColors.Transparent);
            ctx.Translate((float)(range+.5-point.X),(float)(range+.5-point.Y));
            ctx.DrawPicture(Picture);
            ctx.Flush();
            for(int y=-range;y<=range;y++)for(int x=-range;x<=range;x++){
                if(x*x+y*y<=radius*radius && patch.GetPixel(x+range,y+range).Alpha>24)return true;
            }
            return false;
        }
    }
    internal enum HitTestResultBehavior {Stop}
    internal class HitTestResult {}
    internal sealed class GeometryHitTestParameters(EllipseGeometry shape){
        internal SKRect Bounds=shape.Path.Bounds;
    }
    internal static class VisualTreeHelper {
        internal static DpiScale GetDpi(FrameworkElement view)=>new(view.DeviceScale,view.DeviceScale);
        internal static HitTestResult HitTest(DrawingVisual view,Point p)=>view.Hit(p,0)?new HitTestResult():null;
        internal static void HitTest(DrawingVisual view,object filter,Func<HitTestResult,HitTestResultBehavior> notify,GeometryHitTestParameters query){
            var r=query.Bounds;
            if(view.Hit(new Point(r.MidX,r.MidY),r.Width/2))notify(new HitTestResult());
        }
    }
}
