using System;
using System.Windows;

namespace Pulse {
    partial class Face {
        // All poses use the floor as a common datum. Curves specify actions,
        // secondary motion follows with a separate, slightly later envelope.
        static double Ramp(double t,double a,double b){return Ease((t-a)/(b-a));}
        static double Gate(double t,double a,double b,double c,double d){
            return Ramp(t,a,b)*(1-Ramp(t,c,d));
        }
        static double Beat(double t,double a,double b,double c){return Gate(t,a,b,b,c);}
        static void CloseEyes(PuppetPose p,double amount){p.Blink=Math.Max(p.Blink,amount);}
        // Rotate about the base of the skull. On a turn the face moves
        // forward inside the hair while the jaw stays above the collar.
        static Point Skull(PuppetPose p){
            double a=p.Roll*Math.PI/180;
            double offset=p.FrontRest?3.65*(p.Turn-.88*p.Profile):3.65*p.Turn-2.85*p.Profile;
            return p.Head+new Vector(26*Math.Sin(a)+offset-7.4*p.Yaw,
                26*(1-Math.Cos(a))-2.3-2.3*p.Pitch);
        }
        static Point MouthJoint(PuppetPose p){
            var m=FaceMouth(p);
            double a=p.Roll*Math.PI/180;
            return Skull(p)+new Vector(m.X*Math.Cos(a)-m.Y*Math.Sin(a),m.X*Math.Sin(a)+m.Y*Math.Cos(a));
        }

        // Sleep is open-ended. The inhale lifts the head from the folded
        // hands, not the hips. A tap can reverse any stage of the descent.
        static void Slumber(PuppetPose p,double t,bool rising,double stretch){
            double sit=rising?1-Ramp(t,.31,.953):Ramp(t,.55,1.42);
            double nest=rising?1-Ramp(t,.098,.65):Ramp(t,1.04,2.16);
            double eyes=rising?1-Ramp(t,.038,.23):Math.Max(Beat(t,.065,.294,.596),Ramp(t,.68,1.502));
            double yawn=rising?0:Beat(t,.048,.526,1.126);
            double breathe=nest*(Math.Sin(t*2.31)+.18*Math.Sin(t*4.62-.53));
            double nod=rising?0:Beat(t,.63,1.082,1.48);
            double shock=rising?stretch*Beat(t,.015,.179,.53):0;
            double reach=rising?stretch*Gate(t,.073,.367,.736,1.274):0;
            double rub=rising?stretch*Beat(t,.61,.832,1.08):0;
            double settle=rising?Beat(t,.973,1.186,1.455):0;
            p.Sit=sit;
            p.MoveBody(-2.31*nest,35.68*sit-3.32*reach+1.46*settle);
            p.Tilt(-2.62*nest+.78*reach,2.96*nest+.78*breathe+1.27*nod-4.6*shock,
                -14.8*nest-1.78*breathe-5.34*nod+6.33*reach-1.4*settle+6.6*shock);
            p.Pitch+=.63*nest+.42*nod-.46*yawn-.26*reach+.15*settle;
            p.Yaw-=.09*nest;
            p.GazeY+=.55*nod-.5*reach;
            p.LFoot+=new Vector(-9.93*sit,-1.42*sit-3.3*nod);
            p.RFoot+=new Vector(8.32*sit,-1.31*sit);
            p.LShoe-=27*sit;p.RShoe+=24*sit;
            p.Sway+=5.46*nest-3.49*reach;
            p.Tuft+=-11.4*nest+2.31*breathe+9.7*nod-6.66*reach+5.23*settle;
            p.Tail-=.51*sit-.081*breathe+.15*nod;p.TailBend-=.47*nest-.16*breathe;
            p.Reach(-1,p.Chest.X-6,p.Chest.Y-4,yawn,.81);
            p.Reach(-1,p.Chest.X-10,p.Chest.Y+12,sit,.74);
            p.Reach(1,p.Chest.X+11,p.Chest.Y+12,sit,.7);
            p.Reach(-1,p.Chest.X-12,p.Chest.Y-.8+.48*breathe,nest,.69);
            p.Reach(1,p.Chest.X-3.2,p.Chest.Y+4+.48*breathe,nest,.64);
            for(int side=-1;side<=1;side+=2)
                p.Reach(side,p.Chest.X+side*12,p.Chest.Y-4+2*side,reach,.73);
            p.Reach(-1,p.Chest.X-14+2*Math.Sin(t*27),p.Chest.Y-18,rub,.8);
            p.Smile+=.23*nest+.23*reach-.47*shock;p.Mouth=.73*yawn+.082*nest*(1+.53*breathe)+.85*shock;
            p.Blush=.35*nest+.32*yawn+.47*rub;p.Brow+=.44*rub+.98*shock;
            p.Tuft+=18*shock;p.Startled=shock;
            if(rising)p.Blink*=1-reach;
            CloseEyes(p,Math.Max(eyes,rub*.89));
            p.Zzz=rising?1-Ramp(t,0,.174):Ramp(t,1.74,2.384);
        }

