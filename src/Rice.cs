using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        bool details;
        public bool Details {get{return details;} set{details=value;if(!value)SourcesOpen=false;}}
        public const double PetHeight=306;
        const string Ink="172450",Cream="FFFAF0",Gold="FFDA96";
        readonly Stopwatch clock=Stopwatch.StartNew();
        public Face(Fishery inventory,Random random=null) {
            TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
            sea=inventory;idleRandom=random??new Random();ScheduleIdle();
        }
        public double? SampleTime;
        double Now { get{return SampleTime??clock.Elapsed.TotalSeconds;} }
        double since=-20,hintUntil,lastTap=-10,nextIdle;
        string hint="",act="";

        enum Motion { Idle,Play }
        Motion motion;
        public bool InMotion {get{return motion!=Motion.Idle;}}
        public long Earned {get{return Data==null?0:Data.Full;}}
        public long Stock {get{return sea.Left(Earned);}}
        bool HasFood {get{return Stock>0;}}
        double Level {get{return Data==null?0:Data.Level;}}
        double Age {get{return Now-since;}}
        const double PetScale=2.0/3.0;
        Rect PetBox {
            get {
                if(!Mini)return StandingBox;
                double side=180*PetScale;
                return new Rect(87-side/2,81-side/2,side,side);
            }
        }
        static double Ease(double x){x=Math.Min(1,Math.Max(0,x));return x*x*(3-2*x);}
        static double Pulse(double x){return Math.Sin(Math.PI*Math.Max(0,Math.Min(x,1)));}
        internal void Hint(string s) {hint=s;hintUntil=Now+2;Invalidate();}
        public void Update(Snapshot next) {
            if(next!=null)sea.LimitRice(next.Full);
            ReceiveRice(next);
            if(!EdgeSheltered && Data!=null && next.Full>Data.Full && Stock<Fishery.BowlLimit) {
                Hint("米饭 +"+BowlCount(Math.Min(next.Full-Data.Full,Fishery.BowlLimit-Stock)));
            }
            Data=next;if(Details)PanelDirty=true;
        }
        public Action MotionStarted;
        void ScheduleIdle(){
            // A long tail leaves stretches of quiet without a repeating cadence.
            double u=idleRandom.NextDouble();
            nextIdle=Now+25+95*u*u;
        }
        public void EndTrial() {
            if(InMotion && !(motion==Motion.Play && !Napping && !Reading && Age>=Whale.Duration(act)))
                BlendFromCurrent(.18);
            ClearPat();motion=Motion.Idle;act="";ScheduleIdle();Invalidate();
        }
        public void Play(string name) {
            // These motions inherit the live breath at both ends. Blending a
            // frozen sample would shorten arm links and drag the planted shoe.
            if(name=="wake" || InMotion || HomeTouch || blendSource!=null)
                BlendFromCurrent(name=="wake"?.21:.155);
            if(name=="walk"){walkSign=MusicRoom?-1:nextWalkSign;nextWalkSign=-nextWalkSign;}
            holdBook=name=="dictionary";
            act=name;motion=Motion.Play;since=Now;Invalidate();
            if(MotionStarted!=null)MotionStarted();
        }
        // Extra entries make walking, reading and singing the usual choices.
        // The two previous activities are skipped even when weighted.
        static readonly string[] atHome={"walk","dictionary","hum","nap","stretch","think","tail-sway","walk","dictionary","hum","wave"};
        static readonly string[] onDesktop={"walk","dictionary","hum","nap","stretch","wave","tail-sway","walk","dictionary","hum","think"};
        readonly Random idleRandom;
        string lastIdle="",earlierIdle="";
        internal string CurrentAction {get{return act;}}
        void ChooseIdle(){
            var choices=InCabin?atHome:onDesktop;
            string choice;
            do choice=choices[idleRandom.Next(choices.Length)];
            while(choice==lastIdle || choices.Length>2 && choice==earlierIdle);
            earlierIdle=lastIdle;lastIdle=choice;Play(choice);
        }
        public bool Napping {get{return motion==Motion.Play && act=="nap";}}
        bool holdBook;
        internal bool Reading {get{return motion==Motion.Play && act=="dictionary" && holdBook;}}
        // Wake clears holdBook before rebasing the clock. Testing the floating
        // point age here could miss the first frame of the closing animation.
        bool ClosingBook {get{return motion==Motion.Play && act=="dictionary" && !holdBook;}}
        bool Asleep {get{return Napping && Age>=Whale.Duration("sleep");}}
        public bool Waking {get{return motion==Motion.Play && act=="wake";}}
        double wakeStretch=1;
        internal void Wake(){
            if(Reading){
                // Interrupt a page turn from the actual hand positions. The
                // cover closes once, without replaying the intervening pages.
                if(Age<1.66){EndTrial();return;}
                BlendFromCurrent(.42);
                holdBook=false;since=Now-BookClose;
                blendSource.Page=BookClose;
                Invalidate();return;
            }
            if(!Napping)return;
            // Mirror the phase, not the eased height. This starts the rise
            // from exactly the sitting depth reached at the moment of a tap.
            double age=Age/Whale.DozeScale;
            double offset=.953-.643*ClothClamp((age-.55)/.87)-.31*Ramp(age,1.42,1.96);
            // A light doze just straightens up. Stretch both arms only
            // once seated, so the wrists never fold back through the elbows.
            wakeStretch=age>=1.42?1:0;
            Sound(Cue.Wake);Play("wake");
            since-=offset*Whale.RiseScale;
        }
        public void Animate() {
            AdvanceChair();SoundFrame();
            if(Island){TickCast();Invalidate();if(!InCabin || Entering || Crossing)return;}
            else CheckFishing();
            if(motion==Motion.Play && !Napping && !Reading && Age>=Whale.Duration(act)) {
                if(HomeTouch && motion==Motion.Play){motion=Motion.Idle;act="";ScheduleIdle();}
                else EndTrial();
            }
            if(hint!="" && Now>hintUntil){hint="";}
            if(!ChairActive && !Carried && !Landing && !InMotion && !HomeTouch && !EdgeSheltered && Overlay=="" && Now>nextIdle && !Details && !QuickOpen) {
                ChooseIdle();
            }
            Invalidate();
        }
        void Character() {
            var b=PetBox;double scale=b.Width/SpriteSize;
            var p=EvaluatePose();
            ApplyEdgePose(p);
            DrawRig(p,Mini?87:163+RoomStand,(Mini?131:FootY)+EdgeY,scale,true);
            DrawTouch(false);
        }
        void RiceIcon(Point center,double size) {
            if(size>.1)RiceBowl.Draw(g,center.X,center.Y,size*1.0368,0);
        }
        void Star(double x,double y,double size) {
            g.PushTransform(new TranslateTransform(x,y));g.PushTransform(new ScaleTransform(size/10,size/10));
            g.DrawGeometry(B(Gold),Stroke(B(Cream),1.5),Geometry.Parse("M0,-11 Q1,-2 9,0 Q1,2 0,11 Q-1,2 -9,0 Q-1,-2 0,-11Z"));
            g.Pop();g.Pop();
        }
        void Heart(double x,double y,double size,string color) {
            g.PushTransform(new TranslateTransform(x,y));g.PushTransform(new ScaleTransform(size/10,size/10));
            g.DrawGeometry(B(color),Stroke(B(Cream),1.7),Geometry.Parse("M0,9 C-21,-4 -6,-14 0,-6 C6,-14 21,-4 0,9 Z"));
            g.Pop();g.Pop();
        }
        void Pet(string hit) {
            if(!HiddenPet){
                if(MirroredPet)g.PushTransform(new ScaleTransform(-1,1,PetAxis,0));
                Character();
                if(MirroredPet)g.Pop();
            }
            EdgeCurl();
        }
    }
}
