// The painter uses a small subset of WPF's drawing vocabulary. Keep those
// types local to this assembly so the same joint curves and hit regions can
// run on Skia without a Windows desktop runtime.
using System;
using SkiaSharp;

namespace System.Windows {
    internal struct Point(double x,double y) {
        public double X=x,Y=y;
        public static Vector operator -(Point a,Point b)=>new(a.X-b.X,a.Y-b.Y);
        public static Point operator +(Point a,Vector b)=>new(a.X+b.X,a.Y+b.Y);
        public static Point operator -(Point a,Vector b)=>new(a.X-b.X,a.Y-b.Y);
        internal readonly SKPoint Native=>new((float)X,(float)Y);
    }
    internal struct Vector(double x,double y) {
        public double X=x,Y=y;
        public readonly double LengthSquared=>X*X+Y*Y;
        public readonly double Length=>Math.Sqrt(LengthSquared);
        public void Normalize(){var n=Length;if(n>0){X/=n;Y/=n;}}
        public static double Multiply(Vector a,Vector b)=>a.X*b.X+a.Y*b.Y;
        public static double AngleBetween(Vector a,Vector b)=>Math.Atan2(a.X*b.Y-a.Y*b.X,Multiply(a,b))*180/Math.PI;
        public static Vector operator +(Vector a,Vector b)=>new(a.X+b.X,a.Y+b.Y);
        public static Vector operator -(Vector a,Vector b)=>new(a.X-b.X,a.Y-b.Y);
        public static Vector operator -(Vector a)=>new(-a.X,-a.Y);
        public static Vector operator *(Vector a,double b)=>new(a.X*b,a.Y*b);
        public static Vector operator *(double b,Vector a)=>a*b;
        public static Vector operator /(Vector a,double b)=>new(a.X/b,a.Y/b);
    }
    internal readonly record struct Size(double Width,double Height);
    internal readonly record struct Int32Rect(int X,int Y,int Width,int Height);
    internal record struct Rect(double X,double Y,double Width,double Height) {
        public Rect(Point p,Size s):this(p.X,p.Y,s.Width,s.Height){}
        public Rect(Size s):this(0,0,s.Width,s.Height){}
        public static readonly Rect Empty=new(0,0,-1,-1);
        public readonly double Left=>X;
        public readonly double Top=>Y;
        public readonly double Right=>X+Width;
        public readonly double Bottom=>Y+Height;
        public readonly Size Size=>new(Width,Height);
        public readonly bool IsEmpty=>Width<0;
        public Point Location {readonly get=>new(X,Y);set{X=value.X;Y=value.Y;}}
        public void Offset(double dx,double dy){X+=dx;Y+=dy;}
        public void Scale(double sx,double sy){
            if(IsEmpty)return;
            X=(sx<0?Right:X)*sx;Y=(sy<0?Bottom:Y)*sy;
            Width*=Math.Abs(sx);Height*=Math.Abs(sy);
        }
        public void Union(Point p)=>Union(new Rect(p.X,p.Y,0,0));
        public void Union(Rect r){
            if(r.IsEmpty)return;
            if(IsEmpty){this=r;return;}
            var right=Math.Max(Right,r.Right);var bottom=Math.Max(Bottom,r.Bottom);
            X=Math.Min(X,r.X);Y=Math.Min(Y,r.Y);Width=right-X;Height=bottom-Y;
        }
        public readonly bool Contains(Point p)=>Contains(p.X,p.Y);
        public readonly bool Contains(double x,double y)=>!IsEmpty && x>=X && x<=Right && y>=Y && y<=Bottom;
        public readonly bool IntersectsWith(Rect r)=>!IsEmpty && !r.IsEmpty && r.Right>=X && r.Bottom>=Y && Right>=r.X && Bottom>=r.Y;
        internal readonly SKRect Native=>new((float)X,(float)Y,(float)Right,(float)Bottom);
    }
    internal readonly record struct DpiScale(double DpiScaleX,double DpiScaleY) {
        internal double PixelsPerDip=>DpiScaleY;
    }
    internal static class PresentationSource {
        internal static object FromVisual(FrameworkElement e)=>e.RequestRender;
    }
    internal abstract class FrameworkElement {
        internal double Width,Height,DeviceScale=1;
        internal Action RequestRender;
        internal void InvalidateVisual()=>RequestRender?.Invoke();
        internal void Paint(Media.DrawingContext dc)=>OnRender(dc);
        protected abstract void OnRender(Media.DrawingContext dc);
    }
    internal enum FlowDirection {LeftToRight}
    internal enum FontWeight {Normal=400,SemiBold=600,Bold=700}
    internal static class FontWeights {
        internal const FontWeight Normal=FontWeight.Normal,SemiBold=FontWeight.SemiBold,Bold=FontWeight.Bold;
    }
}
namespace System.Windows.Input {
    [Flags] internal enum ModifierKeys {None=0,Control=1,Other=2}
}
namespace System.Windows.Media {
    internal struct Matrix(double a,double b,double c,double d,double x,double y) {
        double m11=a,m12=b,m21=c,m22=d,dx=x,dy=y;
        public static Matrix Identity=>new(1,0,0,1,0,0);
        public void Scale(double sx,double sy){m11*=sx;m21*=sx;dx*=sx;m12*=sy;m22*=sy;dy*=sy;}
        public void Rotate(double degrees){
            if(degrees==0)return;
            var (sin,cos)=Math.SinCos(degrees*Math.PI/180);
            (m11,m12)=(m11*cos-m12*sin,m11*sin+m12*cos);
            (m21,m22)=(m21*cos-m22*sin,m21*sin+m22*cos);
            (dx,dy)=(dx*cos-dy*sin,dx*sin+dy*cos);
        }
        public void Translate(double tx,double ty){dx+=tx;dy+=ty;}
        internal readonly SKMatrix Native=>new((float)m11,(float)m21,(float)dx,(float)m12,(float)m22,(float)dy,0,0,1);
    }
    internal abstract class Transform {internal SKMatrix Matrix;}
    internal sealed class MatrixTransform:Transform {
        public MatrixTransform(Matrix m){Matrix=m.Native;}
        public MatrixTransform(double a,double b,double c,double d,double x,double y):this(new Matrix(a,b,c,d,x,y)){}
    }
    internal sealed class RotateTransform:Transform {
        public RotateTransform(double angle,double x=0,double y=0){Matrix=SKMatrix.CreateRotationDegrees((float)angle,(float)x,(float)y);}
    }
    internal sealed class TranslateTransform:Transform {
        public TranslateTransform(double x,double y){Matrix=SKMatrix.CreateTranslation((float)x,(float)y);}
    }
    internal sealed class ScaleTransform:Transform {
        public ScaleTransform(double sx,double sy,double x=0,double y=0){Matrix=SKMatrix.CreateScale((float)sx,(float)sy,(float)x,(float)y);}
    }
    internal enum BitmapScalingMode {HighQuality}
    internal enum TextRenderingMode {Grayscale}
    internal static class RenderOptions { internal static void SetBitmapScalingMode(DrawingGroup group,BitmapScalingMode mode){} }
    internal static class TextOptions { internal static void SetTextRenderingMode(FrameworkElement e,TextRenderingMode mode){} }
}
