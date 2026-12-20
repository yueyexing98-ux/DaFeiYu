using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        internal const double StrollDistance=64;
        int walkSign=1,nextWalkSign=1;
        // Each contact is in seconds on the original 5.6 s stroll timeline.
        static readonly double[] OutSteps={.084,.462,.761,1.043,1.405};
        static readonly double[] HomeSteps={1.783,2.119,2.404,2.680,3.056};

        // Travel in world coordinates. The two end poses are exactly the
        // front stance. Alternate contacts remain fixed until the next lift.
        static double LandingAt(int k,double distance,int count){
            if(k<0)return -Stance;
            if(k>=count)return distance+Stance;
            return Stance+(distance-2*Stance)*k/(count-1);
        }
        static double Advance(double phase,double distance,int count){
            int n=Math.Min(count-1,(int)phase);
            double f=phase-n,pace=(distance-2*Stance)/(count-1);
            double planted=LandingAt(n,distance,count);
            double start=(LandingAt(n-1,distance,count)+planted)*.5;
            double finish=(planted+LandingAt(n+1,distance,count))*.5;
            // Continuous velocity between footfalls and zero at both ends.
            return start+(finish-start)*Ease(f)+pace*f*(1-f)*
                ((n==0?0:1-f)-(n==count-1?0:f));
        }
        static double StrollFacing(double t){
            return Gate(t,.074,.409,1.255,1.945)*2-Gate(t,.074,.409,2.755,3.104);
        }
        static void Stroll(PuppetPose p,double t,int direction){
            bool back=t>=1.60;
            int dir=back?-direction:direction;
            double[] strikes=back?HomeSteps:OutSteps;
            int step=0;
            while(step<3 && t>=strikes[step+1])step++;
            double phase=step+ClothClamp((t-strikes[step])/(strikes[step+1]-strikes[step]));
            // The eyes pick out the return path first. The head crosses front
            // just once and the shoulders follow, without pausing for a pose.
            double look=direction*(Gate(t,0,.13,1.12,1.615)-Gate(t,1.12,1.615,2.626,2.906));
            double facing=direction*StrollFacing(t);
            double profile=direction*(2*Gate(t,.023,.346,1.176,1.89)-Gate(t,.023,.346,2.668,3.036));
            double tail=direction*(2*Gate(t,.13,.505,1.33,2.056)-Gate(t,.13,.505,2.902,3.22));
            double ready=Beat(t,0,.133,.33)+Beat(t,1.571,1.756,1.984);
            double settle=Beat(t,1.267,1.442,1.60)+Beat(t,2.89,3.058,3.22);
            double pivot=Gate(t,1.154,1.436,1.565,1.882);
            double path=StrollDistance*Travel((t-strikes[0])/(strikes[4]-strikes[0]));
            p.GazeX+=(.85*look-p.GazeX)*Gate(t,0,.126,2.89,3.17);
            p.GazeY+=.25*Beat(t,0,.2,.506)+.24*pivot;
            p.Brow+=.1*Beat(t,.33,.74,1.12);
            WalkingCycle(p,phase,dir,StrollDistance,4,path,facing,profile,tail,0);
            if(back)p.X+=direction*StrollDistance;
            p.MoveBody(1.22*direction*pivot,1.91*ready+1.34*settle);
            p.Tilt(-.72*direction*pivot,.48*pivot,
                direction*(1.26*Beat(t,1.219,1.495,1.785)-1.94*ready+1.12*settle));
            p.Pitch+=.18*ready+.126*settle+.084*pivot;
            double sweep=direction*(Beat(t,1.325,1.663,1.964)-.61*Beat(t,2.78,3.025,3.22));
            p.Skirt-=1.8*sweep;
            p.Sway-=2.2*sweep;
            p.Tuft+=-6.4*pivot+6.7*sweep+4.6*ready;
            p.Tail+=.38*sweep;
            p.TailBend+=-.42*pivot+.24*sweep;
        }

        // One gait for walks, doors, the stern and the connecting rooms.
        // Head, bodice and trailing hair turn at distinct times. The camera
        // and shadows use the support height, never a change in actor scale.
        internal static double WalkingCycle(PuppetPose p,double phase,int dir,double distance,
                                           int count,double center,double facing,double profile,
                                           double tail,double stair){
            int step=Math.Min(count-1,(int)phase);
            double f=phase-step;
            int free=(step%2==0?-1:1)*dir;
            double back=LandingAt(step-1,distance,count),front=LandingAt(step+1,distance,count);
            double x=back+(front-back)*Ramp(f,.078,.941);
            double lift=Beat(f,.018,.438,.975);
            double height=step==count-1?6.7:step==0?8.6:step%2==0?9.65:8.1;
            double toe=dir*(13*Beat(f,.026,.299,.56)-10.5*Beat(f,.47,.723,.956));
            double depth=2.35*Gate(phase,1.08,1.91,count-.92,count-.09);
            // The front foot meets the sill while the rear foot is still on
            // deck. Raise the hips between these contacts, never before them.
            double sill=stair*Ramp(phase,count-1.48,count-.23);
            for(int s=-1;s<=1;s+=2){
                bool moving=s==free;
                // On an even-length walk -dir swings first and again on
                // the penultimate step. Never move the planted foot up.
                double ground=stair*(s==-dir?Ramp(phase,count-1.72,count-1.06):Ramp(phase,count-.88,count-.16));
                var sole=new Point(dir*((moving?x:LandingAt(step,distance,count))-center),
                    sill-ground-(moving?height*lift:0)-(s==dir?depth:0));
                if(s<0){p.LFoot=sole;p.LShoe=moving?toe:0;}
                else {p.RFoot=sole;p.RShoe=moving?toe:0;}
            }
            p.X=dir*center;
            double arms=Gate(phase,0,.895,count-.954,count);
            double beat=Math.PI*phase;
            double swing=-Math.Cos(beat-.14)*arms;
            double pass=Beat(f,.091,.569,1),sink=Beat(f,0,.103,.31);
            double bounce=3.18*pass-.79*sink;
            double gait=Math.Abs(facing);
            p.Profile=p.StrideLook=profile;
            p.Yaw=PuppetPose.SideYaw*profile;
            p.Pitch+=.23*Math.Abs(profile);
            p.GazeX+=.72*Math.Abs(profile)*(.54*profile-p.GazeX);
            p.Walking=gait;
            p.Turn=.88*facing-.056*dir*swing*gait;
            p.MoveBody(-.81*free*pass,-bounce);
            p.Tilt(1.89*facing+.46*dir*swing,.46*pass,1.44*dir*swing);
            p.Pitch-=.092*pass;
            p.Head.Y+=.66*pass-.45*lift-.6*sink;
            for(int s=-1;s<=1;s+=2)StrollArm(p,s,beat,arms);
            p.LFree=p.RFree=1-gait;
            double follow=arms*Math.Cos(beat-.8);
            p.Skirt-=3.62*facing+2.44*dir*follow;
            p.Flare+=.104*lift;
            p.Sway-=5.45*tail+2.66*dir*follow;
            p.Tuft+=9.1*dir*follow;
            p.TailTurn=tail;
            p.Tail+=.232*arms*Math.Cos(beat-.87);
            p.TailBend+=.41*arms*Math.Cos(beat-1.62);
            return sill;
        }
        static void StrollArm(PuppetPose p,int s,double beat,double swing){
            Vector upper=s<0?p.LUpper:p.RUpper;
            Vector fore=p.Wrist(s)-p.Chest-new Vector(s*ShoulderOffset,0)-upper;
            // Swing opposite the advancing foot. The loose wrist follows
            // the shoulder, preserving both link lengths throughout the turn.
            // At the pivot the next foot may already be leading while the
            // chest still faces the old direction.
            bool near=s*p.Turn<0;
            double a=Math.Atan2(s*upper.X,upper.Y),b=Math.Atan2(s*fore.X,fore.Y);
            a+=((near?.374:.33)-.227*swing*Math.Cos(beat+.058)-a)*p.Walking;
            b+=((near?.032:.452)-.176*swing*Math.Cos(beat-.417)-b)*p.Walking;
            upper=new Vector(s*Math.Sin(a),Math.Cos(a))*upper.Length;
            fore=new Vector(s*Math.Sin(b),Math.Cos(b))*fore.Length;
            Point wrist=Shoulder(p,s)+upper+fore;
            if(s<0){p.LUpper=upper;p.Left=wrist;}
            else {p.RUpper=upper;p.Right=wrist;}
        }

        static DrawingGroup sideHand;
        void StrollHand(double side){
            if(side>=1){
                if(sideHand==null)sideHand=Cel(()=>CurledHand(1));
                g.DrawDrawing(sideHand);
            }else CurledHand(side);
        }
        // A loose fist viewed from the little-finger side. Keep the thumb
        // behind the palm and close the knuckles as the sleeve turns.
        void CurledHand(double side){
            Func<double,double,double,double,Point> f=(x,y,u,v)=>
                new Point(x+(u-x)*side,y+(v-y)*side);
            var palm=new StreamGeometry();
            using(var c=palm.Open()){
                c.BeginFigure(f(-4.05,-4.4,-5.53,-4.35),true,true);
                c.BezierTo(f(-1.8,-5.25,-4.6,-6.6),f(2.68,-5.12,4.49,-6.5),f(3.96,-3.71,5.41,-4.21),true,true);
                c.BezierTo(f(4.61,-2.48,7.34,-2.35),f(4.84,-.32,7.66,1.64),f(4.46,1.3,6.05,4.18),true,true);
                c.QuadraticBezierTo(f(4.23,2.47,5.42,5.38),f(3.22,2.66,4.01,6.02),true,true);
                c.QuadraticBezierTo(f(2.76,4.06,2.45,6.84),f(1.21,3.94,1.59,6.92),true,true);
                c.QuadraticBezierTo(f(.03,5.19,-.22,7.22),f(-1.35,4.32,-1.95,6.85),true,true);
                c.BezierTo(f(-2.94,4.61,-4.63,6.43),f(-3.83,3.45,-6.95,4.29),f(-4.07,1.91,-6.98,1.02),true,true);
                c.QuadraticBezierTo(f(-4.65,-1.14,-7.06,-2.61),f(-4.05,-4.4,-5.53,-4.35),true,true);
            }
            g.DrawGeometry(Grad("F2B6A7","FFE9DB",.38,1),null,palm);
            g.PushClip(palm);
            Pin(0,0,1+.61*side,1+.50*side);
            g.PushOpacity(side);
            Fill("M-3.95,-1.12 Q-.36,-4.5 3.98,-1.9 Q4.45,.82 3.54,2.47 C1.88,4.19 -.89,4.01 -2.8,2.85 Q-4.06,1.7 -3.95,-1.12Z","FFF0E0");
            Fill("M-3.84,1.92 Q-.6,5.53 3.53,2.25 Q.04,7.48 -3.84,1.92Z","F4B5A3");
            g.Pop();
            if(side<1){
                g.PushOpacity(1-side);
                RestKnuckles();
                g.Pop();
            }
            g.Pop();g.Pop();
            g.DrawGeometry(null,Stroke(B("56323F"),.94+.115*side),palm);
        }
    }
}
