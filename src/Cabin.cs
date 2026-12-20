using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // Ship coordinates: the cabin starts at 0 and the fishing viewport starts
        // at DeckOffset. Only the view origin moves, with the same deck underfoot.
        const double DeckOffset=422,AnglerX=146,FootY=238,SpriteSize=218;
        // Interaction bounds around the rig, anchored on the shared floor.
        static readonly Rect StandingBox=new Rect(163-SpriteSize/2,FootY-200,SpriteSize,SpriteSize);
        double doorway=-10,returnStart=-10;
        bool Entering {get{return InCabin && Now-doorway<(SternOnly?SternTime:EntryEnd);}}
        public bool Returning {get{return page==0 && Now-returnStart<(SternOnly?SternTime:ExitEnd);}}
        internal bool Travelling {get{return Island && (Entering || Returning || Crossing || ChairExit);}}
        public bool CompactStage {get{return AtLake || InCabin;}}
        void EnterCabin(){
            StartWalk();ResetRooms();
            fromDeck=visiblePose!=null && Math.Abs(actorX-visiblePose.X-AnglerX)<.01 && actorY==FootY?visiblePose:null;
            doorway=Now;
        }
        void Hull(){HullFinish();}
        static double Travel(double u){
            // Short acceleration / braking ramps with a constant walking pace.
            u=Math.Max(0,Math.Min(1,u));
            const double r=.145;
            if(u<r)return u*u/(2*r*(1-r));
            if(u>1-r)return 1-(1-u)*(1-u)/(2*r*(1-r));
            return (u-r*.5)/(1-r);
        }
        // Timings run independently so both cuts happen in complete darkness.
        // The outdoor camera still tracks the character along the same hull.
        internal const double EnterBlack=3.38,ExitBlack=.91,BlackHold=.12;
        internal const double EntryEnd=4.10,ExitEnd=4.74;
        static double DarkAmount(double t,double cut){
            return Ease((t-cut+.34)/.34)*(1-Ease((t-cut-BlackHold)/.36));
        }
        void Blackout(double t,double cut){
            double opacity=DarkAmount(t,cut);
            if(opacity<=0)return;
            g.PushOpacity(opacity);
            Box(0,0,Wide,High,0,B("000000"));
            g.Pop();
        }

        void RoomView(bool outward,double t){
            if(!outward && Crossing){WalkInterior();return;}
            PaintInterior(RoomCamera(CabinIndex));
            if(outward)LeaveRug(t);
            else if(t<EntryEnd)ArriveHome(t-EnterBlack-BlackHold);
            else Character();
        }
        void ShipView(bool outward,double t){
            double cut=outward?ExitBlack:EnterBlack;
            // Leave the framebuffer completely black between the two views.
            if(t>=cut && t<=cut+BlackHold)return;
            g.PushClip(new RectangleGeometry(new Rect(0,0,326,306)));
            if(outward==(t<cut))RoomView(outward,t);
            else {
                if(FishLeft)g.PushTransform(new ScaleTransform(-1,1,163,0));
                PushBoatMotion();
                DeckView(outward,t);
                g.Pop();
                if(FishLeft)g.Pop();
            }
            g.Pop();
        }
        public bool InCabin {get{return Island && page==4;}}
        public void ShowCabin(){
            PauseOffDeck();
            StartWalk();Details=false;Mini=false;Overlay="";ClearTools();Island=true;page=4;
            returnStart=-10;doorway=Now-EntryEnd-1;toast="";hint="";
            if(!InMotion)ScheduleIdle();
            Invalidate();
        }
        Rect FishingArrow {get{return new Rect(RoomWidth-92*controlZoom,RoomHeight-38*controlZoom,82*controlZoom,28*controlZoom);}}
        void SceneShortcut(bool home){
            var bounds=FishingArrow;
            bool hot=!PanelOpen && bounds.Contains(Hover);
            At(bounds.X,bounds.Y,controlZoom);
            Plate(hot?2:1,new Rect(-1,-1,84,30),14.1);
            int dir=home && FishLeft?1:-1;
            Text(home?(SternOnly?"去船尾":"去小屋"):"去钓鱼",41-(home?dir:1)*8,13.55,13.3,UiInk,bold,.5);
            double bob=Math.Sin(Now*3)*(hot?1.5:.58);
            var glyph=home?(dir==1?Symbol.Right:Symbol.Left):SternOnly?(FishLeft?Symbol.Left:Symbol.Right):Symbol.Down;
            Emblem(glyph,home?41+dir*(26.3+bob):66,home?13.55:13.55+bob,16.2);
            g.Pop();
        }
        // Route time runs forward in both directions. The return starts at the
        // matching point on the opposite track, with a short pivot for the feet.
        double turnAt=-20,turnUntil=-20,pivotLength;
        PuppetPose lastStep,turnFrom;
        double stepX,stepY,turnX,turnY;
        bool WalkingBack {get{return Now<turnUntil;}}
        void StartWalk(){
            turnUntil=turnAt=-20;pivotLength=0;turnFrom=lastStep=null;
        }
        double RouteTime(double stamp){
            double left=Math.Max(0,turnAt+pivotLength-Now);
            return Now-stamp+(pivotLength>0?left*left/(2*pivotLength):0);
        }
        void TurnStep(PuppetPose p,ref double x,ref double y){
            if(!WalkingBack){
                lastStep=p;stepX=x+p.X;stepY=y;return;
            }
            if(turnFrom==null || Now>=turnAt+pivotLength)return;
            double u=ClothClamp((Now-turnAt)/pivotLength),mix=Ease(u);
            double origin=x+p.X;
            BlendDeparture(p,turnFrom,mix);
            p.X=0;
            x=turnX+(origin-turnX)*mix;
            y=turnY+(y-turnY)*mix;
            double weight=Beat(u,.04,.5,.98);
            p.MoveBody(0,1.72*weight);
            p.Tuft+=4.3*weight;p.Pitch+=.14*weight;
            if(turnFrom.Walking>.1){
                if(turnFrom.Turn<0)p.RFoot.Y-=4.1*weight;
                else p.LFoot.Y-=4.1*weight;
            }
        }
        double ButtonAlpha {
            get{
                if(SternOnly || Crossing || ChairExit)return 1;
                return 1-(Entering?DarkAmount(Now-doorway,EnterBlack):DarkAmount(Now-returnStart,ExitBlack));
            }
        }
        bool CanGoBack {get{return Travelling && !WalkingBack && ButtonAlpha>.001;}}
        void ReturnButton(){
            if(!CanGoBack)return;
            var r=FishingArrow;
            bool outside=SternOnly || (Entering?Now-doorway<EnterBlack:Now-returnStart>ExitBlack);
            int dir=Crossing?-passDir:(Entering?1:-1)*(outside && FishLeft?-1:1);
            g.PushOpacity(ButtonAlpha);At(r.X,r.Y,controlZoom);
            Plate(r.Contains(Hover)?2:1,new Rect(-1,-1,84,30),14.1);
            Text("返回",41-dir*9,13.55,13.3,UiInk,bold,.5);
            Emblem(dir>0?Symbol.Right:Symbol.Left,41+dir*20,13.55,16);
            g.Pop();g.Pop();
        }
        void WalkBack(){
            if(!CanGoBack)return;
            double now=Now;
            if(ChairExit){
                afterChair="";
                if(!chairDown)ChangeSeat();
                Invalidate();return;
            }
            bool aisle=Crossing,home=Entering;
            double age=now-(aisle?passageStart:home?doorway:returnStart);
            turnFrom=lastStep;turnX=stepX;turnY=stepY;
            turnAt=now;pivotLength=turnFrom!=null && turnFrom.Walking>.15?.44:.28;
            double delay=pivotLength*.5;
            if(aisle){
                // Reverse the scrolling direction in the same continuous interior.
                double start=RoomStand;
                roomIndex=CabinIndex-passDir;passDir=-passDir;
                departure=FrontIdle(now);departure.X=start;
                passageStart=now+delay-Math.Max(0,RoomWalk-.01-age);
                turnUntil=passageStart+RoomWalk;
            }else{
                // Match the door, the fully black interval and the lateral
                // strides independently, since the two door sequences differ.
                double mapped,duration=home?ExitEnd:EntryEnd;
                if(SternOnly){
                    duration=SternTime;
                    mapped=SternTime-age;
                }else if(home){
                    mapped=age<.345?ExitEnd-.39*age/.345:
                        age<3.185?4.695-age:
                        age<EnterBlack?1.51-.48*(age-3.185)/(EnterBlack-3.185):
                        age<EnterBlack+BlackHold?ExitBlack+EnterBlack+BlackHold-age:
                        ExitBlack*(EntryEnd-age)/(EntryEnd-EnterBlack-BlackHold);
                }else{
                    mapped=age<ExitBlack?EntryEnd-(EntryEnd-EnterBlack-BlackHold)*age/ExitBlack:
                        age<ExitBlack+BlackHold?EnterBlack+ExitBlack+BlackHold-age:
                        age<1.51?EnterBlack-(EnterBlack-3.185)*(age-ExitBlack-BlackHold)/.48:
                        age<4.35?4.695-age:.345*(ExitEnd-age)/.39;
                }
                departure=null;fromDeck=null;passDir=0;passageStart=-20;
                page=home?0:4;
                doorway=returnStart=-20;
                double stamp=now+delay-Math.Min(duration-delay-.04,Math.Max(0,mapped));
                turnUntil=stamp+duration;
                ResetCast();
                if(home){returnStart=stamp;DelayCast(turnUntil-now);}
                else doorway=stamp;
            }
            nextIdle=Math.Max(nextIdle,turnUntil+2);
            if(MotionStarted!=null)MotionStarted();
            Invalidate();
        }
        void CabinStage(){
            double t=RouteTime(doorway);
            if(SternOnly)SternView(false,t);
            else {ShipView(false,t);Blackout(t,EnterBlack);}
            if(Entering || Crossing || ChairExit)return;
            SceneShortcut(false);RoomArrows();
        }
        const double RoomWidth=326,RoomHeight=PetHeight;
    }
}
