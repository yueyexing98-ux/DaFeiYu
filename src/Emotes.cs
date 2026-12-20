using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        static void Emote(PuppetPose p,string action,double t){
            double u=ClothClamp(t/Whale.Duration(action));
            if(u<=0 || u>=1)return;
            p.EmotionTime=u;
            PonderPose(p,u);
        }

        static void PonderPose(PuppetPose p,double u){
            double look=Gate(u,0,.202,.691,.935),lean=Gate(u,.084,.397,.626,.969);
            double tap=Beat(u,.387,.483,.589),solve=Beat(u,.637,.765,.902);
            double tuck=Gate(u,.024,.301,.677,.959);
            p.Emotion=4;p.EmotionWeight=Gate(u,.179,.377,.652,.852);
            p.MoveBody(-1.36*lean,1.1*lean-1.92*solve);
            p.Tilt(1.75*lean,.47*lean,10.4*lean-2.21*tap-3.63*solve);
            p.Turn-=.118*lean;p.Yaw+=.187*lean;
            p.Pitch-=.174*look-.122*tap;
            p.GazeX+=(.89-p.GazeX)*look-.48*solve;
            p.GazeY-=.771*look-.16*tap;
            p.Smile-=.533*lean-.568*solve;p.Brow-=.409*lean-.69*solve;
            p.Mouth=.344*solve;p.Blush+=.318*lean;
            p.Blink*=1-look;CloseEyes(p,Beat(u,.551,.627,.711));
            p.Reach(-1,p.Chest.X+8.86,p.Chest.Y+15.11,tuck,.614);
            Point lip=MouthJoint(p);
            p.Reach(1,lip.X+3.1+1.18*tap,lip.Y+7.48+1.87*tap,
                Gate(u,.089,.354,.633,.908),.801,.11);
            p.Skirt+=1.9*tuck;p.Sway-=4.11*lean;
            p.Tuft-=10.7*lean-14.72*solve;
            p.Tail-=.237*lean-.268*solve;
            p.TailBend+=.515*Beat(u,.175,.532,.85)-.278*solve;
        }

        static DrawingGroup thoughtMark;
        void ThoughtArt(){
            const string path="M-4,-3.83 C-3.4,-9.35 4.6,-9.01 4.51,-3.99 C4.4,-.59 -.54,-1.03 -.57,2";
            Shape(path,HairInk,5.74);Shape(path,"B8E8FF",3.41);Shape(path,"FFF9E6",1.69);
            Dot(-.59,6.37,2.77,HairInk);Dot(-.59,6.37,1.63,"FFE19A");
            Dot(-.91,5.89,.62,"FFF9E4");
        }
        void EmoteDetails(PuppetPose p){
            double w=p.EmotionWeight,u=p.EmotionTime;
            if(w<.002)return;
            Point head=Skull(p);
            if(thoughtMark==null)thoughtMark=Cel(ThoughtArt);
            double bob=Beat(u,.307,.471,.692);
            At(head.X+44,head.Y-25-5*bob,w,10-18*bob);
            g.DrawDrawing(thoughtMark);g.Pop();
        }
    }
}
