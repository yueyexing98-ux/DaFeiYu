using System;
using System.Windows;
using System.Windows.Media;
#if !PORTABLE
using Tray=System.Windows.Forms;
#endif

namespace Pulse {
    partial class Face {
        enum Shelter { None, Waiting, Tucking, Hidden, Held, Returning }
        Shelter shelter;
        // ±1 left / right, ±2 top / bottom. Positions are always in stage units.
        int edgeSide;
        double edgeStarted,edgeSince,edgeDuration,edgeFrom,edgeTarget,nearAt=-20,nearStart,nearTarget,edgeGrace;
        internal bool EdgeSheltered {get{return shelter!=Shelter.None;}}
        internal bool MovingEdge {get{return shelter==Shelter.Waiting || edgeDuration>0 || Now-nearAt<.31;}}
        internal bool VerticalEdge {get{return Math.Abs(edgeSide)==2;}}
        internal double EdgeShift {get;private set;}
        internal bool EdgeHeld {get{return shelter==Shelter.Held;}}
        internal bool HiddenPet {get{return shelter==Shelter.Hidden;}}
        internal bool WatchEdge {get{return !EdgeSheltered && CanShelter && !Carried && !Landing &&
            !HomeTouch && (!InMotion || act=="walk") && Now>edgeGrace;}}
        internal Rect EdgeBounds {
            get{
                if(actorImage==null)return Rect.Empty;
                var bounds=actorImage.Bounds;
                bounds.Scale(actorScale,actorScale);
                bounds.Offset(actorX,actorY);
                if(MirroredPet)bounds.X=2*PetAxis-bounds.Right;
                return bounds;
            }
        }
        double HideDistance {
            get{
                double scale=PetBox.Width/SpriteSize;
                double middle=Mini?87:163;
                if(VerticalEdge)return edgeSide<0?(Mini?131:FootY)+14*scale:
                    StageSize.Height-(Mini?131:FootY)+196*scale;
                return (edgeSide<0?middle:StageSize.Width-middle)+84*scale;
            }
        }
        double EdgeY {get{return EdgeSheltered && VerticalEdge?EdgeShift:0;}}
        double CurlSize {get{return Math.Max(Mini?.84:1.17,1.05*controlZoom);}}
        Point CurlCenter {
            get{
                double pad=13*CurlSize;
                return VerticalEdge?new Point(Mini?87:163,edgeSide<0?pad:StageSize.Height-pad):
                    new Point(edgeSide<0?pad:StageSize.Width-pad,Mini?69:127);
            }
        }
        double CurlAmount {get{return Ramp(Math.Abs(EdgeShift),HideDistance-(Mini?24:41),HideDistance-1);}}
        double EdgeHint {get{return nearStart+(nearTarget-nearStart)*Ramp(Now,nearAt,nearAt+.29);}}
        internal bool CurlGrip(Point point){
            if(!EdgeSheltered || CurlAmount<.08)return false;
            Vector v=point-CurlCenter;
            return Math.Abs(v.X)<17*CurlSize && Math.Abs(v.Y)<16*CurlSize;
        }
        internal bool MouseNearCurl(Point point){
            return HiddenPet && (point-CurlCenter).Length<(nearTarget>0?91:77)*controlZoom;
        }
        bool CanShelter {get{return !Island && !PanelOpen && !Details && SideSource.IsEmpty;}}
        internal void ArmEdge(int side,double overshoot){
            ForgetEdge();
            if(side==0 || !CanShelter || Napping || Reading || ClosingBook || Waking)return;
            if(InMotion)EndTrial();else ClearPat();
            edgeSide=side;
            shelter=Shelter.Waiting;
            EdgeShift=Math.Sign(side)*Math.Min(HideDistance,Math.Max(0,overshoot));
            edgeStarted=edgeSince=Now;
            Invalidate();
        }
        internal void ForgetEdge(){
            if(!EdgeSheltered)return;
            EdgeShift=edgeDuration=nearTarget=nearStart=0;
            nearAt=-20;edgeSide=0;
            shelter=Shelter.None;edgeGrace=Now+3;
            ScheduleIdle();Invalidate();
        }
        void SlideEdge(Shelter state,double distance,double duration){
            shelter=state;
            edgeFrom=EdgeShift;edgeTarget=Math.Sign(edgeSide)*distance;
            edgeSince=Now;edgeDuration=duration;
        }
        internal void StepEdge(){
            if(!EdgeSheltered)return;
            if(!CanShelter || InMotion){ForgetEdge();return;}
            if(shelter==Shelter.Waiting && Now-edgeSince>=.78)
                SlideEdge(Shelter.Tucking,HideDistance,.82);
            if(edgeDuration<=0)return;
            double u=(Now-edgeSince)/edgeDuration;
            EdgeShift=edgeFrom+(edgeTarget-edgeFrom)*Ease(u);
            if(u>=1){
                edgeDuration=0;
                if(shelter==Shelter.Returning)ForgetEdge();
                else if(shelter==Shelter.Tucking)shelter=Shelter.Hidden;
            }
            Invalidate();
        }
        internal void PeekEdge(bool hover){
            double target=hover && HiddenPet?1:0;
            if(target==nearTarget)return;
            nearStart=EdgeHint;nearAt=Now;nearTarget=target;Invalidate();
        }
        internal void HoldEdge(){
            PeekEdge(false);
            shelter=Shelter.Held;
            edgeFrom=EdgeShift;edgeDuration=0;
        }
        internal double PullEdge(double dx){
            int sign=Math.Sign(edgeSide);
            double wanted=sign*(edgeFrom+dx);
            // Ease the first part of the pull: retrieve the head first, then
            // let the pointer hold it one-to-one for the rest of the travel.
            double tuck=Math.Max(0,Math.Abs(edgeFrom)-HideDistance+(VerticalEdge?50:74));
            wanted-=tuck*Ramp(-sign*dx,0,Mini?32:58);
            EdgeShift=sign*Math.Max(0,Math.Min(HideDistance,wanted));
            Invalidate();
            return wanted;
        }
        internal void ShowFromEdge(){
            PeekEdge(false);
            if(EdgeSheltered)SlideEdge(Shelter.Returning,0,.58);
        }
        void ApplyEdgePose(PuppetPose p){
            if(!EdgeSheltered || Island || EdgeShift==0 || VerticalEdge)return;
            double scale=PetBox.Width/SpriteSize;
            double direction=MirroredPet?-1:1;
            double side=Math.Sign(EdgeShift)*direction;
            double t=ClothClamp(Math.Abs(EdgeShift)/HideDistance);
            double lean=Ramp(t,.12,.81)*Ramp(Now-edgeStarted,.455,.95)*(1-p.Worried);
            p.X+=direction*EdgeShift/scale;
            p.Roll-=side*lean*13;p.Yaw-=side*lean*.32;
            p.GazeX+=(-side*.68-p.GazeX)*lean;
            p.Tilt(-side*3.4*lean,1.1*lean,0);
            p.Sway+=side*4*lean;p.Tuft-=side*7*lean;
            p.Smile+=.26*lean;p.Blush+=.35*lean;
            double step=edgeDuration>0 && Math.Abs(edgeFrom-edgeTarget)>45?
                Math.Sin(2*Math.PI*Ramp(Now-edgeSince,0,edgeDuration)):0;
            p.LFoot.Y-=5*Math.Max(0,step);p.RFoot.Y+=5*Math.Min(0,step);
            p.MoveBody(0,-2.1*step*step);
        }
        void EdgeCurl(){
            if(!EdgeSheltered || CurlAmount<.001)return;
            var pos=CurlCenter;
            double k=CurlAmount,hint=EdgeHint;
            double z=CurlSize*(1+.073*hint);
            int sign=Math.Sign(edgeSide);
            double inward=VerticalEdge?0:-sign;
            double bob=2.7*Math.Sin(Now*2.8)+hint*4*Math.Sin(Now*6);
            if(plume==null)plume=Cel(()=>TurningCurl(1));
            double rot=VerticalEdge?(sign<0?180:0):sign*(-64);
            if(HiddenPet)Box(pos.X-16*CurlSize,pos.Y-15*CurlSize,
                32*CurlSize,30*CurlSize,9,B("01000000"));
            At(pos.X,pos.Y,k*z,rot);
            At(14,13,1,bob);
            // Same drawn lock as the character. A fine pale rim makes it
            // legible against a dark desktop without a permanent button.
            if(curlRim==null){curlRim=StrandLayer(1,0,1,-1,1);curlRim.Freeze();}
            g.DrawGeometry(null,Stroke(B("A9E7F9FF"),2.76),curlRim);
            g.DrawDrawing(plume);g.Pop();g.Pop();
            if(hint<.002 || shelter==Shelter.Held)return;
            double x=pos.X+inward*((Mini?65:78)+5*hint)*controlZoom;
            double y=pos.Y-(VerticalEdge?sign*(37+3*hint)*controlZoom:0);
            double width=Mini?97:123;
            x=Math.Max(width*.5*controlZoom+1,Math.Min(StageSize.Width-width*.5*controlZoom-1,x));
            g.PushOpacity(k*hint);
            At(x,y,controlZoom);
            Plate(1,new Rect(-width*.5,-15,width,30),13.5);
            double a=(VerticalEdge?1:-sign)*(width*.5-14);
            if(VerticalEdge){
                double sy=-sign;
                Pin(a,0,1,sy);
                Shape("M-4,0 L0,4 L4,0 M0,-5 V4",UiSea,1.85);g.Pop();
            }else Emblem(sign<0?Symbol.Next:Symbol.Previous,a,0,15);
            Text(Mini?"拖出大肥鱼":"按住拖出大肥鱼",a>0?-8:8,0,Mini?11.7:11.35,UiInk,medium,.5);
            g.Pop();g.Pop();
        }
        static Geometry curlRim;
    }
    partial class Widget {
        Point edgeGrab;
        bool draggingPet;
        double lastPull;

