using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        const double CabinWall=80,ThresholdX=CabinWall+218,Journey=DeckOffset+AnglerX-ThresholdX;
        const double LateralTime=2.84;
        const int DeckSteps=8;
        static double PassageStride(PuppetPose p,double phase,int dir,double distance,int count,
                                    double face,double look,double trail,double stair){
            phase=Math.Max(0,Math.Min(count,phase));
            double center=Advance(phase,distance,count);
            p.GazeX+=look*(.85*dir-p.GazeX);
            p.GazeY+=.15*face;
            return WalkingCycle(p,phase,dir,distance,count,center,dir*face,dir*look,
                                dir*trail,stair);
        }

        // Two short steps towards the camera. A shoe stays on the old
        // floor until it lifts. Keep the weight between the contacts so
        // the knee never has to reach through the hem to meet the ground.
        internal static double ApproachViewer(PuppetPose p,double u,double depth){
            u=ClothClamp(u);
            double a=Ramp(u,.046,.486),b=Ramp(u,.547,.976);
            double lf=Beat(u,.008,.24,.50),rf=Beat(u,.501,.731,.998);
            double centre=depth*(a+b)*.5;
            p.LFoot.Y=depth*a-centre-5.7*lf;p.RFoot.Y=depth*b-centre-5.3*rf;
            p.LShoe=-3*lf;p.RShoe=3*rf;
            double weight=lf-rf;
            p.MoveBody(1.52*weight,-1.43*(lf+rf));
            p.Tilt(-.63*weight,.35*(lf+rf),-.94*weight);
            p.Sway-=1.89*weight;p.Tuft+=3.79*weight;
            p.Tail+=.19*weight;p.Skirt-=1.66*weight;
            double amount=lf+rf;
            for(int s=-1;s<=1;s+=2){
                Vector upper=s<0?p.LUpper:p.RUpper;
                Vector lower=p.Wrist(s)-Shoulder(p,s)-upper;
                double a1=Math.Atan2(upper.X,upper.Y)-.059*weight;
                double a2=Math.Atan2(lower.X,lower.Y)-.133*weight-s*.048*amount;
                upper=new Vector(Math.Sin(a1),Math.Cos(a1))*upper.Length;
                lower=new Vector(Math.Sin(a2),Math.Cos(a2))*lower.Length;
                Point wrist=Shoulder(p,s)+upper+lower;
                if(s<0){p.LUpper=upper;p.Left=wrist;}
                else {p.RUpper=upper;p.Right=wrist;}
            }
            return centre;
        }
        // A walk can be interrupted on either support foot. Keep its last
        // visible pose just for this journey, never for a later room change.
        PuppetPose departure;
        void StartDeparture(){
            bool active=InMotion || HomeTouch || (blendSource!=null && Now<blendStart+blendLength);
            departure=active || RoomStand!=0?EvaluatePose():null;
            if(departure!=null)departure.X+=RoomStand;
            EndTrial();
            blendSource=null;
        }
        static bool MidWalk(PuppetPose p){
            return p!=null && (Math.Abs(p.X)>.001 || p.Walking>.001);
        }
        // Turning through the front view cancels the two signed headings.
        // Rotate a free arm about each joint: interpolating wrist coordinates
        // would shorten it while a stretch relaxes into the walking pose.
        static Vector RotateLink(Vector source,Vector target,double k){
            double phi=Math.Atan2(source.Y,source.X)+k*Vector.AngleBetween(source,target)*Math.PI/180;
            return new Vector(Math.Cos(phi),Math.Sin(phi))*(source.Length+(target.Length-source.Length)*k);
        }
        static void BlendDeparture(PuppetPose pose,PuppetPose from,double k){
            if(k>=1)return;
            double a=from.Walking*Math.Sign(from.Turn),b=pose.Walking*Math.Sign(pose.Turn);
            Vector l=pose.LUpper,r=pose.RUpper;
            Vector foreL=pose.Left-Shoulder(pose,-1)-l,foreR=pose.Right-Shoulder(pose,1)-r;
            pose.Blend(from,k);
            pose.Walking=Math.Abs(a+(b-a)*k);
            for(int s=-1;s<=1;s+=2){
                if(from.Walking+from.Free(s)<.99999)continue;
                Vector upper=s<0?from.LUpper:from.RUpper;
                Vector fore=from.Wrist(s)-Shoulder(from,s)-upper;
                upper=RotateLink(upper,s<0?l:r,k);
                fore=RotateLink(fore,s<0?foreL:foreR,k);
                Point wrist=Shoulder(pose,s)+upper+fore;
                if(s<0){pose.LUpper=upper;pose.Left=wrist;pose.LFree=1-pose.Walking;}
                else {pose.RUpper=upper;pose.Right=wrist;pose.RFree=1-pose.Walking;}
            }
        }

        // Preserve the support in ship coordinates. The new gait takes over
        // each ankle separately, and only when its shoe leaves the floor.
        static void JoinPassage(PuppetPose p,PuppetPose from,int dir,double phase,double t){
            if(from==null)return;
            double x=p.X;
            Point lf=p.LFoot,rf=p.RFoot;
            double ls=p.LShoe,rs=p.RShoe;
            BlendDeparture(p,from,Ramp(t,0,.32+.14*from.Sit));
            p.X=x;
            for(int s=-1;s<=1;s+=2){
                // If the supporting ankle was behind the body at the click,
                // set it down in the new direction during the preparation.
                // Otherwise the first full stride would span both steps.
                bool pivot=s==dir;
                double placed=1-Ramp(t,.008,pivot?.215:.079);
                double shift=from.Foot(s).X-s*Stance;
                double tap=pivot?Ramp(Math.Abs(shift),0,16)*Beat(t,.072,.147,.236):0;
                double carry=pivot?Ramp(t,.086,.223):Ramp(phase,.078,.941);
                Point foot=s<0?lf:rf;
                foot.X+=shift*(1-carry);
                foot.Y+=from.Foot(s).Y*placed-4.8*tap;
                double angle=(s<0?ls:rs)+from.Shoe(s)*placed+5*dir*tap;
                if(s<0){p.LFoot=foot;p.LShoe=angle;}
                else {p.RFoot=foot;p.RShoe=angle;}
            }
        }
        // Entering the aisle from a stroll: a small pivot near the edge
        // followed by two diagonal steps. Only a moving sole interpolates
        // between floor positions. The centroid carries the torso and head.
        internal static double TurnIntoAisle(PuppetPose p,PuppetPose from,double t){
            int sign=from.X<0?-1:1,inner=-sign;
            double x=Math.Abs(from.X);
            bool wide=x>21;
            double start=wide?.273:.114;
            double mid=wide?.556:.474;
            double a=wide?Ramp(t,.042,.244):0;
            double b=Ramp(t,start+.018,mid-.025),c=Ramp(t,mid+.02,.857);
            double h1=wide?Beat(t,.024,.128,.26):0;
            double h2=Beat(t,start,mid-.15,mid-.002),h3=Beat(t,mid+.002,(mid+.856)*.5,.878);
            double phase=wide?(t<=start?1+ClothClamp((t-.024)/(start-.024)):
                t<=mid?2+ClothClamp((t-start)/(mid-start)):3+ClothClamp((t-mid)/(.878-mid))):0;
            // Turn the shoulders and trailing hair with the same walk cycle
            // as on deck. At short range only the front approach is needed.
            if(wide){
                double amt=.44+.43*Ramp(x,21,60);
                double face=amt*Gate(t,.09,.371,.552,.844);
                double look=amt*Gate(t,.04,.34,.50,.797);
                double tail=amt*Gate(t,.147,.387,.624,.888);
                PassageStride(p,phase,inner,StrollDistance,4,face,look,tail,0);
            }else ApproachViewer(p,(t-.088)/.79,10);
            BlendDeparture(p,from,Ramp(t,0,.319));
            // The more distant leg crosses behind the near one only in
            // three-quarter view. The two soles finish on the aisle line.
            int first=wide?sign:inner;
            Point u=from.Foot(first)+new Vector(from.X,0);
            Point v=from.Foot(-first)+new Vector(from.X,0);
            double settle=1-Ramp(t,0,.151);
            double bias=from.X-(u.X+v.X)*.5;
            double pivot=sign*(x*.625-3.5);
            double ux=u.X+(first*Stance-u.X)*b;
            double vx=v.X+(pivot-v.X)*a;
            vx+=(-first*Stance-vx)*c;
            double uy=10*b,vy=wide?3*a:0;
            vy+=(10-vy)*c;
            p.X=(ux+vx)*.5+bias*(1-Ramp(t,0,mid));
            double depth=(uy+vy)*.5;
            for(int s=-1;s<=1;s+=2){
                var foot=s==first?new Point(ux-p.X,uy-depth-7.2*h2):
                    new Point(vx-p.X,vy-depth-5.7*h1-6.2*h3);
                foot.Y+=from.Foot(s).Y*settle;
                double shoe=from.Shoe(s)*settle+s*(s==first?6*h2:4*h1+5*h3);
                if(s<0){p.LFoot=foot;p.LShoe=shoe;}
                else {p.RFoot=foot;p.RShoe=shoe;}
            }
            return depth;
        }
        void LeaveRug(double t){
            var p=FrontIdle(Now);
            double go=Gate(t,0,.27,.78,.97);
            p.GazeX*=1-go;p.GazeY+=.17*go;
            p.Pitch+=.21*Beat(t,.035,.143,.31);
            double depth;
            if(MidWalk(departure))depth=TurnIntoAisle(p,departure,t);
            else {
                double rest=departure==null?0:.16*departure.Sit;
                depth=ApproachViewer(p,(t-.09-rest)/(.76-rest),10);
                if(departure!=null){
                    double k=Ramp(t,0,.32+rest);
                    BlendDeparture(p,departure,k);depth*=k;
                }
            }
            DrawRig(p,163,FootY+depth,1,false);
        }
        void ArriveHome(double t){
            var p=FrontIdle(Now);
            double ease=Beat(t,.023,.26,.59);
            p.MoveBody(0,1.91*ease);p.Tilt(.8*ease,.43*ease,-2.55*ease);
            p.GazeY+=.16*ease;
            p.TailBend+=.37*ease;p.Tuft-=5.4*ease;
            p.X=RoomStand;
            DrawRig(p,163,FootY,1,false);
        }

        void DeckView(bool outward,double t){
            double start=outward?1.51:.345;
            double phase=(t-start)*DeckSteps/LateralTime;
            double end=start+LateralTime;
            double face=outward?Ramp(t,1.39,1.97):Ramp(t,.234,.75);
            double look=outward?Ramp(t,1.34,1.86):Ramp(t,.198,.686);
            double tail=outward?Ramp(t,1.5,2.06):Ramp(t,.33,.875);
            int dir=outward?1:-1;
            var pose=FrontIdle(Now);
            double rise=PassageStride(pose,phase,dir,Journey,DeckSteps,face,look,tail,outward?0:16);
            if(outward && t<start)rise=12-ApproachViewer(pose,(t-ExitBlack-BlackHold)/.48,12);
            double dist=outward?Journey-pose.X:-pose.X;
            pose.X=0;
            double u=dist/Journey;
            double camera=DeckOffset-(Journey+17)*u+18*Math.Sin(Math.PI*u);
            double actor=DeckOffset+AnglerX-dist-camera;
            double open=Ramp(u,.45,.79);
            g.PushTransform(new TranslateTransform(-camera,0));
            Hull();
            if(camera+RoomWidth>DeckOffset-4)RiceBucket(DeckOffset);
            if(camera<326+CabinWall){
                g.PushTransform(new TranslateTransform(CabinWall,0));
                ShipDoor(open);g.Pop();
            }
            g.Pop();
            double ready=outward?Beat(t,end-.13,end+.04,ExitEnd):Beat(t,.04,.28,.54);
            pose.MoveBody(0,1.73*ready);
            pose.Pitch+=.19*ready;
            if(!outward){
                double duck=Beat(t,2.69,3.14,3.43);
                pose.Tilt(-.82*duck,1.36*duck,-1.53*duck);
                pose.GazeY+=.37*duck;
            }
            DrawDockPose(pose,actor,rise,t,outward,ExitEnd);
            if(camera+RoomWidth>DeckOffset+34)DrawCreel(DeckOffset-camera,false);
            AutomaticRods(DeckOffset-camera);
        }
        PuppetPose fromDeck;
        void DrawDockPose(PuppetPose pose,double actor,double rise,double t,bool outward,double duration){
            double dock=outward?Ramp(t,duration-.389,duration):1-Ramp(t,0,.32);
            double wave=Wave(Now),angle=(-27+Wave(Now-.24)*.72)*Math.PI/180;
            double bend=14+wave*.65;
            if(dock>0){
                var fishing=!outward && fromDeck!=null?fromDeck:Angling(Now,0,Pulse((Now%4.83-4.61)/.19),0,0,0,angle,bend,114);
                if(fishing.RodHold<=0 && MidWalk(fishing))BlendDeparture(pose,fishing,1-dock);
                else BlendRod(pose,fishing,dock);
            }
            DrawRig(pose,actor,FootY-rise,1,false);
            double tackle=outward?Ramp(t,duration-.166,duration):1-Ramp(t,0,.134);
            if(!outward)tackle*=stowedAlpha;
            if(tackle>0){
                var hand=pose.Left+new Vector(actor,FootY-rise);
                double water=Waterline+wave*.62;
                var bob=new Point(263+FloatDrift(Now),water-3.1+.27*Math.Sin(Now*2.55-.77));
                g.PushOpacity(tackle);
                var tip=hand+new Vector(114*Math.Cos(angle),114*Math.Sin(angle));
                bool ready=outward && cast==Cast.Wait && elapsed<=0;
                double tilt=double.NaN;
                if(ready)bob=CastFloat(0,tip,bob,out tilt);
                Tackle(hand,tip,bob,water,bend,0,-1,-1,ready,1,pose,tilt);
                g.Pop();
            }
        }
        void ChangeHull(){ResetRooms();page=0;returnStart=-10;doorway=-10;ClearTools();Invalidate();}
    }
}
