using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        int roomIndex,passDir;
        double passageStart=-20;
        internal const double RoomWalk=3.30;
        int RoomCount {get{return Math.Max(1,book.HullTier-1);}}
        bool SternOnly {get{return book.HullTier==1;}}
        internal bool Crossing {get{return InCabin && passDir!=0 && Now-passageStart<RoomWalk;}}
        internal int CabinIndex {get{return Math.Min(roomIndex,RoomCount-1);}}
        int ViewTier {get{return book.HullTier;}}
        void ResetRooms(){
            roomIndex=passDir=0;passageStart=-20;
        }
        Rect RoomArrow(int dir){
            double s=27*controlZoom,d=7*controlZoom;
            double y=RoomHeight*.5-s*.5;
            if(MusicRoom)y=Math.Max(y,147);
            return new Rect(dir<0?d:RoomWidth-d-s,y,s,s);
        }
        bool HasRoom(int dir){
            return CabinIndex+dir>=0 && CabinIndex+dir<RoomCount;
        }
        string RoomHit(){
            if(Entering || Crossing)return "";
            if(ToolsOpen)return QuickHit();
            if(FishingArrow.Contains(Hover))return "tab0";
            if(HasRoom(1) && RoomArrow(1).Contains(Hover))return "nextRoom";
            if(HasRoom(-1) && RoomArrow(-1).Contains(Hover))return "prevRoom";
            string fitting=FurnitureHit();
            if(fitting!="")return fitting;
            if(WindowHit())return "port";
            return QuickHit();
        }
        void WalkToRoom(int dir){
            if(!InCabin || Entering || Crossing || !HasRoom(dir))return;
            StartWalk();StartDeparture();nextIdle+=RoomWalk;
            roomIndex=CabinIndex+dir;passDir=dir;passageStart=Now;
            if(MotionStarted!=null)MotionStarted();
        }
        void RoomArrows(){
            if(ToolsOpen || RoomCount<2)return;
            for(int dir=-1;dir<=1;dir+=2){
                if(!HasRoom(dir))continue;
                var b=RoomArrow(dir);
                bool hot=!PanelOpen && b.Contains(Hover);
                At(b.X+b.Width/2,b.Y+b.Height/2,controlZoom);
                Stud(0,0,27,dir==1?Symbol.Next:Symbol.Previous,hot);
                g.Pop();
            }
            for(int i=0;i<RoomCount;i++){
                double x=163+(i-.5*(RoomCount-1))*10;
                Emblem(i==CabinIndex?Symbol.Page:Symbol.Knob,x,RoomHeight-13,i==CabinIndex?8.8:6.5);
            }
        }
        void PaintInterior(double scroll){
            // A single continuous background is clipped by one fixed viewport.
            // The furniture and the floor therefore share the exact camera.
            var frame=new Rect(.8,.8,RoomWidth-1.6,RoomHeight-1.6);
            g.PushClip(new RectangleGeometry(frame,14,14));
            At(-scroll,0);
            DrawQuarters(scroll);
            g.Pop();g.Pop();
            g.DrawRoundedRectangle(null,Stroke(B(ShipInk),1.6),frame,13.5,13.5);
        }
        void WalkInterior(){
            double t=RouteTime(passageStart);
            const int count=10;
            double phase=(t-.24)/(RoomWalk-.49)*count;
            var p=FrontIdle(Now);
            double face=Gate(t,.12,.61,RoomWalk-.58,RoomWalk-.105);
            double look=Gate(t,.065,.51,RoomWalk-.66,RoomWalk-.145);
            double tail=Gate(t,.23,.72,RoomWalk-.42,RoomWalk);
            double start=departure==null?0:departure.X;
            double origin=RoomCamera(CabinIndex-passDir);
            double distance=Math.Abs(RoomCamera(CabinIndex)-origin);
            double path=distance+passDir*(RoomStand-start);
            PassageStride(p,phase,passDir,path,count,face,look,tail,0);
            p.Pitch-=.16*Beat(t,.23,1,2.2);
            double u=Math.Abs(p.X)/path;
            double camera=passDir*(u*distance-21*Math.Sin(2*Math.PI*u));
            p.X+=start-camera;
            JoinPassage(p,departure,passDir,phase,t);
            PaintInterior(origin+camera);
            DrawRig(p,163,FootY,1,false);
        }

        // The first boat has no interior. The two stops are simply opposite
        // ends of the same open deck. No cuts or changes to the sprite scale.
        const double SternTime=3.53,SternShift=31,SternDistance=Journey+SternShift;
        static int SternSteps(double distance){return distance>318?10:DeckSteps;}
        void SternView(bool outbound,double t){
            bool busy=outbound?Returning:Entering;
            double age=busy?t:SternTime;
            int direction=outbound?1:-1;
            double origin=outbound && departure!=null?departure.X:0;
            double path=SternDistance-origin;
            int count=SternSteps(path);
            double phase=(age-.34)*count/LateralTime;
            var p=FrontIdle(Now);
            // This entire open deck shares the same coordinate system. The
            // asymmetric bangs, tail and resting sway must never swap sides.
            PassageStride(p,phase,direction,path,count,
                Gate(age,.24,.72,2.92,3.36),Gate(age,.18,.64,2.84,3.27),Gate(age,.31,.85,3.04,3.49),0);
            double distance=outbound?path-Math.Abs(p.X):Math.Abs(p.X);
            double camera=DeckOffset-(SternDistance+17)*distance/path+18*Math.Sin(Math.PI*distance/path);
            double actor=DeckOffset+AnglerX-distance-camera;
            if(FishLeft)g.PushTransform(new ScaleTransform(-1,1,163,0));
            PushBoatMotion();
            g.PushTransform(new TranslateTransform(-camera,0));
            Hull();RiceBucket(DeckOffset);
            g.Pop();
            if(!busy)Character();
            else{
                p.X=0;
                if(outbound)JoinPassage(p,departure,direction,phase,t);
                DrawDockPose(p,actor,0,age,outbound,SternTime);
            }
            if(camera+RoomWidth>DeckOffset+34)DrawCreel(DeckOffset-camera,false);
            g.Pop();
            if(FishLeft)g.Pop();
        }
    }
}
