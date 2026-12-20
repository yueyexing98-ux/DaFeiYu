using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        static bool Articulated(PuppetPose p,int sign){
            return (sign<0?p.LRaise:p.RRaise)>0 && p.Walking==0 &&
                p.WaveLift==0 && p.Free(sign)>.9999;
        }
        static double ArmLift(PuppetPose p,int sign){
            double fold=1-p.Free(sign)-p.Walking;
            if(fold<1e-6)fold=0;
            return Math.Max(sign>0?Math.Max(p.WaveLift,p.RRaise):p.LRaise,fold);
        }

        static bool Reaching(PuppetPose p,int sign){
            return !Articulated(p,sign) && ArmLift(p,sign)>0;
        }
        // For a reach only the forearm and fingers pass in front of the
        // curls. A prop receives a final pass for the fingers and lace.
        void GestureSleeve(PuppetPose p,int sign,bool handOnly){
            if(Reaching(p,sign))Forearm(p,sign,BendElbow(p,sign),handOnly);
        }
        void WristAndCuff(PuppetPose p,int sign,Point hand,Point cuff,double a){
            double lift=ArmLift(p,sign);
            bool waving=sign>0 && p.WaveLift>0;
            double open=waving?p.WaveOpen:p.Palm(sign);
            // Relax the hanging wrist, then follow the sleeve as it turns
            // upright. At either side of the angle seam the offset is zero.
            double relax=waving?1:1-Ramp(Math.Abs(a),60,180);
            double rotation=a-.28*(1-lift)*relax*a+(waving?p.WristFlex:0);
            // Keep the knuckles on the wrist as the fingers let go. The
            // rod pass adds only the contact surfaces in front of the wood.
            if(p.RodHold>0){
                double support=p.GripAngle-(sign>0?49:0);
                rotation+=(support-rotation)*p.RodHold;
            }
            Pin(hand.X,hand.Y,sign,1,rotation);
            if(open>.005)GreetingPalm(ClothClamp(open));
            else if(!waving && p.Grip(sign)>.39)CurledHand(ClothClamp(p.Walking+.47*(p.Grip(sign)-.38)));
            else if(p.Walking>0)StrollHand(p.Walking);
            else g.DrawDrawing(frontHand);
            g.Pop();
            Pin(cuff.X,cuff.Y,sign*(.91+.068*p.Walking),.83-.165*p.Walking,a);
            g.DrawDrawing(frontCuff);g.Pop();
        }

        // Finger tips unfold from the very same knuckles as the idle drawing.
        // The thumb is part of the outer contour and emerges only on the palm side.
        void GreetingPalm(double open){
            Func<double,double,double,double,Point> f=(x,y,tx,ty)=>
                new Point(x+(tx-x)*open,y+(ty-y)*open);
            var hand=new StreamGeometry();
            using(var c=hand.Open()){
                // The closed contour matches RestHandArt. In the raised
                // palm the little finger leads and the thumb faces out.
                c.BeginFigure(f(-4.05,-4.4,-3.37,-3.71),true,true);
                c.BezierTo(f(-1.8,-5.25,-2.68,-5.12),f(2.68,-5.12,1.8,-5.25),f(3.96,-3.71,3.46,-4.4),true,true);
                c.BezierTo(f(4.61,-2.48,3.89,-2.17),f(4.84,-.32,4.28,.68),f(4.46,1.3,4.63,4.15),true,true);
                c.BezierTo(f(4.31,2.08,4.95,6.03),f(3.89,2.53,3.31,6.46),f(3.22,2.66,2.47,3.8),true,true);
                c.QuadraticBezierTo(f(2.99,3.36,2.73,7),f(2.49,3.68,1.76,7.21),true,true);
                c.BezierTo(f(2.15,3.89,.59,7.48),f(1.73,3.98,.55,6.56),f(1.21,3.94,.14,4.48),true,true);
                c.QuadraticBezierTo(f(.62,4.57,.15,7.89),f(-.02,4.66,-1.02,7.89),true,true);
                c.BezierTo(f(-.45,4.72,-2.28,7.89),f(-.89,4.61,-2.19,6.61),f(-1.35,4.32,-2.21,4.46),true,true);
                c.BezierTo(f(-2.15,4.46,-2.58,6.23),f(-2.76,4.25,-3.07,7.06),f(-3.22,3.8,-3.67,6.95),true,true);
                c.BezierTo(f(-3.67,3.36,-5.18,6.68),f(-3.95,2.68,-4.45,4.49),f(-4.07,1.91,-3.98,1.94),true,true);
                c.QuadraticBezierTo(f(-4.25,.96,-5.23,3.08),f(-4.32,0,-6.02,2.29),true,true);
                c.BezierTo(f(-4.37,-.77,-6.79,1.54),f(-4.37,-1.55,-5.87,.29),f(-4.31,-2.34,-4.87,-.91),true,true);
                c.BezierTo(f(-4.27,-3.02,-4.04,-1.87),f(-4.18,-3.7,-3.61,-2.65),f(-4.05,-4.4,-3.37,-3.71),true,true);
            }
            g.DrawGeometry(Grad("F2B6A7","FFE9DB",.38,1),null,hand);
            g.PushClip(hand);
            g.DrawEllipse(B("FFF1E4"),null,new Point(-.23,.36+2.03*open),3.71+.93*open,1.88+3.95*open);
            if(open>.02){
                g.PushOpacity(open);
                Fill("M-3.95,2 Q-2.31,1.66 -2.12,-.81 Q-2.89,1.21 -3.95,2Z","EDAC9A");
                Fill("M2.72,1.75 Q1.57,.85 -.58,1.49 Q1.19,1.3 2.72,1.75Z","F4C1AF");
                g.Pop();
            }
            g.PushOpacity(1-open);
            for(int i=0;i<3;i++){
                double x=i==0?-1.35:i==1?1.21:3.22;
                double y=i==0?4.32:i==1?3.94:2.66;
                var v=f(x,y,i==0?-2.21:i==1?.14:2.47,i==2?3.8:4.47);
                var tip=new StreamGeometry();
                using(var c=tip.Open()){
                    c.BeginFigure(v-new Vector(.29,.36),true,true);
                    c.QuadraticBezierTo(v-new Vector(.02,.84),v-new Vector(.07,1.81-.62*open),true,true);
                    c.QuadraticBezierTo(v+new Vector(.42,-1.07),v+new Vector(.24,-.28),true,true);
                }
                g.DrawGeometry(B("AE675F"),null,tip);
            }
            g.Pop();g.Pop();
            g.DrawGeometry(null,Stroke(B("56323F"),.94-.16*open),hand);
        }
    }
}
