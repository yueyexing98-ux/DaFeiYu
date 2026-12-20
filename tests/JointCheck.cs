using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pulse {
    partial class Face {
        // Run only by --motion-check. Measure the real curves and vector art,
        // including the turning wrists and every phase of the idle breath.
        static void VerifyJoint(bool ok,string label){
            if(!ok)throw new InvalidOperationException("Motion geometry: "+label);
        }
        sealed class OverlapProbe {
            const int Width=256,Height=140;
            readonly byte[] hair=new byte[4*Width*Height],cloth=new byte[4*Width*Height];
            readonly DrawingVisual sample=new DrawingVisual();
            readonly RenderTargetBitmap target=new RenderTargetBitmap(Width,Height,192,192,PixelFormats.Pbgra32);
            void Capture(Face actor,PuppetPose pose,bool head,byte[] pixels){
                var previous=actor.g;
                using(var dc=sample.RenderOpen()){
                    actor.g=dc;
                    try{
                        actor.At(64,104);
                        if(head){
                            Point at=Skull(pose);
                            actor.Pin(at.X,at.Y,1.016,1.006,pose.Roll);
                            actor.Portrait(pose);
                            dc.Pop();
                        }else for(int s=-1;s<=1;s+=2){
                            // Shoulder cloth can legitimately sit under the
                            // collar. Only test the elbow through the fingers.
                            Point elbow=BendElbow(pose,s),hand=pose.Wrist(s);
                            var probe=new LineGeometry(elbow,hand);
                            var cover=probe.GetWidenedPathGeometry(Stroke(Brushes.Black,12.0));
                            dc.PushClip(cover);
                            actor.FrontSleeve(pose,s);
                            dc.Pop();
                        }
                        dc.Pop();
                    }finally{actor.g=previous;}
                }
                target.Clear();target.Render(sample);target.CopyPixels(pixels,Width*4,0);
            }
            public int Overlap(Face actor,PuppetPose pose){
                Capture(actor,pose,true,hair);Capture(actor,pose,false,cloth);
                int n=0;
                for(int i=3;i<hair.Length;i+=4)if(hair[i]>96 && cloth[i]>96)n++;
                return n;
            }
        }
        static double ArmError(PuppetPose p){
            double drift=0;
            for(int side=-1;side<=1;side+=2){
                var elbow=BendElbow(p,side);
                drift=Math.Max(drift,Math.Max(Math.Abs((elbow-Shoulder(p,side)).Length-16.15),
                    Math.Abs((p.Wrist(side)-elbow).Length-15.45)));
            }
            return drift;
        }
        static void CheckDeparture(){
            // Interrupt every 60 Hz sample of the two strolls. Verify the
            // departure from the current stance without moving the camera.
            using(var checks=new StreamWriter("departure.csv")){
                checks.WriteLine("stroll,route,positions,samples,peak_slide_x,max_bone_error,peak_stride,peak_body_step");
                foreach(int dir in new[]{-1,1}){
                    foreach(string route in new[]{"cabin","sternL","sternR","roomL","roomR"}){
                        bool aisle=route=="cabin",room=route.StartsWith("room");
                        int sign=route.EndsWith("L")?-1:1;
                        int count=0,positions=0;
                        double drift=0,slide=0,span=0,delta=0;
                        for(int i=0;i<=336;i++){
                            double clock=i/60.0;
                            var from=FrontIdle(clock);
                            Stroll(from,clock*3.22/Whale.Duration("walk"),dir);
                            double last=from.X,lf=last+from.LFoot.X,rf=last+from.RFoot.X;
                            double distance=room?RoomWidth:SternDistance;
                            int steps=room?10:SternSteps(distance-sign*from.X);
                            double duration=aisle?ExitBlack:room?RoomWalk:SternTime;
                            positions++;
                            int frames=(int)Math.Ceiling(duration*60);
                            for(int j=0;j<=frames;j++){
                                double t=j/60.0;
                                var p=FrontIdle(clock+t);
                                if(aisle){
                                    if(MidWalk(from))TurnIntoAisle(p,from,t);
                                    else {
                                        ApproachViewer(p,(t-.09)/.76,10);
                                        BlendDeparture(p,from,Ramp(t,0,.32));
                                    }
                                }else{
                                    double phase=room?(t-.24)/(RoomWalk-.49)*steps:(t-.34)*steps/LateralTime;
                                    double face=room?Gate(t,.12,.61,RoomWalk-.58,RoomWalk-.105):Gate(t,.24,.72,2.92,3.36);
                                    double head=room?Gate(t,.065,.51,RoomWalk-.66,RoomWalk-.145):Gate(t,.18,.64,2.84,3.27);
                                    PassageStride(p,phase,sign,distance-sign*from.X,steps,face,head,face,0);
                                    p.X+=from.X;
                                    JoinPassage(p,from,sign,phase,t);
                                }
                                double left=p.X+p.LFoot.X,right=p.X+p.RFoot.X;
                                if(j==0)VerifyJoint(Math.Abs(left-lf)+Math.Abs(right-rf)<1e-5,"first frame "+route);
                                if(j==frames)VerifyJoint(Math.Abs(p.X-(aisle?0:distance*sign))<1e-6,"destination "+route);
                                slide=Math.Max(slide,Math.Min(Math.Abs(left-lf),Math.Abs(right-rf)));
                                drift=Math.Max(drift,ArmError(p));
                                span=Math.Max(span,Math.Abs(left-right));
                                delta=Math.Max(delta,Math.Abs(p.X-last));
                                lf=left;rf=right;last=p.X;count++;
                            }
                        }
                        checks.WriteLine(string.Format(CultureInfo.InvariantCulture,
                            "{0},{1},{2},{3},{4:G4},{5:G4},{6:F2},{7:F2}",dir,route,positions,count,slide,drift,span,delta));
                        checks.Flush();
                        VerifyJoint(slide<1e-6 && drift<1e-6 && delta<4.6 && span<43,"interrupted walk "+route);
                    }
                }
            }
        }
        internal void CheckJoints(){
            CheckDeparture();
            var probe=new OverlapProbe();
            using(var checks=new StreamWriter("joints.csv")){
                checks.WriteLine("action,samples,max_bone_error,max_elbow_delta,minimum_hand_spacing,overlap_frames,peak_overlap_pixels,max_slide");
                foreach(string name in new[]{"tail-sway","hum","stretch"}){
                    int frames=0,failed=0,peak=0;
                    double spacing=100,delta=0,drift=0;
                    for(int start=0;start<7;start++){
                        PuppetPose last=null;
                        for(int i=0;i<60*Whale.Duration(name);i++){
                            double t=i/60.0;
                            SampleTime=start+t;
                            var p=FrontIdle(start+t);
                            Gesture(p,name,t);
                            for(int s=-1;s<=1;s+=2){
                                Point root=Shoulder(p,s),elbow=BendElbow(p,s);
                                Vector upper=elbow-root,lower=p.Wrist(s)-elbow;
                                drift=Math.Max(drift,Math.Max(Math.Abs(upper.Length-16.15),Math.Abs(lower.Length-15.45)));
                                if(last!=null)delta=Math.Max(delta,(elbow-BendElbow(last,s)).Length);
                                VerifyJoint(upper.X*s>0 && Math.Abs(Vector.AngleBetween(upper,lower))<149,
                                    name+" bent into torso at "+t);
                            }
                            spacing=Math.Min(spacing,(p.Left-p.Right).Length);
                            int hit=probe.Overlap(this,p);
                            if(hit>0)failed++;
                            peak=Math.Max(peak,hit);frames++;last=p;
                        }
                    }
                    checks.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "{0},{1},{2:G4},{3:F4},{4:F4},{5},{6},",name,frames,drift,delta,spacing,failed,peak));
                    checks.Flush();
                    VerifyJoint(drift<1e-6 && delta<1.32 && spacing>9,name+" arm continuity");
                    VerifyJoint(failed==0,name+" front hair crossed elbow or wrist");
                }
                foreach(int dir in new[]{-1,1}){
                    for(int i=0;i<=5600;i++){
                        double age=i*.001;
                        var p=FrontIdle(age);
                        double idle=p.Smile;
                        Stroll(p,age*3.22/Whale.Duration("walk"),dir);
                        VerifyJoint(p.Smile==idle && p.Mouth==0 && p.Blush==0 && p.Wink==0,
                            "unrequested expression on turn");
                    }
                    checks.WriteLine("stroll"+dir+",5601,,,,,,");
                    foreach(string route in new[]{"deck","room","stern","aisle"}){
                        bool room=route=="room",aisle=route=="aisle";
                        int steps=room?10:DeckSteps;
                        double distance=room?RoomWidth:route=="deck"?Journey:SternDistance;
                        double sill=route=="deck" && dir<0?16:0;
                        double slip=0,drift=0;
                        Point left=new Point(),right=left;
                        const int samples=4096;
                        for(int k=0;k<=samples;k++){
                            double u=k/(double)samples;
                            var p=FrontIdle(4*u);
                            double y=aisle?ApproachViewer(p,u,dir>0?10:12):
                                -PassageStride(p,u*steps,dir,distance,steps,
                                    Gate(u,0,.17,.84,1),Gate(u,0,.13,.82,1),Gate(u,.02,.2,.89,1),sill);
                            Point a=p.LFoot+new Vector(p.X,y),b=p.RFoot+new Vector(p.X,y);
                            if(k>0)slip=Math.Max(slip,Math.Min((a-left).Length,(b-right).Length));
                            left=a;right=b;
                            for(int s=-1;s<=1;s+=2){
                                var elbow=BendElbow(p,s);
                                drift=Math.Max(drift,Math.Max(Math.Abs((elbow-Shoulder(p,s)).Length-16.15),
                                    Math.Abs((p.Wrist(s)-elbow).Length-15.45)));
                            }
                        }
                        checks.WriteLine(string.Format(CultureInfo.InvariantCulture,
                            "{0}{1},{2},{3:G4},,,,,{4:G4}",route,dir,samples+1,drift,slip));
                        VerifyJoint(slip<1e-6 && drift<1e-6,"shoe drift or arm stretch on "+route+" "+dir);
                        if(!aisle)VerifyJoint(Math.Abs(left.X+Stance-dir*distance)<1e-6 &&
                            Math.Abs(right.X-Stance-dir*distance)<1e-6 && Math.Abs(left.Y+sill)<1e-6 &&
                            Math.Abs(right.Y+sill)<1e-6,"closing stance on "+route);
                    }
                }
            }
        }
    }
}
