using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace Pulse {
    partial class Program {
        // Wall-clock pacing for daily life, independent of render frequency.
        static readonly Dictionary<string,int> expectedMs=new Dictionary<string,int>{
            {"wave",2270},{"walk",5600},{"stretch",3450},{"hum",8400},
            {"tail-sway",2880},{"think",4250},{"dictionary",26000},
            {"sleep",3856},{"wake",2037},{"jump",1800},{"meal-break",2640}
        };
        static void CheckTimelines(){
            foreach(var pair in expectedMs){
                string name=pair.Key;
                Require(Math.Abs(Whale.Duration(name)*1000-pair.Value)<.0001,"scheduled duration "+name);
            }
            foreach(string resource in typeof(Face).Assembly.GetManifestResourceNames())
                Require(resource!="clips" && !resource.StartsWith("sprite-") && !resource.StartsWith("strip-"),"no imported animation "+resource);
            var actor=new Face(new Fishery(Path.Combine(Path.GetTempPath(),"puppet-sample-"+Guid.NewGuid().ToString("N")))){SampleTime=0};
            CheckFrontMotion(actor);
            foreach(var pair in expectedMs){
                string name=pair.Key;
                actor.SampleTime=0;actor.EndTrial();
                if(name=="wake"){actor.Play("nap");actor.SampleTime=5;actor.Wake();}
                else actor.PlayClip(name=="sleep"?"nap":name);
                double start=actor.SampleTime.Value;
                PuppetPose previous=actor.EvaluatePose();
                for(int i=1;i<=pair.Value;i+=5){
                    actor.SampleTime=start+i*.001;
                    var pose=actor.EvaluatePose();
                    Require(Math.Abs(pose.X-previous.X)<2 && (pose.Head-previous.Head).Length<4
                        && (pose.Left-previous.Left).Length<7 && (pose.Right-previous.Right).Length<7,
                        "joint discontinuity "+name+" at "+i);
                    Require(pose.LFoot.Y<=.001 && pose.RFoot.Y<=.001,"ground penetration "+name);
                    CheckForearms(previous,pose,name);
                    if(name=="walk"){
                        // The wrists must stay on their own sides of the dress.
                        // Previously they met at the middle every other step.
                        // Side-on, the nearer fist projects toward the centre
                        // line. Leave room for the full width of the closed hand.
                        Require(pose.Left.X<pose.Chest.X && pose.Right.X>pose.Chest.X &&
                            pose.Right.X-pose.Left.X>16,"walking wrists too close at "+i);
                        var travel=new Vector(pose.X-previous.X,0);
                        double slideL=(pose.LFoot-previous.LFoot+travel).Length;
                        double slideR=(pose.RFoot-previous.RFoot+travel).Length;
                        Require(Math.Min(slideL,slideR)<1e-6,"no planted foot at "+i);
                        Require(Math.Abs(pose.X)<=Face.StrollDistance,"stroll path at "+i);
                        foreach(int side in new[]{-1,1}){
                            var upper=side<0?pose.LUpper:pose.RUpper;
                            Require(Math.Abs(upper.Length-16.15)<1e-6,"stroll upper arm length at "+i);
                        }
                    }
                    previous=pose;
                }
                if(name!="sleep"){
                    Require((previous.Hip-new Point(0,-58)).Length<1 && Math.Abs(previous.X)<.1 &&
                        Math.Abs(previous.LFoot.Y)+Math.Abs(previous.RFoot.Y)<.1,"feet at rest "+name);
                }
                // Complete the motion before rewinding the test clock. Otherwise
                // the next test starts by interrupting the previous first frame.
                actor.SampleTime=start+pair.Value*.001+.00001;
                actor.Animate();
            }
            CheckWalkingArms(actor);
            CheckActionSequence(actor);
            CheckNapReversal(actor);
            CheckEverydayArms();
        }
        static void CheckEverydayArms(){
            for(int i=0;i<=420;i++){
                var p=Face.FrontIdle(i/60.0);
                for(int s=-1;s<=1;s+=2){
                    Vector upper=s<0?p.LUpper:p.RUpper;
                    Vector lower=p.Wrist(s)-Face.BendElbow(p,s);
                    Require(upper.Y>13 && lower.Y>14.5 && Math.Abs(lower.X)<2 &&
                        s*Vector.CrossProduct(upper,lower)>0,"standing arm bends outward");
                }
            }
            var a=new Face(new Fishery(Path.Combine(Path.GetTempPath(),"pet-hands-"+Guid.NewGuid().ToString("N")))){SampleTime=0};
            a.Data=new Snapshot{Lifetime=Snapshot.Capacity};
            a.LayoutFace();
            var size=new Size(a.Width,a.Height);a.Measure(size);a.Arrange(new Rect(size));a.UpdateLayout();
            new RenderTargetBitmap((int)a.Width,(int)a.Height,96,96,PixelFormats.Pbgra32).Render(a);
            Require(a.PetHit(new Point(163,115)) && a.PetHit(new Point(163,184)),"face and dress can be dragged");
            Require(!a.PetHit(new Point(95,85)) && !a.PetHit(new Point(250,155)) &&
                !a.PetHit(new Point(163,236)) && !a.PetHit(new Point(299,27)),"desktop gaps pass through");
            // Verify the real bucket handoff, including cancellation and the
            // switch from a rod grip to the two-handed meal pose.
            a.AutoFeed=false;a.OpenSea();
            var frame=new RenderTargetBitmap((int)a.Width,(int)a.Height,96,96,PixelFormats.Pbgra32);
            Action<double> draw=t=>{a.SampleTime=t;a.Animate();a.UpdateLayout();frame.Clear();frame.Render(a);};
            draw(1);
            a.HoldBucket(new Point(30,173));draw(1.5);
            Require(a.MoveBowl(new Point(146,145)),"raise rice");
            a.CancelBucket();
            Require(a.Stock==1 && !a.HoldingBowl,"cancel costs no rice");
            a.HoldBucket(new Point(30,173));draw(2);
            Require(a.DropBowl(new Point(146,145)) && a.Stock==0,"feed on deck");
            var previous=a.LastDrawnPose;
            for(int i=0;i<=560;i++){
                draw(2+i*.005);
                var current=a.LastDrawnPose;
                CheckForearms(previous,current,"deck handoff "+i);
                previous=current;
            }
        }
        static void CheckForearms(PuppetPose previous,PuppetPose current,string name){
            for(int side=-1;side<=1;side+=2){
                Vector before=previous.Wrist(side)-Face.BendElbow(previous,side);
                Vector after=current.Wrist(side)-Face.BendElbow(current,side);
                Require(after.Length>7,"wrist hidden by sleeve "+name);
                double delta=Math.Abs(Vector.AngleBetween(before,after));
                Require(delta<15,"forearm flip "+name+" side "+side+" angle "+delta);
            }
        }
        // Compare the rendered pose with the live breath at this exact instant.
        // A hidden prop may retain its last location, page or animation time.
        static void CheckPoseSeam(PuppetPose p,PuppetPose expected,string label){
            foreach(var field in typeof(PuppetPose).GetFields()){
                switch(field.Name){
                    case "BookCenter":case "Page":case "Snack":case "Bite":
                    case "KeyTime":case "Emotion":case "EmotionTime":continue;
                }
                object a=field.GetValue(p),b=field.GetValue(expected);
                bool same=a is Point?((Point)a-(Point)b).Length<1e-6:
                    a is Vector?((Vector)a-(Vector)b).Length<1e-6:
                    a is double?Math.Abs((double)a-(double)b)<1e-6:a.Equals(b);
                Require(same,label+" "+field.Name+" "+a+" expected "+b);
            }
        }
        static void CheckActionSequence(Face actor){
            // Let the breath and blinking clock run across all transitions.
            // Inspect the last pose before Animate can replace it with idle.
            actor.SampleTime=6.1; // First gesture begins in the middle of a blink.
            foreach(var pair in expectedMs){
                if(pair.Key=="sleep" || pair.Key=="wake")continue;
                actor.PlayClip(pair.Key);
                CheckPoseSeam(actor.EvaluatePose(),Face.FrontIdle(actor.SampleTime.Value),"start "+pair.Key);
                actor.SampleTime+=pair.Value*.001;
                CheckPoseSeam(actor.EvaluatePose(),Face.FrontIdle(actor.SampleTime.Value),"end "+pair.Key);
                actor.SampleTime+=.00001;actor.Animate();
                Require(!actor.InMotion,"return to idle "+pair.Key);
            }
        }
        static void CheckNapReversal(Face actor){
            actor.LayoutFace();
            var size=new Size(actor.Width,actor.Height);
            actor.Measure(size);actor.Arrange(new Rect(size));
            int lastWake=0;
            foreach(double age in new[]{.32,1.1,1.75,2.65,34.0}){
                double start=actor.SampleTime.Value;
                actor.Play("nap");
                CheckPoseSeam(actor.EvaluatePose(),Face.FrontIdle(start),"nap start");
                if(age>Whale.Duration("nap")){
                    PuppetPose previous=null;
                    foreach(double t in new[]{Whale.Duration("sleep"),31.6,age}){
                        actor.SampleTime=start+t;actor.Animate();
                        var asleep=actor.EvaluatePose();
                        Require(actor.Napping && asleep.Sit>.99 && asleep.Blink>.99 && asleep.Zzz>.99,
                            "stay asleep until tapped "+t);
                        if(previous!=null)Require((asleep.Head-previous.Head).Length>.01,"sleep breathing");
                        previous=asleep;
                    }
                }
                actor.SampleTime=start+age;actor.Animate();
                var before=actor.EvaluatePose();
                // Populate the same hit geometry used by a real pointer release.
                actor.UpdateLayout();
                new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32).Render(actor);
                actor.Tap(new Point(99,84));Require(actor.Napping,"background tap during nap");
                actor.Tap(new Point(163,181));Require(actor.Waking,"tap to wake at "+age);
                CheckPoseSeam(actor.EvaluatePose(),before,"wake from current pose "+age);
                var previousFrame=before;
                for(int ms=1;ms<=expectedMs["wake"];ms++){
                    actor.SampleTime=start+age+ms*.001+1e-8;
                    var p=actor.EvaluatePose();
                    Require((p.Head-previousFrame.Head).Length<1 && (p.Hip-previousFrame.Hip).Length<1 &&
                        (p.Left-previousFrame.Left).Length<1.4 && (p.Right-previousFrame.Right).Length<1.4,
                        "wake joint jump at "+age+" + "+ms+"ms");
                    Require(p.Sit<=before.Sit+1e-6,"wake sank deeper at "+age+" + "+ms+"ms");
                    CheckForearms(previousFrame,p,"tap to wake");
                    actor.Animate();
                    if(!actor.Waking){
                        // Later taps retain more of the rise. A sleeping pet
                        // still plays the complete wake animation.
                        Require(ms>lastWake && ms>=500 && (age<Whale.Duration("sleep") ?
                            ms<expectedMs["wake"]:ms==expectedMs["wake"]),"wake duration "+ms+"ms at "+age);
                        lastWake=ms;
                        CheckPoseSeam(p,Face.FrontIdle(actor.SampleTime.Value),"wake end "+age);
                        break;
                    }
                    previousFrame=p;
                }
                Require(!actor.InMotion,"wake ended late "+age);
            }
        }
        static void CheckFrontMotion(Face actor){
            // The live character and the reviewed loop share a clock, even if
            // a greeting straddles a blink or the seven-second wrap.
            foreach(double start in new double[]{.85,2.37,6.72}){
                actor.SampleTime=start;
                var idle=actor.EvaluatePose();
                Require(idle.FrontRest && (idle.Right-Face.FrontIdle(start).Right).Length<1e-6,"live front idle");
                actor.Play("wave");
                for(int i=0;i<=454;i++){
                    double t=start+i*.005;
                    actor.SampleTime=t;
                    var p=actor.EvaluatePose();
                    Require(p.FrontRest && p.LFoot==idle.LFoot && p.RFoot==idle.RFoot,"wave grounding");
                    foreach(int s in new[]{-1,1}){
                        Vector upper=s<0?p.LUpper:p.RUpper;
                        var lower=p.Wrist(s)-p.Chest-new Vector(s*13.25,0)-upper;
                        Require(Math.Abs(upper.Length-16.15)<1e-6 && Math.Abs(lower.Length-15.45)<1e-6,
                                "wave bone length "+i);
                    }
                    if(i==208)Require(p.WaveOpen>.99 && p.Wink>.99 && p.Right.Y<p.Chest.Y-10,
                        "open palm beside cheek");
                    if(i==0 || i==454){
                        var rest=Face.FrontIdle(t);
                        Require((p.Right-rest.Right).Length<1e-6 && (p.Head-rest.Head).Length<1e-6 &&
                            Math.Abs(p.Blink-rest.Blink)<1e-6 && p.WaveOpen==0,"wave seam");
                    }
                }
                actor.SampleTime=start+Whale.Duration("wave")+.001;
                actor.Animate();Require(!actor.InMotion,"wave ends on time");
                actor.SampleTime+=.064;
                var back=actor.EvaluatePose();
                Require((back.Right-Face.FrontIdle(actor.SampleTime.Value).Right).Length<1e-6,"resume live breath");
            }
        }
        static void CheckWalkingArms(Face actor){
            // Four steps in each direction, starting with the rear shoe.
            // Verify all three passing contacts and the last closing step.
            actor.SampleTime=0;actor.EndTrial();actor.Play("walk");
            int first=0;
            foreach(int leg in new[]{1,-1}){
                PuppetPose a=null;
                double[] strikes=leg>0?new[]{.084,.462,.761,1.043,1.405}:new[]{1.783,2.119,2.404,2.680,3.056};
                for(int i=0;i<strikes.Length;i++)strikes[i]*=Whale.Duration("walk")/3.22;
                actor.SampleTime=strikes[1];int dir=leg*Math.Sign(actor.EvaluatePose().X);
                if(leg>0)first=dir;else Require(dir==-first,"opposite return");
                actor.SampleTime=strikes[0];
                var start=actor.EvaluatePose();
                var stance=Face.FrontIdle(actor.SampleTime.Value);
                Require((start.LFoot-stance.LFoot).Length+(start.RFoot-stance.RFoot).Length<1e-6,"opening stance");
                for(int contact=1;contact<=3;contact++){
                    actor.SampleTime=strikes[contact];
                    var b=actor.EvaluatePose();
                    int lead=contact%2==1?-1:1;
                    Require((b.Foot(dir)-b.Foot(-dir)).X*dir*lead>10,"alternate foot contacts");
                    Require(Math.Abs(b.LShoe)+Math.Abs(b.RShoe)<1e-6 && Math.Abs(b.Foot(-dir).Y)<1e-6,
                        "flat shoes at contact "+actor.SampleTime);
                    if(a!=null){
                        double near=lead*dir*((b.Wrist(-dir)-b.Chest).X-(a.Wrist(-dir)-a.Chest).X);
                        double far=lead*dir*((a.Wrist(dir)-a.Chest).X-(b.Wrist(dir)-b.Chest).X);
                        Require(near>8 && near<19 && far>8 && far<19,"reciprocal walking arms");
                    }
                    a=b;
                }
                actor.SampleTime=strikes[4];
                var end=actor.EvaluatePose();
                var idle=Face.FrontIdle(actor.SampleTime.Value);
                Require((end.LFoot-idle.LFoot).Length+(end.RFoot-idle.RFoot).Length<1e-6,"closing stance");
            }
            double finish=Whale.Duration("walk");
            actor.SampleTime=finish;
            var final=actor.EvaluatePose();
            var rest=Face.FrontIdle(finish);
            Require((final.Right-rest.Right).Length+(final.Left-rest.Left).Length+
                (final.Head-rest.Head).Length+Math.Abs(final.GazeX-rest.GazeX)+Math.Abs(final.TailTurn)<1e-6,"walk seam");
            actor.Animate();
            Require(!actor.InMotion,"stroll end");
        }
        // Run in a separate, empty directory. Only the character crop is
        // compared. Buttons, the deck, the clock and the background are absent.
        static void CheckMotionFrames(){
            CheckTimelines();
            new Face(new Fishery(Path.Combine(Path.GetTempPath(),"joints-"+Guid.NewGuid().ToString("N")))).CheckJoints();
            var folder=Directory.CreateDirectory("isolated").FullName;
            var f=new Face(new Fishery(folder),new Random(7)){SampleTime=0};
            RenderOptions.SetBitmapScalingMode(f,BitmapScalingMode.HighQuality);
            f.LayoutFace();var size=new Size(f.Width,f.Height);
            f.Measure(size);f.Arrange(new Rect(size));
            var bmp=new RenderTargetBitmap(652,612,192,192,PixelFormats.Pbgra32);
            var pixels=new byte[380*384*4];var previous=new byte[pixels.Length];
            var clip=new Int32Rect(155,110,380,384);
            using(var report=new StreamWriter("pacing.csv")){
                report.WriteLine("action,duration_ms,samples_60Hz,distinct_adjacent_images,changed_by_at_least_5_on_100_pixels");
                foreach(var pair in expectedMs){
                    string name=pair.Key;
                    f.SampleTime=0;f.EndTrial();
                    if(name=="wake"){f.Play("nap");f.SampleTime=5;f.Wake();}
                    else f.PlayClip(name=="sleep"?"nap":name);
                    double start=f.SampleTime.Value;
                    int samples=0,unique=0,visible=0;
                    double end=start+pair.Value/1000.0;
                    for(int i=0;i*1000<60*pair.Value;i++){
                        f.SampleTime=start+i/60.0;f.Animate();
                        Require(f.InMotion,"early end "+name);
                        f.UpdateLayout();
                        bmp.Clear();
                        bmp.Render(f);
                        bmp.CopyPixels(clip,pixels,380*4,0);
                        int changed=0;bool any=false;
                        for(int k=0;k<pixels.Length;k+=4){
                            int diff=0;
                            for(int c=0;c<4;c++)diff=Math.Max(diff,Math.Abs(pixels[k+c]-previous[k+c]));
                            if(diff>0)any=true;
                            if(diff>=5)changed++;
                        }
                        samples++;if(any)unique++;if(changed>=100)visible++;
                        var tmp=previous;previous=pixels;pixels=tmp;
                        if(Directory.Exists("frames") && (name=="hum" || name=="walk" ||
                            name=="wave" || name=="dictionary" || name=="sleep" || name=="wake")){
                            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
                            using(var output=File.Create("frames/"+name+"-"+i.ToString("D3")+".png"))png.Save(output);
                        }
                    }
                    f.SampleTime=end+.000001;f.Animate();
                    if(name!="sleep")Require(!f.InMotion,"late end "+name);
                    if(name=="sleep")Require(f.Napping,"keep persistent sleep");

                    report.WriteLine(name+","+pair.Value+","+samples+","+unique+","+visible);
                    report.Flush();
                }
            }
        }
    }
}
