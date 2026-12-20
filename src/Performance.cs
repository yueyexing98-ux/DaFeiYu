using System;
using System.Windows;

namespace Pulse {
    partial class Face {
        // For gestures without a prop, animate two rigid links instead of
        // solving for a wrist placed almost on top of the shoulder. Angles
        // are measured from the vertical, positive towards the outside.
        static void ArmArc(PuppetPose p,int side,double amount,double upperAngle,
                           double foreAngle,double handOpen=0,double grip=.38){
            if(amount<=0 && p.Turn==0)return;
            Point root=Shoulder(p,side);
            Vector upper=side<0?p.LUpper:p.RUpper;
            Vector fore=p.Wrist(side)-p.Chest-new Vector(side*ShoulderOffset,0)-upper;
            double a=Math.Atan2(side*upper.X,upper.Y);
            double b=Math.Atan2(side*fore.X,fore.Y);
            a+=(upperAngle-a)*amount;
            b+=(foreAngle-b)*amount;
            upper=new Vector(side*Math.Sin(a),Math.Cos(a))*upper.Length;
            fore=new Vector(side*Math.Sin(b),Math.Cos(b))*fore.Length;
            if(side<0){
                p.LUpper=upper;p.Left=root+upper+fore;p.LRaise=amount;
                p.LPalm=handOpen*amount;p.LGrip+=(grip-p.LGrip)*amount;
            }else{
                p.RUpper=upper;p.Right=root+upper+fore;p.RRaise=amount;
                p.RPalm=handOpen*amount;p.RGrip+=(grip-p.RGrip)*amount;
            }
        }
        static void MorningReach(PuppetPose p,double t){
            // The arms travel around the hair on the way up. One shoulder
            // reaches a little higher, then both wrists go soft on the exhale.
            double gather=Beat(t,0,.142,.326);
            double length=Gate(t,.118,.495,.661,1.012);
            double lean=Beat(t,.315,.68,.964);
            double exhale=Beat(t,.755,.996,1.15);
            p.MoveBody(1.75*lean,2.77*gather-2.31*length+1.54*exhale);
            p.Tilt(2.8*lean,-1.51*length,5.6*lean-3.56*gather-2.3*exhale);
            p.Pitch+=.26*gather-.535*length+.17*exhale;
            for(int s=-1;s<=1;s+=2){
                double lag=s>0?.053:0;
                double arc=Gate(t,.1+lag,.492+lag,.673+lag,1.026+lag);
                double extend=Gate(t,.21+lag,.534+lag,.673+lag,.924+lag);
                ArmArc(p,s,arc,1.30+.13*extend-.14*lean*s,
                    1.61+.32*extend-.13*lean*s,.68);
            }
            CloseEyes(p,Gate(t,.075,.233,.736,1.002));
            p.Mouth+=.79*Gate(t,.154,.445,.607,.858);
            p.Smile+=.23*length+.32*exhale;p.Blush+=.45*length;
            p.Tail+=.65*length-.32*exhale;
            p.TailBend+=.49*lean-.28*gather;
            p.Skirt-=4.35*lean;p.Sway-=6.9*Beat(t,.371,.736,1.109);
            p.Tuft+=10.8*gather-10.4*lean+6.8*exhale;
        }
        static void LittleMelody(PuppetPose p,double t){
            // Four sung phrases. A tiny intake of breath separates them.
            double hold=Gate(t,.04,1.28,7.29,8.39);
            double tune=Gate(t,.42,1.12,7.13,8.16);
            double phrase=Gate(t,.76,1.06,2.10,2.45)+Gate(t,2.46,2.75,3.63,3.98)
                +Gate(t,4.21,4.62,5.69,6.04)+Gate(t,6.14,6.48,7.27,7.67);
            double beat=(t-.57)*Math.PI/1.69;
            double rock=tune*Math.Sin(beat),follow=tune*Math.Sin(beat-.56);
            double pulse=Math.Sin(2*beat)*tune;
            p.MoveBody(2.38*rock,.78*pulse-.77*hold);
            p.Tilt(1.08*rock,-.84*phrase,-3.65*hold+6.15*follow);
            p.Yaw+=.084*rock;p.Turn+=.088*rock;
            p.Pitch+=.136*pulse-.29*phrase;
            // Hum with a hand over the heart. Mark time with the other
            // wrist, keeping its elbow below the shoulder on every beat.
            double conduct=Gate(t,.56,1.84,6.99,8.24);
            ArmArc(p,-1,hold,.34+.032*rock,-2.035-.076*phrase,0,.71);
            ArmArc(p,1,conduct,.55+.086*follow,-1.33+.23*pulse-.115*phrase,.18);
            CloseEyes(p,Gate(t,.57,1.03,3.59,4.12)+Gate(t,4.36,4.82,7.36,7.85));
            p.Smile+=.67*hold;p.Blush+=.64*tune;
            p.Mouth+=phrase*(.59+.13*Math.Sin(beat*6)+.1*Math.Sin(t*5.3));
            p.Notes=tune;
            p.Skirt-=2.7*rock;p.Sway-=3.9*follow;
            p.Tuft+=7.1*tune*Math.Sin(beat-.96);
            p.Tail+=.39*follow;p.TailBend+=.41*tune*Math.Sin(beat-1.54);
        }
        static void HappyHop(PuppetPose p,double t){
            // Both feet leave and touch the ground together. The near knee
            // bends later, leading the shoes through an asymmetric arc.
            double load=Beat(t,0,.211,.312);
            double arms=Gate(t,.144,.435,.653,.986);
            double air=ClothClamp((t-.312)/.445);
            double arc=4*air*(1-air);
            double kick=Beat(t,.33,.572,.757);
            double land=Beat(t,.757,.843,1.055);
            double spring=Beat(t,.854,1.015,1.195);
            double open=Gate(t,.235,.453,.659,.83);
            p.MoveBody(0,10.1*load-26.2*arc+8.2*land-1.66*spring);
            p.Tilt(-1.22*kick,1.33*load+1.3*land,-6.4*kick+2.83*land-1.16*spring);
            p.Pitch+=.75*load-.48*open+.66*land;
            p.LFoot+=new Vector(-3.26*arc,-26.2*arc-2.47*kick);
            p.RFoot+=new Vector(5.43*arc,-26.2*arc-10.37*kick);
            p.LShoe-=9.5*arc;p.RShoe+=29.4*kick;
            // Both hands tuck in first and rise towards the cheeks.
            for(int s=-1;s<=1;s+=2){
                double amount=Gate(t,0,.26,.811,1.19);
                p.Reach(s,p.Chest.X+s*(14.6-2.5*arms),
                    p.Chest.Y+14.5-20.1*arms-1.3*s*kick,amount,.74);
                if(s<0)p.LOut=.21*amount;else p.ROut=.21*amount;
            }
            p.Flare+=.68*Beat(t,.415,.761,1.06);
            p.Skirt+=3.7*kick;p.Sway+=6.62*Beat(t,.42,.763,1.027);
            p.Tuft+=12.4*load-19.7*kick+15.51*land-5.26*spring;
            p.Tail+=-.75*Beat(t,.192,.434,.678)+.81*Beat(t,.55,.831,1.119);
            p.TailBend+=-.77*open+.58*spring;
            p.Blush+=.68*open;p.Smile+=.74*open+.46*spring;
            p.Mouth+=.86*open;p.Brow+=.69*open;
            CloseEyes(p,Math.Max(load,land));
        }
        static void FollowFluke(PuppetPose p,double t){
            // Notice the fin first. Two flicks travel from the tail root to
            // the tip with diminishing amplitude as the gaze returns.
            double turn=Gate(t,.071,.327,.817,1.135);
            double look=Gate(t,0,.18,.835,1.068);
            double wag=Beat(t,.106,.31,.514)-.82*Beat(t,.31,.512,.731)
                +.64*Beat(t,.512,.726,.945)-.29*Beat(t,.726,.929,1.154);
            double end=Beat(t,.182,.394,.606)-.84*Beat(t,.394,.601,.808)
                +.68*Beat(t,.601,.811,1.021)-.32*Beat(t,.811,1.027,1.2);
            p.MoveBody(-3.44*turn+1.38*wag,.72*end);
            p.Tilt(-2.48*turn,1.6*turn,-8.14*turn+2.55*end);
            p.Yaw+=.36*turn;p.Turn+=.345*turn;
            p.Pitch+=.34*turn;p.GazeX+=.89*look;p.GazeY+=.76*look;
            // Bring the fin clear of the long curls without turning the
            // body side-on. Its tip follows the root by about 85 ms.
            p.TailTurn=-.89*turn;
            p.Tail+=1.18*wag+.13*turn;p.TailBend+=1.06*end-.49*turn;
            p.Skirt-=3.39*wag;p.Sway-=4.13*end;p.Tuft+=8.15*end;
            // Keep both arms low while glancing back. The leading hand
            // brushes the apron, the other follows the sway of the skirt.
            ArmArc(p,1,turn,.55+.037*end,-.56+.112*wag,0,.44);
            ArmArc(p,-1,turn,.48+.066*wag,.17-.107*end);
            p.Blush+=.57*turn;p.Smile+=.61*turn;
            p.Mouth+=.39*Beat(t,.461,.793,1.097);
        }
    }
}
