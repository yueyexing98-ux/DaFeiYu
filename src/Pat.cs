using System;
using System.Windows;

namespace Pulse {
    partial class Face {
        // Touch is layered over the current activity. Only the escape pauses
        // its clock, so a page turn cannot complete unseen during the run.
        double GestureAge {
            get{
                double t=Age+(!deckTap && Darting?Math.Max(0,DashTime-PatAge):0);
                return Reading && t>=ReadEnd?ReadStart+(t-ReadEnd)%ReadSpan:t;
            }
        }
        static void TouchTilt(PuppetPose p,double dx,double dy,double roll){
            p.Tilt(dx,dy,roll);
            if(p.Book>0)p.BookCenter+=new Vector(dx,dy);
        }
        static void GatherHands(PuppetPose p,double amount,double width,double height,double angle){
            if(amount<=0)return;
            for(int s=-1;s<=1;s+=2)
                p.Reach(s,p.Chest.X+s*width,p.Chest.Y+height+s*angle,amount,.74,.09);
        }
        static void Bashful(PuppetPose p,double t,int side,bool again,bool busy){
            double turn=Gate(t,.055,.46,1.24,2.09);
            double dip=Beat(t,0,.26,.72)+.52*Beat(t,.79,1.10,1.6);
            double peek=Gate(t,.94,1.29,1.6,2.1);
            double warmth=Gate(t,.04,.42,1.48,ShyTime);
            double lean=side*turn*(again?1.18:1),weight=busy?.52:1;
            TouchTilt(p,-1.63*lean*weight,weight*(1.82*dip-.74*turn),-8.6*lean*weight+side*2.3*peek);
            p.Yaw-=.19*lean;p.Pitch+=.41*turn+.18*dip-.2*peek;
            p.GazeX+=(-.91*side-p.GazeX)*turn+side*1.3*peek;
            p.GazeY+=(.75-p.GazeY)*turn-.87*peek;
            p.Smile+=(.91-p.Smile)*turn;p.Blush+=(1.29-p.Blush)*warmth;
            p.Mouth+=(.2*Beat(t,.11,.46,.81)-p.Mouth)*turn;
            p.Brow+=.38*turn;
            CloseEyes(p,Gate(t,.03,.2,again?1.02:.80,again?1.31:1.06));
            p.Tuft+=side*(13.3*Beat(t,.08,.39,.87)-5.6*Beat(t,.9,1.24,1.72));
            p.Sway+=4.28*lean;p.Tail+=.31*turn;p.TailBend+=turn*.44*Math.Sin(t*5.8);
            if(!busy)GatherHands(p,Gate(t,.06,.5,1.27,2.06),again?10.9:7.2,
                (again?-3.1:.14)+1.31*dip,.83*side);
        }
        static void Giggle(PuppetPose p,double t,int side,bool again,bool busy){
            double chuckle=Gate(t,.02,.29,1.25,1.9);
            double a=Beat(t,.065,.29,.53),b=Beat(t,.45,.664,.88);
            double c=Beat(t,.84,1.054,1.32),d=Beat(t,1.21,1.45,1.76);
            double beat=a+.9*b+.74*c+.44*d;
            double sway=side*(a-b+.76*c-.49*d);
            double recoil=Gate(t,.01,.17,.39,1.4);
            double weight=(busy?.54:1)*(again?1.14:1);
            TouchTilt(p,weight*(-1.94*side*recoil+1.38*sway),weight*(2.33*chuckle-3.21*beat),
                weight*(-6.2*side*recoil+4.76*sway));
            p.Pitch+=.28*chuckle-.44*beat;
            p.Yaw-=.1*side*recoil;p.Tuft+=side*(9.3*beat-3.7*chuckle);
            p.Sway+=3.12*sway;p.Tail+=.34*beat;p.TailBend+=.46*sway;
            p.Blush+=(.94-p.Blush)*chuckle;
            p.Smile+=(1.09-p.Smile)*chuckle;p.Brow+=.35*chuckle;
            p.Mouth+=(.38+.63*beat-p.Mouth)*chuckle;
            CloseEyes(p,Gate(t,.045,.19,1.32,1.69));
            if(!busy)GatherHands(p,Gate(t,.01,.32,1.36,TickleTime),7.22+1.36*beat,12-2.6*beat,1.28*sway);
        }
        static void Annoyed(PuppetPose p,double t,int side,bool busy){
            double frown=Gate(t,.06,.32,1.92,2.61);
            double pout=Gate(t,.18,.47,1.71,2.5);
            double turn=side*Gate(t,.26,.65,1.57,2.46);
            double stomp=Beat(t,.11,.35,.5),land=Beat(t,.46,.56,.8);
            double huff=Beat(t,.82,1.1,1.39)+.54*Beat(t,1.34,1.54,1.78);
            double weight=busy?.57:1;
            TouchTilt(p,weight*(turn-1.58*side*stomp),weight*(2.18*land-1.64*huff-1.14*stomp),
                weight*(-6.67*turn+2.58*side*land));
            p.Pitch+=.14*land-.29*pout;p.Yaw-=.27*turn;
            p.GazeX+=(.82*side-p.GazeX)*frown;p.GazeY+=(-.32-p.GazeY)*frown;
            p.Smile+=(-.97-p.Smile)*frown;p.Mouth+=(.26*huff-p.Mouth)*frown;
            p.Scowl=frown;p.Brow+=(-1.05-p.Brow)*frown;p.Puff+=.42*pout;
            p.Blush+=(.78-p.Blush)*frown;
            CloseEyes(p,Math.Max(Beat(t,.008,.112,.26),Gate(t,1.14,1.31,1.65,1.86)));
            p.Tail-=.32*pout-.48*land;p.TailBend+=.42*huff;
            p.Sway-=4.03*turn;p.Tuft+=side*(8.1*pout-16.5*land);
            if(busy)return;
            GatherHands(p,Gate(t,.08,.42,1.87,HuffTime),16.11,14.17-1.69*huff,.78*side);
            if(side<0){p.LFoot.Y-=6.1*stomp;p.LShoe-=6.8*stomp;}
            else {p.RFoot.Y-=6.1*stomp;p.RShoe+=6.8*stomp;}
        }

