using System;
using System.Windows;

namespace Pulse {
    partial class Face {
        // Moving the window and picking up the pet use separate gestures.
        // Keep the actual contact point under the pointer when the pickup starts.
        PuppetPose pickedUp,putDown;
        double pickAt,dropAt,swingAt,swing,swingSpeed,verticalTrail,gripSide,gripHeight;
        internal bool Carried {get{return pickedUp!=null;}}
        internal bool Landing {get{return putDown!=null && Now>=dropAt && Now-dropAt<.69;}}
        internal void PickUpPet(Point? at){
            if(Carried || Island || PanelOpen)return;
            var source=EvaluatePose();
            Point local;
            if(!at.HasValue || !ActorPoint(at.Value,out local))local=new Point(0,-125);
            gripSide=Math.Tanh((local.X-source.Head.X)/22);
            gripHeight=Ramp(local.Y,-142,-42);
            ClearPat();motion=Motion.Idle;act="";blendSource=putDown=null;
            pickedUp=source;Sound(Cue.Lift);
            pickAt=swingAt=Now;swing=swingSpeed=verticalTrail=0;
            if(MotionStarted!=null)MotionStarted();
            Invalidate();
        }
        // A walking sprite can be a full stride off the stage centre. Move
        // that displacement into the window exactly once at pickup. Changing
        // the local grip by the same amount keeps both the head and feet fixed
        // on screen, even on a quick release before the first carried frame.
        internal double CenterHeldPet(){
            if(pickedUp==null || EdgeSheltered || pickedUp.X==0)return 0;
            double dx=pickedUp.X*PetBox.Width/SpriteSize;
            actorX-=dx;pickedUp.X=0;
            return MirroredPet?-dx:dx;
        }
        // Exact response of a damped spring over a time interval. No frame
        // counter or mouse polling rate enters the angular motion.
        void SwingTo(double clockTime){
            double dt=clockTime-swingAt;
            if(dt<=0)return;
            swingAt=clockTime;
            double a=Math.Exp(-5.2*dt),b=Math.Sin(9.1*dt),c=Math.Cos(9.1*dt);
            double old=swing,v=(swingSpeed+5.2*old)/9.1;
            swing=a*(swing*c+v*b);
            swingSpeed=a*9.1*(v*c-old*b)-5.2*swing;
            verticalTrail*=Math.Exp(-9.2*dt);
        }
        internal void TugPet(Vector shift){
            if(!Carried)return;
            SwingTo(Now);
            swingSpeed=Math.Max(-26,Math.Min(26,swingSpeed+shift.X*(MirroredPet?-.127:.127)));
            verticalTrail=Math.Max(-4.2,Math.Min(4.2,verticalTrail-.056*shift.Y));
        }
        internal void PutDownPet(){
            if(!Carried)return;
            double time=Now;
            putDown=HeldPose(time);
            dropAt=time;pickedUp=null;Sound(Cue.Settle);
            ScheduleIdle();Invalidate();
            if(MotionStarted!=null)MotionStarted();
        }
        static void LooseArm(PuppetPose p,int s,double upperAngle,double wristAngle,double spread){
            Vector upper=new Vector(s*Math.Sin(upperAngle),Math.Cos(upperAngle))*16.15;
            Vector fore=new Vector(s*Math.Sin(wristAngle),Math.Cos(wristAngle))*15.45;
            var hand=Shoulder(p,s)+upper+fore;
            if(s<0){p.LUpper=upper;p.Left=hand;p.LPalm=spread;p.LRaise=1;}
            else {p.RUpper=upper;p.Right=hand;p.RPalm=spread;p.RRaise=1;}
        }
        PuppetPose HeldPose(double time){
            SwingTo(time);
            var p=FrontIdle(time);
            double t=time-pickAt;
            double jolt=Beat(t,.015,.224,.55);
            double wave=Math.Sin(t*6.35-.22);
            double rock=Math.Tanh(swing)+.135*wave-.105*gripSide;
            double lift=12.4+4*jolt+1.15*Math.Sin(t*4.5)-verticalTrail;
            double sway=rock*(1-.5*gripHeight);
            double flutter=.34+.66*(1-Ramp(t,.62,1.62))+.35*Beat(t%4.9,3.38,3.79,4.73);
            double kick=Math.Sin(11*t+.57*Math.Sin(t*3.3))*flutter;
            p.X=pickedUp.X;
            p.MoveBody(-3.6*sway,-lift);
            p.Hip.X-=4.6*sway;p.Head.X+=3.1*sway;
            p.Head.Y-=.8+jolt;p.Roll+=6.4*sway-3.7*gripSide;
            p.Pitch-=.24+.13*jolt-.32*gripHeight;
            p.GazeX=.55*gripSide+.47*rock+.19*Math.Sin(t*3.9);
            p.GazeY=-.5+.93*gripHeight+.23*Math.Sin(4.2*t+.7);
            p.Blink=Beat(t%4.53,1.58,1.65,1.77)+Beat(t%4.53,1.86,1.93,2.04);
            p.Brow=1.12+.34*jolt;p.Smile=-.43;
            p.Mouth=.56+.34*jolt+.10*Math.Sin(7*t);p.Blush=.46+.26*jolt;
            p.Worried=1;p.Startled=Gate(t,.03,.16,.39,.69);
            p.Tuft+=-14.4*sway+17*jolt+5*Math.Sin(6.35*t-1.2);
            p.Sway+=6*sway+3.1*Math.Sin(6.35*t-1.1);
            p.Skirt+=1.27*sway;p.Flare+=.11*flutter;
            p.Tail+=.47*Math.Sin(6*t-.53)+.13*kick;
            p.TailBend+=.44*Math.Sin(6*t-1.5);
            for(int s=-1;s<=1;s+=2){
                double flap=flutter*Math.Sin(9.18*t+s*.81);
                LooseArm(p,s,.58+.19*flutter+.43*jolt+.23*flap-.17*s*sway,
                    .68+.49*flutter+.76*jolt+.46*flap-.23*s*sway,.55+.24*flutter+.17*flap);
                var foot=new Point(s*(11.3+1.4*wave)-13.7*sway,
                    -lift-1.45-7.6*Math.Max(0,s*kick));
                double angle=s*(10+8*Math.Max(0,s*kick))+9*sway;
                if(s<0){p.LFoot=foot;p.LShoe=angle;}
                else {p.RFoot=foot;p.RShoe=angle;}
            }
            double k=Ramp(t,0,.215+.16*pickedUp.Sit);
            BlendDeparture(p,pickedUp,k);
            return p;
        }
        PuppetPose LandPose(PuppetPose p,double time){
            double t=time-dropAt;
            double k=Ramp(t,0,.204);
            double bend=Beat(t,.128,.254,.427),bounce=Beat(t,.32,.441,.652);
            double strength=putDown.Worried;
            var rest=p.Copy();
            BlendDeparture(p,putDown,Ramp(t,.025,.56));
            p.Hip=putDown.Hip+(rest.Hip-putDown.Hip)*k;
            p.X=putDown.X*(1-Ramp(t,0,.31));
            p.LFoot=putDown.LFoot+(rest.LFoot-putDown.LFoot)*k;
            p.RFoot=putDown.RFoot+(rest.RFoot-putDown.RFoot)*k;
            p.LShoe=putDown.LShoe*(1-k);p.RShoe=putDown.RShoe*(1-k);
            double down=k-Ramp(t,.025,.56);
            double shift=(rest.Chest.Y-putDown.Chest.Y)*down;
            var v=new Vector(0,shift);
            p.Chest+=v;p.Head+=v;p.Left+=v;p.Right+=v;
            p.MoveBody(0,strength*(5.1*bend-1.27*bounce));
            p.Pitch+=strength*(.29*bend-.11*bounce);
            p.Tuft+=strength*(-14*bend+7.9*bounce);
            p.Sway+=strength*3.1*bounce;
            p.Blink=Math.Max(p.Blink,strength*Gate(t,.104,.189,.271,.388));
            return p;
        }
        void DrawWorry(PuppetPose p){
            if(p.Worried<=.001)return;
            var head=Skull(p);
            double phase=(Now-pickAt+.13)%2.86;
            double a=p.Worried*Gate(phase,.29,.51,1.22,1.56);
            if(a<.002)return;
            At(head.X-33-1.48*Math.Sin(4*phase),head.Y-7+14*Ramp(phase,.4,1.56),a,13);
            Fill("M0,-7 C-.6,-2.8 -5,1.2 -4.2,4 Q-3.6,7.2 .15,7 C5.4,6.8 5.3,2.1 3.2,-1 Q1,-4 0,-7Z",
                "8CD4EB","293C61",1.27);
            Shape("M-2,2 Q-3,4 -1,4.9","F0FFFF",1.48);
            g.Pop();
        }
    }
}