        static int NearbyEdge(Rect area,Rect figure){
            if(figure.IsEmpty || area.Width<=figure.Width || area.Height<=figure.Height)return 0;
            double left=figure.Left-area.Left,right=area.Right-figure.Right;
            double top=figure.Top-area.Top,bottom=area.Bottom-figure.Bottom;
            double x=Math.Min(left,right),y=Math.Min(top,bottom);
            if(Math.Min(x,y)>18)return 0;
            return x<=y?(left<right?-1:1):(top<bottom?-2:2);
        }
        DateTime nextEdgeCheck;
        void ObserveEdge(){
            if(face.Island || held.HasValue || draggingPet || face.EdgeHeld || !IsLoaded)return;
            if(face.HiddenPet){
                // A click-through desktop never receives ordinary mouse moves
                // near the grip. Query position only while she is tucked away.
#if PORTABLE
                var local=DesktopPointer();
#else
                var pt=Tray.Control.MousePosition;
                var local=face.PointFromScreen(new Point(pt.X,pt.Y));
#endif
                UpdatePeek(face.MouseNearCurl(face.StagePoint(local)));
                return;
            }
            if(face.WatchEdge && (face.CurrentAction=="walk" || DateTime.UtcNow>=nextEdgeCheck)){
                nextEdgeCheck=DateTime.UtcNow.AddMilliseconds(680);
                SnapToEdge(false);
            }
        }
        void DragPet(Vector delta){
            if(!draggingPet){
                face.PickUpPet(held);
                if(!face.Carried)return;
                double dx=face.CenterHeldPet();
                if(held.HasValue)held=held.Value-new Vector(dx,0);
                Left+=dx*displayScale;
            }
            face.TugPet(delta);draggingPet=true;
            Left+=delta.X*displayScale;
            Top+=delta.Y*displayScale;
        }
        void DropPet(){
            draggingPet=false;held=null;releaseTarget="";
            face.PutDownPet();
            if(IsMouseCaptured)ReleaseMouseCapture();
            SnapToEdge(true);SavePrefs();
        }
        void SnapToEdge(bool drop){
            var dropped=ScenePosition;
            var body=face.EdgeBounds;
            if(!body.IsEmpty){
                body.Scale(displayScale,displayScale);
                body.Offset(dropped.X,dropped.Y);
            }
            var area=WorkArea();
            int side=NearbyEdge(area,body);
            if(drop)Fit();
            if(side==0 || area.Width<=Width || area.Height<=Height)return;
            bool vertical=Math.Abs(side)==2;
            double target=vertical?(side<0?area.Top:area.Bottom-Height):(side<0?area.Left:area.Right-Width);
            double excess=Math.Sign(side)*((vertical?dropped.Y:dropped.X)-target)/displayScale;
            face.ArmEdge(side,excess);
            if(!face.EdgeSheltered)return;
            if(vertical)Top=target;else Left=target;
            FollowMotion(IsVisible);
            if(!drop)SavePrefs();
        }
        void UpdatePeek(bool hover){
            if(!face.EdgeSheltered)return;
            face.PeekEdge(hover);
            if(face.MovingEdge)FollowMotion(IsVisible);
        }
        void PullFromEdge(Point p){
            Vector delta=p-edgeGrab;
            if(delta.Length<=3 && !face.Carried)return;
            if(!face.Carried){lastPull=0;face.PickUpPet(edgeGrab);}
            bool vertical=face.VerticalEdge;
            double pull=vertical?delta.Y:delta.X;
            if(vertical)Left+=delta.X*displayScale;else Top+=delta.Y*displayScale;
            face.TugPet(vertical?new Vector(delta.X,pull-lastPull):new Vector(pull-lastPull,delta.Y));
            lastPull=pull;
            double remaining=face.PullEdge(pull);
            if(remaining>0)return;
            // Consume any travel past the edge in this same mouse event.
            // Otherwise a quick pull would lose its last few centimetres.
            double extra=-Math.Sign(pull)*remaining;
            if(vertical)Top+=extra*displayScale;else Left+=extra*displayScale;
            face.ForgetEdge();
            held=vertical?new Point(edgeGrab.X,p.Y-extra):new Point(p.X-extra,edgeGrab.Y);
            draggingPet=true;
        }
        void ReleaseEdge(){
            if(face.EdgeHeld){face.PutDownPet();Fit();SavePrefs();}
            face.ShowFromEdge();
            if(IsMouseCaptured)ReleaseMouseCapture();
            FollowMotion(IsVisible);
        }
    }
}