        // Both trips use the same plantar contacts as a stroll. The outward
        // steps are brisk, followed by a pause and a slower return.
        PuppetPose RunAndPeek(PuppetPose basePose,bool deck){
            double t=PatAge;
            double start=deck?0:patFrom.X;
            double finish=-patSide*(deck?64:76);
            double distance=Math.Abs(finish-start);
            int outward=Math.Sign(finish-start);
            bool back=t>=2.21;
            int dir=back?-outward:outward;
            int count=distance>100?6:4;
            double phase=(t-(back?2.68:.395))*count/(back?1.53:1.052);
            double turn=back?Gate(t,2.445,2.91,3.96,4.45):Gate(t,.21,.62,1.28,1.64);
            double head=back?Gate(t,2.36,2.83,3.91,4.39):Gate(t,.15,.535,1.22,1.58);
            double tail=back?Gate(t,2.54,3.01,4.04,4.54):Gate(t,.28,.71,1.37,1.75);
            var p=FrontIdle(Now);
            PassageStride(p,phase,dir,distance,count,turn,head,tail,0);
            p.X+=back?finish:start;
            double dash=Gate(t,.34,.59,1.3,1.55);
            double gasp=Beat(t,.025,.22,.53),plant=Beat(t,1.25,1.5,1.87);
            double look=Gate(t,1.32,1.83,2.28,2.72);
            double shy=Gate(t,.02,.31,2.32,4.49);
            p.Tilt(outward*(2.8*dash-1.23*look),1.6*plant-.7*gasp,
                outward*(4.5*dash-8.5*look+1.75*plant));
            p.GazeX+=(-.99*outward-p.GazeX)*look;
            p.Pitch+=.22*look+.22*plant;
            p.Smile+=(.65-p.Smile)*shy;p.Blush+=1.23*shy;p.Mouth+=.72*gasp;
            p.Startled=.79*gasp;p.Tuft+=outward*(11*plant-6*dash);
            p.TailBend+=.53*look;p.Sway-=3.3*outward*dash;
            CloseEyes(p,Math.Max(Gate(t,.51,.73,1.16,1.41),Beat(t,1.91,2.04,2.19)));
            GatherHands(p,Gate(t,1.64,1.96,2.1,2.44),9.1,-1.6,outward);
            if(deck){
                var source=t<.32 && patFrom.RodHold>.99?patFrom:basePose;
                BlendRod(p,source,1-Gate(t,0,.32,4.39,DashTime));
            }
            else if(t<.33)BlendDeparture(p,patFrom,Ramp(t,0,.33));
            else if(t>4.35)BlendDeparture(p,basePose,Ramp(t,DashTime,4.35));
            return p;
        }
        // If a full run would leave her away from the line at the first
        // tug, keep the rod and take two short steps inboard. Each foot
        // travels only while lifted. Don't start a step we cannot finish.
        double TimeToBiteMotion {get{return cast==Cast.Wait && Fishing?
            (book.Next-FishingUtc)/(double)TimeSpan.TicksPerSecond-BiteLead:double.PositiveInfinity;}}
        double DeckPatWeight {get{return Ramp(TimeToBiteMotion,0,.36);}}
        void ScootWithPole(PuppetPose p,double t){
            Bashful(p,t,1,true,true);
            double gasp=Beat(t,.016,.203,.44);
            p.Startled+=.84*gasp;p.Mouth+=.50*gasp;p.Blink*=1-gasp;
            p.GazeX+=(.9-p.GazeX)*Gate(t,.78,1.18,1.67,2.08);
            if(retreatWindow<1.96)return;
            double l=Gate(t,.117,.424,1.24,1.547);
            double r=Gate(t,.424,.731,.933,1.24);
            double lf=4*l*(1-l),rf=4*r*(1-r);
            const double step=15.3;
            p.X=-step*(l+r)*.5;
            p.LFoot.X-=step*l+p.X;p.RFoot.X-=step*r+p.X;
            p.LFoot.Y-=4.2*lf;p.RFoot.Y-=4.1*rf;
            p.LShoe-=3.1*lf;p.RShoe+=3.1*rf;
            p.MoveBody(.58*(lf-rf),-1.47*(lf+rf));
            p.TailBend+=.45*(lf-rf);
        }
        PuppetPose Respond(PuppetPose p,bool deck){
            if(!(deck?DeckTouch:HomeTouch))return p;
            if(Darting && !ShortRetreat)return RunAndPeek(p,deck);
            double weight=deck?DeckPatWeight:1;
            var fishingPose=weight<1?p.Copy():null;
            bool busy=deck || InMotion || patBusy;
            double age=PatAge;
            if(ShortRetreat)ScootWithPole(p,age);
            else if(taps>=3)Annoyed(p,age,patSide,busy);
            else if(headTap)Bashful(p,age,patSide,taps==2,busy);
            else Giggle(p,age,patSide,taps==2,busy);
            if(age<.176 && patFrom!=null && (!busy || deck || taps>1)){
                if(deck)BlendRod(p,patFrom,1-Ramp(age,0,.176));
                else if(patFrom.Walking>0 || InMotion)BlendDeparture(p,patFrom,Ramp(age,0,.176));
                else p.Blend(patFrom,Ramp(age,0,.176));
            }
            if(fishingPose!=null)p.Blend(fishingPose,weight);
            return p;
        }
    }
}
