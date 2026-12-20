using System;
using System.Collections.Generic;
using System.Windows;

namespace Pulse {
    // Duration is part of the widget's interaction contract. The choreography
    // is evaluated in seconds, independently of the number of presentations.
    static class Whale {
        internal const double DozeScale=1.6,RiseScale=1.4;
        static readonly Dictionary<string,double> seconds=new Dictionary<string,double>{
            {"wave",2.270},{"walk",5.600},{"stretch",3.450},{"hum",8.4},
            {"tail-sway",2.880},{"think",4.250},{"dictionary",26.0},
            {"sleep",2.410*DozeScale},{"nap",7.3},{"wake",1.455*RiseScale},
            {"jump",1.8},{"meal-break",2.640}
        };
        public static double Duration(string name){return seconds[name];}
    }

    // Joint positions are in character space, y down. The floor is at y=0.
    // The same pose drives the costume, hands, expression, props and hit tests.
    sealed class PuppetPose {
        // The indoor character uses the same front model throughout an action.
        public bool FrontRest;
        public double FrontWeight {get{return FrontRest?1-Math.Abs(Profile):0;}}
        public Point Hip=new Point(0,-58),Chest=new Point(0,-77),Head=new Point(0,-117);
        public Point Left=new Point(-34,-52),Right=new Point(34,-52);
        public Point LFoot=new Point(-10,0),RFoot=new Point(10,0);
        public double LShoe,RShoe,LGrip=.38,RGrip=.38,LPalm,RPalm;
        // Relaxed arms and walking use weighted shoulder-to-elbow vectors.
        // The remaining weight is solved from any active reach target.
        public double LFree,RFree,WaveLift,WaveOpen,WristFlex;
        // Portion of each reach that opens away from the chest.
        public double LOut,ROut,LRaise,RRaise;
        public double Free(int s){return s<0?LFree:RFree;}
        public double Walking,Profile,TailTurn,StrideLook;
        // Feet, coat and tail turn all the way into the stride. The face
        // keeps the same three-quarter view as an angler watching the line.
        internal const double SideView=.57,SideYaw=.23;
        internal double FaceTurn {get{return Profile-(1-SideView)*StrideLook;}}
        // Hand contact with the rod. Both hands are released on the same
        // timeline as the transition to food, a catch or a walk.
        public double RodHold,GripAngle;
        public Vector LUpper,RUpper;
        public double X,Turn,Yaw,Pitch,Roll,GazeX,GazeY,Blink,Smile=.20,Mouth,Puff,Stars,Blush,Sway,Tuft,Brow,Wink;
        public double Flare,Skirt,Tail,TailBend,Sit,Seated,Startled,Scowl,Worried;
        public double Book,Page,Rice,Bite,Crumbs,Notes,Zzz;
        public int Emotion;
        public double EmotionWeight,EmotionTime;
        public Point Snack=new Point(0,-44),BookCenter=new Point(0,-55);
        public PuppetPose Copy(){return (PuppetPose)MemberwiseClone();}
        public Point Wrist(int s){return s<0?Left:Right;}
        public Point Foot(int s){return s<0?LFoot:RFoot;}
        public double Shoe(int s){return s<0?LShoe:RShoe;}
        public double Grip(int s){return s<0?LGrip:RGrip;}
        public double Palm(int s){return s<0?LPalm:RPalm;}
        public void MoveBody(double dx,double dy){
            var v=new Vector(dx,dy);
            Hip+=v;Chest+=v;Head+=v;Left+=v;Right+=v;
        }
        public void Tilt(double dx,double dy,double angle){
            var v=new Vector(dx,dy);
            Chest+=v;Left+=v;Right+=v;Head+=v*1.65;Roll+=angle;
        }
        public void Reach(int s,double x,double y,double weight,double grip=0,double palm=0){
            var w=Wrist(s);
            w+=(new Point(x,y)-w)*weight;
            if(s<0){
                Left=w;LGrip+=(grip-LGrip)*weight;LPalm+=(palm-LPalm)*weight;
                LFree*=1-weight;LUpper*=1-weight;
            }else{
                Right=w;RGrip+=(grip-RGrip)*weight;RPalm+=(palm-RPalm)*weight;
                RFree*=1-weight;RUpper*=1-weight;
            }
        }
        // Blend joint targets before IK. Never composite one character image over another.
        public void Blend(PuppetPose from,double t){
            if(from==null || t>=1)return;
            double w=1-Math.Max(0,t);
            Hip+=(from.Hip-Hip)*w; Chest+=(from.Chest-Chest)*w;
            Head+=(from.Head-Head)*w; Left+=(from.Left-Left)*w;
            Right+=(from.Right-Right)*w; LFoot+=(from.LFoot-LFoot)*w;
            RFoot+=(from.RFoot-RFoot)*w; LShoe+=(from.LShoe-LShoe)*w;
            RShoe+=(from.RShoe-RShoe)*w; LGrip+=(from.LGrip-LGrip)*w;
            RGrip+=(from.RGrip-RGrip)*w; LPalm+=(from.LPalm-LPalm)*w;
            RPalm+=(from.RPalm-RPalm)*w; Walking+=(from.Walking-Walking)*w;
            Profile+=(from.Profile-Profile)*w;
            StrideLook+=(from.StrideLook-StrideLook)*w;
            TailTurn+=(from.TailTurn-TailTurn)*w;
            if(RodHold==0)GripAngle=from.GripAngle;
            else if(from.RodHold>0)GripAngle+=(from.GripAngle-GripAngle)*w;
            RodHold+=(from.RodHold-RodHold)*w;
            LUpper+=(from.LUpper-LUpper)*w; RUpper+=(from.RUpper-RUpper)*w;
            LFree+=(from.LFree-LFree)*w;RFree+=(from.RFree-RFree)*w;
            LOut+=(from.LOut-LOut)*w;ROut+=(from.ROut-ROut)*w;
            LRaise+=(from.LRaise-LRaise)*w;RRaise+=(from.RRaise-RRaise)*w;
            WaveLift+=(from.WaveLift-WaveLift)*w;WaveOpen+=(from.WaveOpen-WaveOpen)*w;
            WristFlex+=(from.WristFlex-WristFlex)*w;
            X+=(from.X-X)*w;
            Turn+=(from.Turn-Turn)*w; Yaw+=(from.Yaw-Yaw)*w;
            Pitch+=(from.Pitch-Pitch)*w; Roll+=(from.Roll-Roll)*w;
            GazeX+=(from.GazeX-GazeX)*w; GazeY+=(from.GazeY-GazeY)*w;
            Blink+=(from.Blink-Blink)*w; Smile+=(from.Smile-Smile)*w;
            Mouth+=(from.Mouth-Mouth)*w; Puff+=(from.Puff-Puff)*w;
            Stars+=(from.Stars-Stars)*w; Blush+=(from.Blush-Blush)*w;
            Sway+=(from.Sway-Sway)*w; Tuft+=(from.Tuft-Tuft)*w;
            Brow+=(from.Brow-Brow)*w; Wink+=(from.Wink-Wink)*w;
            Flare+=(from.Flare-Flare)*w; Skirt+=(from.Skirt-Skirt)*w;
            Tail+=(from.Tail-Tail)*w; TailBend+=(from.TailBend-TailBend)*w;
            Sit+=(from.Sit-Sit)*w;Seated+=(from.Seated-Seated)*w;
            Startled+=(from.Startled-Startled)*w;Scowl+=(from.Scowl-Scowl)*w;Worried+=(from.Worried-Worried)*w;
            // Disappearing props retain the last visible page, position
            // and bite. A hidden prop has no position to interpolate from.
            double bookMix=Book<=0?1:from.Book<=0?0:w;
            double foodMix=Rice<=0?1:from.Rice<=0?0:w;
            Page+=(from.Page-Page)*bookMix;
            BookCenter+=(from.BookCenter-BookCenter)*bookMix;
            Snack+=(from.Snack-Snack)*foodMix;
            Bite+=(from.Bite-Bite)*foodMix;
            Book+=(from.Book-Book)*w;Rice+=(from.Rice-Rice)*w;
            if(Emotion==from.Emotion){
                EmotionTime+=(from.EmotionTime-EmotionTime)*w;
                EmotionWeight+=(from.EmotionWeight-EmotionWeight)*w;
            }else if(from.EmotionWeight*w>EmotionWeight*(1-w)){
                Emotion=from.Emotion; EmotionWeight=from.EmotionWeight*w;EmotionTime=from.EmotionTime;
            }else EmotionWeight*=1-w;
            Crumbs+=(from.Crumbs-Crumbs)*w;
            Notes+=(from.Notes-Notes)*w;
            Zzz+=(from.Zzz-Zzz)*w;
        }
    }
}
