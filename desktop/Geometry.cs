using System;
using System.Collections.Generic;
using System.Globalization;
using SkiaSharp;

namespace System.Windows.Media {
    internal readonly struct Color(SKColor native) {
        internal readonly SKColor Native=native;
        public byte R=>Native.Red;
        public byte G=>Native.Green;
        public byte B=>Native.Blue;
        public static Color FromRgb(byte r,byte g,byte b)=>new(new SKColor(r,g,b));
        public static Color FromArgb(byte a,byte r,byte g,byte b)=>new(new SKColor(r,g,b,a));
    }
    internal static class ColorConverter {
        public static Color ConvertFromString(string hex){
            uint n=uint.Parse(hex.AsSpan(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture);
            return new Color(new SKColor(hex.Length==7?n|0xff000000:n));
        }
    }
    internal abstract class Brush {
        internal abstract void Apply(SKPaint paint,SKRect rect);
        internal virtual void Freeze(){}
    }
    internal sealed class SolidColorBrush(Color color):Brush {
        internal override void Apply(SKPaint paint,SKRect rect)=>paint.Color=color.Native;
    }
    internal readonly record struct GradientStop(Color Color,double Offset);
    internal abstract class GradientBrush(Color a,Color b):Brush {
        public readonly List<GradientStop> GradientStops=[new(a,0),new(b,1)];
        SKColor[] colors;
        float[] stops;
        internal override void Freeze(){
            GradientStops.Sort((l,r)=>l.Offset.CompareTo(r.Offset));
            colors=GradientStops.ConvertAll(s=>s.Color.Native).ToArray();
            stops=GradientStops.ConvertAll(s=>(float)s.Offset).ToArray();
        }
        internal abstract SKShader Shader(SKColor[] colors,float[] stops,SKMatrix matrix);
        internal override void Apply(SKPaint paint,SKRect rect){
            if(stops==null)Freeze();
            var matrix=new SKMatrix(Math.Max(.01f,rect.Width),0,rect.Left,0,Math.Max(.01f,rect.Height),rect.Top,0,0,1);
            using var shader=Shader(colors,stops,matrix);
            paint.Color=SKColors.White;
            paint.Shader=shader;
        }
    }
    internal sealed class LinearGradientBrush(Color a,Color b,Point from,Point to):GradientBrush(a,b) {
        internal override SKShader Shader(SKColor[] colors,float[] stops,SKMatrix matrix)=>
            SKShader.CreateLinearGradient(from.Native,to.Native,colors,stops,SKShaderTileMode.Clamp,matrix);
    }
    internal sealed class RadialGradientBrush(Color a,Color b):GradientBrush(a,b) {
        internal override SKShader Shader(SKColor[] colors,float[] stops,SKMatrix matrix)=>
            SKShader.CreateRadialGradient(new SKPoint(.5f,.5f),.5f,colors,stops,SKShaderTileMode.Clamp,matrix);
    }
    internal enum PenLineCap {Flat,Round}
    internal enum PenLineJoin {Miter,Round}
    internal sealed class DashStyle(double[] dashes,double offset) {
        internal float[] Dashes=Array.ConvertAll(dashes,x=>(float)x);
        internal float Offset=(float)offset;
    }
    internal sealed class Pen(Brush brush,double width) {
        public readonly Brush Brush=brush;
        public readonly float Width=(float)width;
        public PenLineCap StartLineCap,EndLineCap;
        public PenLineJoin LineJoin;
        public DashStyle DashStyle;
    }
    internal class Geometry {
        internal readonly SKPath Path;
        internal SKPath Outline;
        internal Geometry(SKPath path){Path=path;}
        internal Geometry():this(new SKPath{FillType=SKPathFillType.EvenOdd}){}
        public static Geometry Parse(string s){
            bool nonzero=s.StartsWith("F1",StringComparison.Ordinal);
            var path=SKPath.ParseSvgPathData(s.StartsWith("F",StringComparison.Ordinal)?s.Substring(2):s);
            if(path==null)throw new FormatException("Invalid vector path");
            path.FillType=nonzero?SKPathFillType.Winding:SKPathFillType.EvenOdd;
            return new Geometry(path);
        }
        internal void Freeze(){}
    }
    internal sealed class RectangleGeometry:Geometry {
        internal RectangleGeometry(Rect bounds,double rx=0,double ry=0){
            if(rx==0 && ry==0)Path.AddRect(bounds.Native);
            else Path.AddRoundRect(bounds.Native,(float)rx,(float)ry);
        }
    }
    internal sealed class EllipseGeometry:Geometry {
        internal EllipseGeometry(Point center,double rx,double ry)=>Path.AddOval(SKRect.Create(center.Native.X-(float)rx,center.Native.Y-(float)ry,(float)(rx*2),(float)(ry*2)));
    }
    internal enum SweepDirection {Clockwise,Counterclockwise}
    internal sealed class StreamGeometry:Geometry {
        public StreamContext Open()=>new(this);
    }
    internal sealed class StreamContext(StreamGeometry owner):IDisposable {
        readonly SKPath path=owner.Path;
        bool close,solid=true,draw;
        SKPath outline;
        void FinishFigure(){
            if(!close)return;
            path.Close();
            if(outline!=null && solid)outline.Close();
        }
        public void BeginFigure(Point p,bool filled,bool closed){
            FinishFigure();
            path.MoveTo(p.Native);outline?.MoveTo(p.Native);close=closed;solid=true;
        }
        void Segment(bool stroked,Point end){
            if(!stroked){
                solid=false;
                if(draw)outline??=new SKPath(path);
                outline?.MoveTo(end.Native);
            }else{
                if(!solid && outline==null){
                    outline=new SKPath();
                    outline.MoveTo(path.LastPoint);
                }
                draw=true;
            }
        }
        public void LineTo(Point p,bool stroked,bool smooth){
            Segment(stroked,p);path.LineTo(p.Native);
            if(stroked)outline?.LineTo(p.Native);
        }
        public void QuadraticBezierTo(Point a,Point end,bool stroked,bool smooth){
            Segment(stroked,end);path.QuadTo(a.Native,end.Native);
            if(stroked)outline?.QuadTo(a.Native,end.Native);
        }
        public void BezierTo(Point a,Point b,Point end,bool stroked,bool smooth){
            Segment(stroked,end);path.CubicTo(a.Native,b.Native,end.Native);
            if(stroked)outline?.CubicTo(a.Native,b.Native,end.Native);
        }
        public void ArcTo(Point to,Size r,double angle,bool large,SweepDirection direction,bool stroked,bool smooth){
            Segment(stroked,to);
            void Arc(SKPath curve)=>curve.ArcTo((float)r.Width,(float)r.Height,(float)angle,large?SKPathArcSize.Large:SKPathArcSize.Small,
                direction==SweepDirection.Clockwise?SKPathDirection.Clockwise:SKPathDirection.CounterClockwise,to.Native.X,to.Native.Y);
            Arc(path);if(stroked && outline!=null)Arc(outline);
        }
        public void Dispose(){FinishFigure();owner.Outline=outline;}
    }
    internal abstract class PathSegment {internal abstract void Apply(SKPath s);}
    internal sealed class LineSegment(Point p,bool stroked):PathSegment {
        internal override void Apply(SKPath s)=>s.LineTo(p.Native);
        internal bool IsStroked=>stroked;
    }
    internal sealed class BezierSegment(Point a,Point b,Point end,bool stroked):PathSegment {
        internal override void Apply(SKPath s)=>s.CubicTo(a.Native,b.Native,end.Native);
        internal bool IsStroked=>stroked;
    }
    internal class PathFigure {
        public Point StartPoint;
        public bool IsClosed;
        public List<PathSegment> Segments=new();
        public PathFigure Clone()=>new(){StartPoint=StartPoint,IsClosed=IsClosed,Segments=new(Segments)};
    }
    internal sealed class PathGeometry:Geometry {
        public PathGeometry(PathFigure[] figures){
            foreach(var f in figures){
                Path.MoveTo(f.StartPoint.Native);
                foreach(var s in f.Segments)s.Apply(Path);
                if(f.IsClosed)Path.Close();
            }
        }
    }
}
