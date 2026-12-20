using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        PuppetPose blendSource;
        double blendStart=-10,blendLength;
        internal PuppetPose EvaluatePose(){
            double time=Now;
            if(Carried && !Island)return HeldPose(time);
            if(ChairActive)return SeatPose(time);
            var p=FrontIdle(time);
            if(Landing && !Island && !InMotion && !HomeTouch)return LandPose(p,time);
            if(motion==Motion.Play)Gesture(p,act,Math.Max(0,GestureAge));
            if(blendSource!=null){
                if(time<blendStart || time>=blendStart+blendLength)blendSource=null;
                else p.Blend(blendSource,Ramp(time,blendStart,blendStart+blendLength));
            }
            return Respond(p,false);
        }
        void BlendFromCurrent(double duration){
            blendSource=EvaluatePose();ClearPat();
            blendStart=Now;blendLength=Math.Max(duration,Math.Abs(blendSource.X)*.007);
        }
        // Draw a fresh joint configuration at the current resolution. Only the
        // rigid illustrated pieces (shoes, hair locks, trim...) are cached.
        void DrawRig(PuppetPose p,double x,double y,double scale,bool remember){
            if(!remember && Travelling && !ChairExit)TurnStep(p,ref x,ref y);
            double origin=x+p.X*scale;
            double altitude=Math.Max(0,-Math.Max(p.LFoot.Y,p.RFoot.Y));
            At(origin,y,scale);
            // Statistics float beside the stage, so the contact shadow stays.
            {
                if(p.Seated>.001){
                    g.PushOpacity(p.Seated);
                    Oval(0,-70,44,6.3,"33322738");Oval(0,-70.7,29,4.8,"3A3C2940");
                    g.Pop();
                }
                g.PushOpacity((1-.55*Ease(altitude/30))*(1-.82*p.Worried)*(1-.80*p.Seated));
                double mid=(p.LFoot.X+p.RFoot.X)*.25;
                if(p.FrontRest)mid*=1-p.Walking;
                double contact=Math.Max(0,Math.Max(p.LFoot.Y,p.RFoot.Y));
                // As the first shoe reaches the sill the other is still
                // supporting the body on deck. Keep the shadow there.
                if(contact>0){
                    double foot=p.LFoot.Y>p.RFoot.Y?p.LFoot.X:p.RFoot.X;
                    mid+=(foot-mid)*Ramp(contact,0,6);
                }
                Oval(mid,contact-Math.Min(22.4,altitude)*((ChairActive || p.Seated>0)?1:0),32+4*p.Sit-.2*altitude-.5*contact,4,"50322736");
                g.Pop();
            }
            var parent=g;
            var body=new DrawingGroup();
            using(var local=body.Open()){
                g=local;
                try{DrawPose(p);}finally{g=parent;}
            }
            g.DrawDrawing(body);
            if(remember)RememberActor(body,p,origin,y,scale);
            if(p.Book>.001 || p.Rice>.001){
                PropArt(p);
                for(int side=-1;side<=1;side+=2){
                    // Only the knuckles wrap around the book or rice ball.
                    if(p.FrontRest)GestureSleeve(p,side,true);
                    else Fingers(p,side);
                }
            }
            DrawAccents(p);
            g.Pop();
        }
        void DrawPose(PuppetPose p){
            var head=Skull(p);
            if(p.FrontRest)FrontTail(p);
            else WhaleTail(p);
            // The fixed front rig uses the same head size at every heading.
            // FrontWeight only foreshortens parts of the costume.
            Pin(head.X,head.Y,p.FrontRest?.966:1,p.FrontRest?.98:1,p.Roll);
            HairBehind(p);
            if(p.FrontRest)FrontStrands(p);
            g.Pop();
            Stockings(p);
            int far=p.Walking>0?Math.Sign(p.Turn):0;
            if(far!=0 && !p.FrontRest){Sleeve(p,far,true);Fingers(p,far);}
            MaidDress(p);
            if(p.FrontRest){
                for(int s=-1;s<=1;s+=2)if(Sheltered(p,s))Strap(p,s);
            }else if(far!=0)Strap(p,far);
            // Relaxed sleeves go behind the curls. Only the lifted forearm
            // crosses in front of them, so the shoulder stays below the chin.
            bool left=p.FrontRest?!Sheltered(p,-1):far!=-1 && p.LFree>.90;
            bool right=p.FrontRest?!Sheltered(p,1):far!=1 && p.RFree>.90;
            if(left)FrontSleeve(p,-1);
            if(right)FrontSleeve(p,1);
            Pin(head.X,head.Y,p.FrontRest?1.016:1,p.FrontRest?1.006:1,p.Roll);
            Portrait(p);g.Pop();
            if(p.FrontRest){
                if(left)GestureSleeve(p,-1,false);
                if(right)GestureSleeve(p,1,false);
                return;
            }
            if(far!=1 && !right)Sleeve(p,1);
            if(far!=-1 && !left)Sleeve(p,-1);
            if(far!=1 && !right)Fingers(p,1);
            if(far!=-1 && !left)Fingers(p,-1);
        }
        void DrawAccents(PuppetPose p){
            EmoteDetails(p);
            DrawWorry(p);
            if(p.Startled>.001){
                var head=Skull(p);
                At(head.X+43,head.Y-32,p.Startled,-8);
                const string alert="M-2,-3 L-1,-10 M3,-1 L9,-7 M5,4 L12,3";
                Shape(alert,HairInk,4.15);Shape(alert,"FFE199",2.2);g.Pop();
            }
            if(p.Crumbs>.001){
                var m=MouthJoint(p);
                for(int i=-1;i<=1;i++)Grain(m.X+i*(4+9*p.Crumbs),m.Y+3+6*p.Crumbs,i*60,.67*p.Crumbs);
            }
            if(p.Notes>.001 || p.Zzz>.001){
                bool nap=p.Zzz>.001;
                double life=nap?2.23:1.07;
                for(int i=0;i<3;i++){
                    double u=(Now/life+i/3.0)%1;
                    double k=Pulse(u)*(nap?p.Zzz:p.Notes);
                    if(k<.001)continue;
                    At(p.Head.X+51+16*u+4*Math.Sin(u*6+i),p.Head.Y-6-50*u,.57+.55*u,Math.Sin(u*5+i)*11);
                    g.PushOpacity(Math.Min(1,k*1.6));
                    string path=nap?"M-5,-5 H5 L-5,5 H5":"M-3,4 V-7 Q0,-4 4,-4 L5,-1 M-3,4 A3,2 0 1 0 -9,4 A3,2 0 1 0 -3,4";
                    Shape(path,"293252",4.2);Shape(path,nap?"D2F9FF":Gold,2.15);
                    g.Pop();g.Pop();
                }
            }
        }
        internal void DrawShowcase(DrawingContext context){
            var prior=g;g=context;
            try{Character();}
            finally{g=prior;}
        }
    }
}
