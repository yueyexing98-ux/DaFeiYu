using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    // One illustration for the notification area, controls, drag and animation.
    // The foot and glaze never change size while the rice is being eaten.
    public static class RiceBowl {
        static SolidColorBrush Paint(string rgb){
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+rgb));
            b.Freeze();return b;
        }
        static void Path(DrawingContext c,string shape,string color,string outline=null,double width=1){
            Pen p=outline==null?null:new Pen(Paint(outline),width){LineJoin=PenLineJoin.Round,
                StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            c.DrawGeometry(color==null?null:Paint(color),p,Geometry.Parse(shape));
        }
        const string Ink="293850";
        static DrawingGroup Layer(Action<DrawingContext> draw){
            var d=new DrawingGroup();
            using(var c=d.Open())draw(c);
            d.Freeze();return d;
        }
        static readonly DrawingGroup rear=Layer(c=>{
            Path(c,"M-5.7,8.6 L-5.9,10.5 Q-6,12.3 0,12.35 Q6,12.3 5.9,10.5 L5.7,8.6 Z","FFEDCD",Ink,1.32);
            Path(c,"M-.9,11.88 Q2.2,11.7 3.1,10 L5.3,9.5 V10.8 Q3.9,11.8 -.9,11.88Z","B9A384");
            c.DrawEllipse(Paint("FFEBBE"),new Pen(Paint(Ink),1.24),new Point(0,-2.35),14.13,3.85);
            c.DrawEllipse(Paint("B7CED3"),null,new Point(0,-2.24),12.92,3.01);
            Path(c,"M-12,-1.82 Q-10,-4 0,-4 Q9.5,-4 12,-2 Q6,1.7 0,1.2 Q-9,.8 -12,-1.82Z","F6F7F4");
        });
        static readonly DrawingGroup grain=Layer(c=>{
            Path(c,"M-12.94,-2 C-13.42,-4 -12.95,-5.6 -11.29,-5.8 Q-10.8,-8.57 -8.43,-8.11 Q-7,-10.18 -5.5,-9.72 Q-3.8,-12.48 -1.42,-11.45 Q.04,-13.12 2.4,-11.4 Q5.2,-11.95 6.16,-9.68 Q8.72,-10.02 9.2,-7.94 Q11.6,-7.55 11.62,-5.44 Q13.43,-4.96 12.88,-1.8 Q8,2 0,2 Q-7.87,2.3 -12.94,-2Z","FFFEF6",Ink,1.05);
            Path(c,"M-12.45,-2 Q-9,-.87 -7.02,-2.57 Q-5.93,-1.17 -3.63,-2.33 Q-1.95,-1.7 -.43,-3.06 Q1.54,-2.04 3.6,-4.03 Q6.44,-3.67 6.61,-5.44 Q8.72,-5.7 8.04,-8 Q9.03,-7.7 8.84,-6.77 Q10.93,-6.98 11.03,-4.96 Q12.77,-4.73 12.41,-2 Q9,2 -1,2 Q-10,2 -12.45,-2Z","E4E4E5");
            Path(c,"M-10.4,-4.8 Q-9.47,-6.34 -8.5,-5.8 M-6.2,-6.2 Q-5.67,-4.73 -4.3,-4.81 M-2.6,-9.65 L-1.6,-8.32 M.14,-5.43 Q.63,-6.78 1.67,-6.71 M4.04,-9.33 Q5.51,-8.26 5.09,-7.59 M8.14,-4.25 L9.13,-3.46 M-2.24,-3.63 L-1.26,-3.97",null,"D5C7B2",.71);
            Path(c,"M-8.03,-7.12 L-6.87,-7.98 M-3.96,-8.22 L-3.63,-7.25 M.32,-10.51 L1.44,-9.51 M2.96,-5.18 L4.05,-5.53",null,"FFFFFF",1.16);
        });
        static readonly DrawingGroup glaze=Layer(c=>{
            Path(c,"M-14.12,-2.5 C-12.95,1.27 12.91,1.27 14.12,-2.5 C13.94,4.89 8.08,10.29 0,10.42 C-8.08,10.29 -13.94,4.89 -14.12,-2.5Z","487E84",Ink,1.3);
            Path(c,"M-13.08,-.29 C-11.9,7.6 -1.41,11.08 6.65,7.17 Q11.33,5.02 12.86,-.35 Q4.97,2.21 -13.08,-.29Z","7CB6B4");
            Path(c,"M-12.54,1.29 Q-11.38,5.47 -5.41,7.06 Q-2.11,8.28 1.59,7.04 Q7.1,5.06 7.75,.89 Q.27,2.14 -12.54,1.29Z","A2CFCA");
            Path(c,"M-9.77,5.48 Q-4.39,8.24 1.06,7.89 Q6.6,7.73 10.75,4.57 Q6.72,10.06 0,9.81 Q-5.85,9.57 -9.77,5.48Z","44717B");
            Path(c,"M-13.93,-2.5 C-12.69,1.1 12.46,1.1 13.93,-2.5 L13.65,-.4 C10.93,3.31 -10.93,3.31 -13.65,-.4Z","FFDB96",Ink,.85);
            Path(c,"M-11.06,-.51 Q-7.44,.79 -3.95,.84 M-10.43,2.09 L-9.1,3.56",null,"FFFFEA",.75);
            Path(c,"M-4.48,5.37 Q-1.92,6.1 -.12,3.5 Q.61,5.64 3.5,5.19 Q4.72,5.14 5.38,4.43 Q4.53,6.86 1.07,6.55 Q-2.72,7.28 -4.48,5.37Z","FFF9DB");
        });
        public static void Draw(DrawingContext c,double x,double y,double width,double eaten){
            if(width<.08)return;
            c.PushTransform(new TranslateTransform(x,y));
            c.PushTransform(new ScaleTransform(width/30,width/30));
            c.DrawDrawing(rear);
            if(eaten<.999){
                double amount=1-Math.Max(0,eaten);
                c.PushTransform(new ScaleTransform(.62+.38*amount,amount,0,-2.1));
                c.DrawDrawing(grain);
                c.Pop();
            }
            c.DrawDrawing(glaze);
            c.Pop();c.Pop();
        }
    }
}