        static void Greet(PuppetPose p,double t){
            // Start and finish on the running breath. Lead with the elbow,
            // let the wrist trail it, and make the second arc a little smaller.
            double notice=Gate(t,0,.17,.89,1.12),lean=Gate(t,.06,.35,.78,1.10);
            double dip=Beat(t,0,.107,.24)+.57*Beat(t,.84,1.014,1.135);
            double swing=Gate(t,.20,.35,.79,.959);
            double phase=(t-.353)*Math.PI/.158;
            double arc=swing*Math.Cos(phase)*(1-.27*Ramp(t,.49,.81));
            p.MoveBody(-1.17*lean,.94*dip-.77*lean);
            p.Tilt(-.82*lean,.32*dip,-5.3*lean-.84*arc+1.2*dip);
            p.GazeX*=1-notice;p.GazeY-=.12*notice;
            p.Pitch+=.12*dip-.08*lean;p.Brow+=.34*notice;
            p.Smile+=.74*notice;p.Blush+=.65*lean;
            p.Mouth=.52*Gate(t,.114,.31,.73,1.012)*(1-.19*Beat(t,.41,.54,.68));
            p.Blink*=1-notice;
            p.Wink=Gate(t,.35,.457,.60,.742);

            Point shoulder=Shoulder(p,1);
            Vector lower=p.Right-shoulder-p.RUpper;
            double lift=Gate(t,.042,.325,.795,1.104);
            double fold=Gate(t,.093,.36,.81,1.08);
            double upperAngle=Math.Atan2(p.RUpper.X,p.RUpper.Y);
            double lowerAngle=Math.Atan2(lower.X,lower.Y);
            upperAngle+=(1.64-upperAngle)*lift+.049*arc;
            lowerAngle+=(2.81-lowerAngle)*fold+.26*arc;
            p.RUpper=new Vector(Math.Sin(upperAngle),Math.Cos(upperAngle))*p.RUpper.Length;
            p.Right=shoulder+p.RUpper+new Vector(Math.Sin(lowerAngle),Math.Cos(lowerAngle))*lower.Length;
            p.WaveLift=lift;
            p.WaveOpen=Gate(t,.141,.335,.833,1.047);
            p.WristFlex=-10*fold-11*swing*Math.Cos(phase-.52)+6*Beat(t,.1,.23,.34);
            p.Sway+=3.7*Gate(t,.12,.43,.82,1.135);
            p.Skirt+=1.09*lean-.47*dip;
            p.Tuft-=8.7*Beat(t,.13,.42,.78)-3.2*Beat(t,.76,.968,1.132);
            p.Tail+=.39*Gate(t,.115,.462,.74,1.125);
            p.TailBend+=.47*Beat(t,.28,.596,1.12)-.16*Beat(t,.7,.952,1.13);
        }
        void Gesture(PuppetPose p,string action,double t){
            switch(action){
                case "nap":case "sleep":Slumber(p,t/Whale.DozeScale,false,0);break;
                case "wake":Slumber(p,t/Whale.RiseScale,true,wakeStretch);break;
                case "wave":Greet(p,t*.5);break;
                case "walk":Stroll(p,t*3.22/Whale.Duration(action),walkSign);break;
                case "jump":HappyHop(p,t*1.195/Whale.Duration(action));break;
                case "hum":LittleMelody(p,t);break;
                case "stretch":MorningReach(p,t/3);break;
                case "tail-sway":FollowFluke(p,t/2.4);break;
                case "meal-break":SnackTime(p,t);break;
                case "dictionary":LeafThrough(p,t);break;
                case "think":Emote(p,action,t);break;
            }
        }
    }
}
