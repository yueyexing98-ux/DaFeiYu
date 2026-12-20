using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // Coordinates are the plate's local coordinates. The same origins
        // are used by the light passes during a pan and by the hit tests.
        sealed class Lamp {
            internal readonly int tier,bay;
            internal readonly double x,y,k,lean;
            internal Lamp(int h,int i,double a,double b,double size,double tilt=0){
                tier=h;bay=i;x=a;y=b;k=size;lean=tilt;
            }
        }
        static readonly Lamp[] lamps={
            new Lamp(2,0,229,82,1),new Lamp(3,1,61,55,1),
            new Lamp(4,0,312.5,63.4,1.055,-3),new Lamp(4,2,12.4,63.4,1.055,3),
            new Lamp(4,2,69.3,51.6,1.035,3),new Lamp(4,2,255.8,51.6,1.035,-3)
        };
        // A clear bit means on, which matches the illuminated original plates.
        internal int LightsOff;
        readonly double[] flipped=new double[lamps.Length],initialLight=new double[lamps.Length];
        int flipping;
        bool Lit(int i){return (LightsOff & 1<<i)==0;}
        double LampPower(int i){
            double target=Lit(i)?1:0;
            if((flipping & 1<<i)==0)return target;
            double amount=Ramp(Now-flipped[i],0,.31);
            return initialLight[i]+(target-initialLight[i])*amount;
        }
        int LampAt(Point p){
            for(int i=0;i<lamps.Length;i++){
                var l=lamps[i];
                double x=l.x+l.bay*RoomWidth-RoomCamera(CabinIndex);
                if(l.tier==ViewTier && x>=0 && x<=RoomWidth &&
                   Math.Abs(p.X-x)<=17.7*l.k && Math.Abs(p.Y-l.y)<=18*l.k)return i;
            }
            return -1;
        }
        bool MusicRoom {get{return InCabin && ViewTier==4 && CabinIndex==1;}}
        // Frame the complete keyboard between the wall and the character.
        const double PianoOffset=18;
        double RoomStand {get{return MusicRoom?92:0;}}
        double RoomCamera(int bay){return bay*RoomWidth+(ViewTier==4 && bay==1?PianoOffset:0);}
        bool CouchRoom {get{return InCabin && ViewTier>=3 && CabinIndex==0;}}
        Rect Couch {
            get{return ViewTier==3?new Rect(31,95,213,98):new Rect(45,98,217,96);}
        }
        bool OnCushion(Point p){
            var r=Couch;if(!r.Contains(p))return false;
            double inset=30*(1-Ramp(p.Y,113,150));
            return p.X>r.Left+inset && p.X<r.Right-inset;
        }
        bool PianoAt(Point p){
            if(!MusicRoom)return false;
            double slot;bool black;
            return PianoKey(p,out slot,out black)>=0;
        }
        string FurnitureHit(){
            if(SternOnly || Corner.Contains(Hover))return "";
            string what=LampAt(Hover)>=0?"lamp":CouchRoom && OnCushion(Hover)?"sofa":PianoAt(Hover)?"piano":"";
            if(what=="")return "";
            Point local;return ActorPoint(Hover,out local)?"":what;
        }
        bool FurnitureAction(string key){
            if(!InCabin)return false;
            if(key=="lamp"){
                int id=LampAt(Hover);
                if(id>=0){
                    initialLight[id]=LampPower(id);flipped[id]=Now;flipping|=1<<id;
                    LightsOff^=1<<id;Sound(Cue.Lamp,Lit(id)?1:0);AnimateFitting(.34);
                }
                return true;
            }
            if(key=="sofa" && CouchRoom){ChangeSeat();return true;}
            if(key=="piano" && PianoAt(Hover)){PlayKey(Hover);return true;}
            if(ChairActive && (key=="tab0" || key=="nextRoom" || key=="prevRoom")){
                // Walk off the cushion before beginning the protected journey.
                // The return button can cancel this queue before the first step.
                afterChair=key;
                if(chairDown)ChangeSeat();
                return true;
            }
            return false;
        }
        double animatingUntil=-10;
        bool FurnitureMoving {get{return InCabin && (Now<animatingUntil || ChairActive && ChairPhase<1);}}
        void AnimateFitting(double length){
            animatingUntil=Math.Max(animatingUntil,Now+length);
            if(MotionStarted!=null)MotionStarted();Invalidate();
        }
        void PaintLamps(double scroll,double night){
            for(int i=0;i<lamps.Length;i++){
                var lamp=lamps[i];if(lamp.tier!=ViewTier)continue;
                double x=lamp.x+lamp.bay*RoomWidth,y=lamp.y;
                if(x<scroll-122 || x>scroll+RoomWidth+122)continue;
                double lit=LampPower(i);
                bool over=!Travelling && !PanelOpen && InCabin &&
                    LampAt(Hover)==i && FurnitureHit()=="lamp";
                At(x,y,lamp.k);
                if(lit>0 || over){
                    g.PushOpacity(Math.Min(1,lit*(.56+night*.37)+(over?.25:0)));
                    Glow(0,17,77,79,"74FFCB78");
                    Glow(0,55,73,110,"55FFE09B");
                    Glow(0,0,29,27,"72FFF3BF");
                    g.Pop();
                }
                if(lamp.tier==2){
                    // The pendant's enamel stays blue-green. Only the visible
                    // hemisphere of the bulb below the rim actually lights.
                    g.PushOpacity(1-lit);
                    Fill("M-8,8 Q0,9.2 8,8 C5.4,15.5 -5.4,15.5 -8,8Z","A2A3A5");
                    Fill("M-6,9 Q-2,12.8 3,11.7 Q-.7,15.4 -6,9Z","C2C6BE");
                    g.Pop();
                    if(lit>0){
                        g.PushOpacity(lit);
                        Glow(0,11,23,16,"8AFFDF85");
                        Fill("M-7.9,8.4 Q0,9.7 7.8,8.4 C5.1,14.7 -5.1,14.7 -7.9,8.4Z","FFF7D9");
                        g.Pop();
                    }
                }else{
                    At(0,0,1,lamp.lean);
                    // Trace the tapered linen shade; its rim and wall bracket
                    // remain visible in both states.
                    const string shade="M-8.17,-9.45 Q-.3,-6.4 8.16,-9.45 L11.42,7.66 C10.21,12.2 -10.3,12.2 -11.42,7.73Z";
                    g.PushOpacity(1-lit);
                    Fill(shade,"9195A5");
                    Fill("M-8.1,-9.18 Q-.65,-6.65 5.8,-8.5 L7.25,9.8 Q-8.5,11.09 -11.29,7.64Z","B7B7B9");
                    Oval(0,-9.63,7.7,1.78,"8C8992");g.Pop();
                    g.PushOpacity(lit);
                    Fill(shade,"FFE6AD");
                    Fill("M-5.65,-8.5 Q-1.05,-7.5 2.4,-8.15 L3.8,9.8 L-8.05,9.05Z","FFEDC2");
                    Oval(0,-9.75,7.6,1.35,"FFF4D2");g.Pop();
                    g.Pop();
                }
                if(over)Glow(0,0,21,19,"72FFF8D2");
                g.Pop();
            }
        }

        // Project the two rows separately. In the 4x plate both sides of
        // each row converge towards the back. The black caps end before
        // the front lip. Hover, light and sound use the same projection.
        static readonly int[] major={0,2,4,5,7,9,11};
        struct Strike {internal double time,slot;internal bool black;}
        readonly Strike[] strikes=new Strike[8];
        int nextStrike;
        internal int LastNote;
        static double KeyX(double slot,double y,bool black){
            double t=black?ClothClamp((y-122)/10):ClothClamp((y-125)/13);
            return black?43.50-1.78*t+(6.04+.09*t)*slot:
                43.87-3.05*t+(6.01+.17*t)*slot;
        }
        static double KeyIndex(Point p,bool black){
            double left=KeyX(0,p.Y,black);
            return (p.X+PianoOffset-left)/(KeyX(1,p.Y,black)-left);
        }
        static int PianoKey(Point p,out double slot,out bool black){
            slot=0;black=false;
            if(p.Y<121.4 || p.Y>144.5)return -1;
            double raised=KeyIndex(p,true);
            int edge=(int)Math.Round(raised);
            black=p.Y<132.8 && edge>0 && edge<28 && edge%7!=0 && edge%7!=3 && Math.Abs(edge-raised)<=.334;
            if(!black && p.Y<124.85)return -1;
            int white=black?edge-1:(int)Math.Floor(KeyIndex(p,false));
            if(white<0 || white>=28)return -1;
            slot=white+(black?1:.5);
            return 48+12*(white/7)+major[white%7]+(black?1:0);
        }
        void PlayKey(Point p){
            double slot;bool black;
            int note=PianoKey(p,out slot,out black);
            if(note<0)return;
            LastNote=note;
            strikes[nextStrike]=new Strike{time=Now,slot=slot,black=black};
            nextStrike=(nextStrike+1)%strikes.Length;
            Sound(Cue.Piano,LastNote);AnimateFitting(.78);
        }
        void KeyLight(double slot,bool black,double alpha){
            g.PushOpacity(alpha);
            if(black){
                double skew=(KeyX(slot,132,true)-KeyX(slot,122,true))/10;
                g.PushTransform(new MatrixTransform(1,0,skew,1,KeyX(slot,129,true),129));
                Fill("M-1.62,-7 H1.62 V3.37 H-1.62 Z","7696B4");
                Rule(-1,2.8,1,2.8,"FFE8AC",.85);
            }else{
                double x=KeyX(slot,138,false);
                At(x,137.6);
                double drift=KeyX(slot,133.7,false)-x;
                g.PushTransform(new MatrixTransform(1,0,-drift/4.3,1,0,0));
                Box(-2.65,-3.9,5.3,4.5,.4,B("FFDA89"));
                g.Pop();
                Box(-2.67,.35,5.34,6.05,.52,B("FFDA89"));
                Rule(-2,.26,2,.26,"FFF8D6",.92);
            }
            g.Pop();g.Pop();
        }
        void PaintFittings(int first,int last){
            if(first==0 && ViewTier>=3 && InCabin && !Travelling && !PanelOpen &&
               CouchRoom && OnCushion(Hover) && FurnitureHit()=="sofa"){
                Glow(Hover.X,Math.Max(136,Math.Min(163,Hover.Y)),42,22,"58FFEFBB");
            }
            if(ViewTier!=4 || first>1 || last<1)return;
            At(RoomWidth,0);
            if(!Travelling && !PanelOpen && PianoAt(Hover) && FurnitureHit()=="piano"){
                double slot;bool raised;PianoKey(Hover,out slot,out raised);KeyLight(slot,raised,.63);
            }
            for(int i=0;i<strikes.Length;i++){
                var s=strikes[i];double u=(Now-s.time)/.78;
                if(s.slot==0 || u<0 || u>=1)continue;
                if(u<.36)KeyLight(s.slot,s.black,1-Ramp(u,.09,.36));
                double a=Pulse(u);
                At(KeyX(s.slot,s.black?128:138,s.black)+5.6*Math.Sin(3.33*u+i),119-31*u,.82+.19*a,8-15*u);
                g.PushOpacity(Math.Min(1,a*2));
                const string note="M-1,2 V-7 Q1,-4 5,-4 L5,-2 M-1,2 C-1,-1 -8,1 -7,4 C-6,6 -1,5 -1,2";
                Shape(note,"2C3A5A",3.7);Shape(note,s.black?"B7E5EB":"FFE19C",1.97);
                g.Pop();g.Pop();
            }
            g.Pop();
        }

        bool chairDown;
        double sitStart=-10;
        PuppetPose sitFrom;
        string afterChair="";
        double ChairPhase {get{return ClothClamp((Now-sitStart)/1.07);}}
        bool ChairActive {get{return CouchRoom && (chairDown || ChairPhase<1);}}
        bool ChairExit {get{return InCabin && afterChair!="";}}
        void ChangeSeat(){
            if(!CouchRoom)return;
            bool sitting=ChairActive && chairDown;
            sitFrom=EvaluatePose();EndTrial();blendSource=null;
            chairDown=!sitting;sitStart=Now;
            if(sitting)Sound(Cue.Rise);
            AnimateFitting(1.09);
        }
        void ClearChair(){
            chairDown=false;sitStart=-10;sitFrom=null;afterChair="";
        }
        void AdvanceChair(){
            if(!InCabin || chairDown || ChairPhase<1)return;
            sitFrom=null;
            if(afterChair=="")return;
            string key=afterChair;afterChair="";IslandAction(key);
        }
        PuppetPose SeatPose(double time){
            var p=FrontIdle(time);
            double t=ChairPhase,k=chairDown?t:1-t;
            double gather=Beat(k,.08,.29,.51),settle=Beat(k,.62,.81,1);
            double back=Ramp(k,.05,.64),sit=Ramp(k,.32,.85);
            double u=chairDown?Math.Max(0,time-sitStart-.93):0;
            double breathe=Math.Sin(time*1.79);
            p.X=(ViewTier==3?-21:-10)*back;
            // Two short backwards steps, then the knees tuck as the weight
            // shifts onto the front edge. The shoes swing below the hem.
            p.Sit=.83*sit;
            p.Seated=sit;
            p.MoveBody(0,-22.4*back-12.6*sit+3.3*gather+2.1*settle);
            p.Tilt(-.88*sit-1.56*gather,1.86*gather+.35*breathe*sit,-2.8*sit-1.67*gather+1.05*settle);
            p.Pitch+=.28*gather+.11*sit;p.Smile+=.26*sit+.26*settle;
            p.Blush+=.33*sit;p.GazeX+=.27*sit;p.GazeY+=.23*gather;
            p.Sway-=4*gather+1.7*sit;p.Tuft+=6.7*settle;
            p.Tail-=.16*sit;p.TailBend-=.24*sit;
            CloseEyes(p,Beat(k,.64,.74,.9));
            for(int s=-1;s<=1;s+=2){
                double lag=s<0?0:.19;
                double step=Ramp(k,.045+lag,.39+lag);
                double swing=(Math.Sin(3.43*u)*s+.24*Math.Sin(5.59*u))*sit*Ramp(u,0,.47);
                var foot=new Point(s*(Stance+2.85*sit)+(ViewTier==3?-21:-10)*(step-back)+.81*swing,
                    -22.4*step-20.8*sit-6.6*Beat(k,.056+lag,.21+lag,.39+lag)+1.33*swing);
                if(s<0){p.LFoot=foot;p.LShoe=-6*sit+4.1*swing;}
                else{p.RFoot=foot;p.RShoe=5*sit+4.1*swing;}
                double fold=Ramp(k,.27,.78);
                p.Reach(s,p.Chest.X+s*8.4,p.Chest.Y+21+.53*breathe,fold,.57);
            }
            if(sitFrom!=null){
                // Reversing before the cushion is reached starts on the last
                // visible pose, not the other end of the animation.
                double adapt=Math.Min(.72,.27+.005*Math.Abs(sitFrom.X));
                BlendDeparture(p,sitFrom,Ramp(t,0,adapt));
            }
            return p;
        }
    }
}
