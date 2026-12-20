using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // The sole point is under the ankle. The heel remains there while
        // the toe comes into view on the same side for both feet.
        void WalkingShoe(PuppetPose p,int sign,Point sole,double shoe,double width){
            double yaw=sign*p.Turn;
            double t=ClothClamp(Math.Abs(p.Profile));
            if(t==0){
                Pin(sole.X,sole.Y,sign*width,1,shoe);
                Fabric(Cloth.Shoe,ShoeArt);
                Pin(1.75*yaw,0,1+.1*Math.Abs(yaw),1);
                Fabric(Cloth.Toe,ToeArt);
                g.Pop();g.Pop();
                return;
            }
            int dir=Math.Sign(p.Profile),outer=sign*dir;
            Pin(sole.X,sole.Y,dir*width,1,shoe);

            // Heel cup, with a raised back and a low cut above the instep.
            var cup=new StreamGeometry();
            using(var c=cup.Open()){
                c.BeginFigure(new Point(-7-.45*t,-10-.35*t),true,true);
                c.QuadraticBezierTo(new Point(-7.3-.65*t,-6),new Point(-6-1.35*t,-3),true,true);
                c.QuadraticBezierTo(new Point(-5-2*t,-.3),new Point(-.4,-.1),true,true);
                c.BezierTo(new Point(5,0),new Point(8+5*t,-.6),new Point(8+5*t,-4),true,true);
                c.QuadraticBezierTo(new Point(8+4*t,-8),new Point(6.6+2.3*t,-10),true,true);
                c.QuadraticBezierTo(new Point(0,-6.8),new Point(-7-.45*t,-10-.35*t),true,true);
            }
            g.DrawGeometry(Grad("39416A","181E43"),Stroke(B(Seam),1),cup);
            Pin(0,0,1,1-.26*t);
            Fill("M-6.5,-12 L-5.3,-12 -3.7,-6H-6Z M5.4,-12 L6.5,-12 7,-6 4,-7Z","202849");
            g.Pop();
            // The strap wraps over a narrow crescent of white stocking.
            Pin(5.95*t,0,1-.21*t,1-.047*t);
            Silk("M-5,-10 C-4,-14 4,-14 5.5,-10 C2,-8 -2,-8 -5,-10Z","E5DDED","FFF9EF",Seam,1.15);
            SeamLine("M-5,-10 C-4,-13 4,-13 5,-10","44395B",.92);
            g.Pop();

            // One continuous outline from the heel through the rounded toe.
            // The front of the instep grows longer without stretching the cuff.
            double offset=outer*1.75*yaw*(1-t);
            Pin(offset,0,1+.1*Math.Abs(yaw)*(1-t),1);
            var upper=new StreamGeometry();
            using(var c=upper.Open()){
                c.BeginFigure(new Point(-7-.4*t,-4),true,true);
                c.QuadraticBezierTo(new Point(-7-.4*t,-8-.65*t),new Point(-1+2*t,-8.2+.3*t),true,true);
                c.BezierTo(new Point(4+2*t,-8.4+.95*t),new Point(7.6+8.2*t,-7.5-5.9*t),
                    new Point(7.5+9.1*t,-4-.8*t),true,true);
                c.BezierTo(new Point(7.7+9.1*t,0),new Point(1+8*t,.1-.45*t),new Point(1+3*t,.1-.35*t),true,true);
                c.QuadraticBezierTo(new Point(-6-1.8*t,.3),new Point(-7-.4*t,-4),true,true);
            }
            g.DrawGeometry(Grad("404D7D","242951",.14),Stroke(B(Seam),.88),upper);
            var soleEdge=new StreamGeometry();
            using(var c=soleEdge.Open()){
                c.BeginFigure(new Point(-5-2*t,-2-.9*t),false,false);
                c.QuadraticBezierTo(new Point(1+3*t,.1-1.3*t),new Point(6+10*t,-2.4-1.9*t),true,true);
            }
            g.DrawGeometry(null,Stroke(B("171A39"),1.05+t*.54),soleEdge);

            // A glint on the toe and a separate, much smaller brass fastening.
            double shine=outer*-2.8*(1-t)+12.72*t;
            At(shine,-5.7-1.76*t,1-.13*t,13*t);
            Oval(0,0,1.8,.82,"ACCCE8");Dot(.55,-.19,.42,"F4F9FF");
            g.Pop();
            double stud=outer*6*(1-t)+3.1*t;
            if(outer>0)g.PushOpacity(1-t);
            At(stud,-7.34-1.12*t,1-.11*t);
            Dot(0,0,1.04,"703D3F");Dot(0,-.1,.8,"FFD270");Dot(-.2,-.35,.38,"FFFBD3");
            g.Pop();
            if(outer>0)g.Pop();
            g.Pop();g.Pop();
        }
    }
}
