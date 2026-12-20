using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Linq;

namespace Pulse {
    partial class Face {
        static readonly Dictionary<string,Geometry> shapes=new Dictionary<string,Geometry>();
        void Fill(string path,string color,string border=null,double width=1){
            Geometry figure;
            if(!shapes.TryGetValue(path,out figure)){
                figure=Geometry.Parse(path);figure.Freeze();shapes.Add(path,figure);
            }
            g.DrawGeometry(B(color),border==null?null:Stroke(B(border),width),figure);
        }
        void Oval(double x,double y,double w,double h,string color){
            g.DrawEllipse(B(color),null,new Point(x,y),w,h);
        }
        void At(double x,double y,double scale=1,double angle=0){
            var m=Matrix.Identity;m.Scale(scale,scale);m.Rotate(angle);m.Translate(x,y);
            g.PushTransform(new MatrixTransform(m));
        }
        // Original cel renders share a camera. Each plate is decoded once.
        static readonly Lazy<BitmapSource>[] fishSheets=Enumerable.Range(0,(Fishery.Count+11)/12)
            .Select(sheet=>new Lazy<BitmapSource>(()=>MarineResource("shoal-"+sheet))).ToArray();
        static readonly Lazy<BitmapSource>[] specimens=Enumerable.Range(0,Fishery.Count)
            .Select(id=>new Lazy<BitmapSource>(()=>DecodeSpecimen(id))).ToArray();
        static BitmapSource FishArt(int id){return specimens[id].Value;}
        static BitmapSource DecodeSpecimen(int id){
            var fish=new CroppedBitmap(fishSheets[id/12].Value,new Int32Rect(id%4*600,id%12/4*360,600,360));
            fish.Freeze();return fish;
        }
        void FishIcon(int id,double x,double y,double width,double tilt=0) {
            var image=FishArt(id);
            double h=width*image.PixelHeight/image.PixelWidth;
            At(x,y,1,tilt);
            g.DrawImage(image,new Rect(-width/2,-h/2,width,h));
            g.Pop();
        }
        void CatchLabel(int id,double x,double y){
            var rank=Fishery.Rank[id];
            string name=Fishery.Species[id]+" +1";
            double w=landingSize.Known?143:Math.Max(82,Math.Min(145,name.Length*13.3+18));
            x=Math.Max(w*.5+4,Math.Min(RoomWidth-w*.5-4,x));
            Plate(1,new Rect(x-w*.5,y-13,w,42),15.7);
            Text(name,x,y+1,Math.Min(13.5,(w-12)/(name.Length-1)),tones[rank],bold,.5);
            FitLabel(landingSize.Known?landingSize.Label:Fishery.RankNames[rank],x,y+17,11.7,w-15,UiInk,medium,.5);
        }
        static Geometry ArcLine(Point start,Point mid,Point end){
            var path=new StreamGeometry();
            using(var c=path.Open()){c.BeginFigure(start,false,false);c.QuadraticBezierTo(mid,end,true,false);}
            return path;
        }
        // Draw the blank from the grip out to the last eyelet. The thicker
        // base stays stiff while most of the change in angle is at the tip.
        const double ForwardGrip=18.35;
        static Vector GripAxis(Vector span,double bend){
            var along=span*.65+new Vector(4,-bend);
            along.Normalize();
            return along;
        }
        // Locate the support hand on the actual quadratic blank. Its
        // distance along the base stays constant as a bite bends the tip.
        static Vector SupportPoint(Vector span,double bend){
            var control=span*.65+new Vector(4,-bend);
            double c=control.Length,delta=Vector.Multiply(control/c,span)-2*c;
            double u=ForwardGrip/(c+Math.Sqrt(c*c+delta*ForwardGrip));
            return 2*(1-u)*u*control+u*u*span;
        }
        static readonly string[] rodPaint={"A77551","B16543","526677","92ACBD","DDA237","479FC6"};
        static readonly string[] rodShine={"F5DBAD","FFD9B6","A0BCCC","F3F8FF","FFF2AF","CAFDFF"};
        void DrawPole(Point start,Point tip,int id,double bend){
            const string rim=ShipInk,metal=ShipBrass;
            string enamel=rodPaint[id],shine=rodShine[id];
            var span=tip-start;
            var control=start+span*.65+new Vector(4,-bend);
            var along=GripAxis(span,bend);
            var normal=new Vector(-along.Y,along.X);
            var path=ArcLine(start,control,tip);
            g.DrawGeometry(null,Stroke(B(rim),2.65),path);
            var half=start+(control-start)*.5+span*.25;
            var lower=ArcLine(start,start+(control-start)*.5,half);
            g.DrawGeometry(null,Stroke(B(rim),4.8),lower);
            g.DrawGeometry(null,Stroke(B(enamel),2.9),lower);
            g.DrawGeometry(null,Stroke(B(shine),1.16),path);
            for(int i=0;i<=4;i++){
                double u=.21+i*.1975;
                var p=start+2*(1-u)*u*(control-start)+u*u*span;
                var tangent=(control-start)*(1-u)+(tip-control)*u;tangent.Normalize();
                var n=new Vector(-tangent.Y,tangent.X);
                var eye=p+n*(2.8-u);
                Dot(eye.X,eye.Y,2.1-u*.6,rim);
                Dot(eye.X,eye.Y,1.2-u*.5,shine);
                g.DrawLine(Stroke(B(rim),4.4-1.8*u),p-tangent*1.6,p+tangent*1.6);
                g.DrawLine(Stroke(B(metal),2.5-u),p-tangent*.9,p+tangent*.9);
            }
            var butt=start-along*20;
            g.DrawLine(Stroke(B(rim),7.8),butt,start+along*13);
            g.DrawLine(Stroke(B(ShipOak),5.5),butt,start+along*13);
            g.DrawLine(Stroke(B(ShipWood),1.5),butt-normal*1.5,start+along*13-normal*1.5);
            foreach(double j in new[]{-19.0,-15,10,13}){
                var p=start+along*j;
                g.DrawLine(Stroke(B(metal),1.65),p-normal*2.8,p+normal*2.8);
            }
            var hub=start+along*10+normal*7;
            Dot(hub.X,hub.Y,6.7,rim);Dot(hub.X,hub.Y,5.15,metal);
            Dot(hub.X,hub.Y,3.8,enamel);Dot(hub.X,hub.Y,2,rim);
            Rule(hub.X,hub.Y,hub.X+4,hub.Y+4,"FFF1BD",1.2);
            Dot(hub.X+4,hub.Y+4,1.65,rim);
        }
        // Passive drift is independent of active strikes, cast flight and catch lift.
        static double FloatDrift(double t){return 1.16*Math.Sin(t*1.39)+.47*Math.Sin(t*2.32);}
        static double FloatRoll(double t){return 2.1*Math.Sin(t*2.55+.7)+1.04*Math.Sin(t*1.42);}
        static double Wave(double time){
            return Math.Sin(time*2.55)+.35*Math.Sin(time*4.36+.7);
        }
        // Seconds relative to the next scheduled catch. Two small nibbles
        // precede the final pull, independent of how often WPF redraws.
        double Tension(){
            if(!Fishing)return 0;
            double lead=(book.Next-FishingUtc)/(double)TimeSpan.TicksPerSecond;
            if(lead>BiteLead)return 0;
            return .30*Pulse((BiteLead-lead)/.34)+.5*Pulse((.98-lead)/.3)+Ease((.54-lead)/.39);
        }
        // Short tapered wave fronts. The current carries an old ripple
        // away while the float continues to follow its own leader.
        void WakeArc(double dx,double y,double radius,double start,double span,double thickness,string color){
            double a=start,b=start+span,k=4.0/3*Math.Tan(span/4);
            double h=radius*.194;
            var p=new Point(dx+radius*Math.Cos(a),y+h*Math.Sin(a));
            var q=new Point(dx+radius*Math.Cos(b),y+h*Math.Sin(b));
            var u=p+new Vector(-radius*Math.Sin(a)*k,h*Math.Cos(a)*k);
            var v=q-new Vector(-radius*Math.Sin(b)*k,h*Math.Cos(b)*k);
            var n=new Vector(Math.Cos(a+.5*span)*.75,Math.Sin(a+.5*span))*thickness;
            var path=new StreamGeometry();
            using(var c=path.Open()){
                c.BeginFigure(p,true,true);
                c.BezierTo(u+n,v+n,q,false,false);
                c.BezierTo(v-n*.58,u-n*.58,p,false,false);
            }
            g.DrawGeometry(B(color),null,path);
        }
        void Splash(double x,double y,double phase,double power){
            if(phase<0 || phase>=1)return;
            At(x,y,power);
            double crest=Pulse(Math.Min(1,phase*2.18));
            if(crest>.001){
                for(int s=-1;s<=1;s+=2){
                    Pin(s*(1+8*phase),-.3,s*(.66+1.15*phase),crest*(s>0?.86:1.1));
                    Fill("M0,0 C4,-1 3,-7 2,-11 Q7,-8 8,-4 Q11,-11 17,-11 C13,-7 13,-3 19,-1 Q15,2 0,0Z","BA73B7CB");
                    Fill("M1,0 Q6,-1 3,-9 Q6,-6 8,-2 Q11,-8 15,-9 C10,-3 13,-1 17,0 Q12,-.6 10,1Z","E9E4FBFB");
                    g.Pop();
                }
            }
            // Different flight times and launch speeds, shared gravity.
            for(int i=0;i<11;i++){
                double s=(i&1)==0?1:-1;
                double life=.56+(i*37%47)*.009;
                double u=(phase-(i%3)*.03)/life;
                if(u<0 || u>1)continue;
                double dx=s*(8+(i*17)%29),height=34*life*life;
                double px=dx*u,py=-height*4*u*(1-u);
                double theta=Math.Atan2(dx,4*height*(1-2*u))*180/Math.PI;
                double size=(.68+.18*(i%4))*(1-.35*u);
                g.PushOpacity(Math.Min(1,(1-u)*4));
                At(px,py,size,theta);
                Fill("M0,2.13 C-.34,1.27 -1.6,.24 -1.42,-.98 C-1.14,-2.87 1.42,-2.38 1.42,-.81 Q1.42,.25 0,2.13Z","A2DDE4","467997",.64);
                Oval(-.31,-1.13,.65,.62,"F6FFFF");
                g.Pop();g.Pop();
            }
            g.Pop();
        }
        void Water(double x,double y,double time,double pull,double impact){
            At(x,y);
            double drift=1.17*Math.Sin(.82*time)+.53*Math.Sin(1.76*time);
            // Two broken bands of reflected sky, with a transparent perimeter.
            Pin(drift*.42,.4,1+.026*Wave(time),1);
            Fill("M-34,-.26 Q-27,-3.17 -15,-2.24 L-19,-1.38 Q-6,-3.51 6,-2.09 L3,-2.88 Q17,-3.25 26,-1.29 L21,-.9 Q31,-.85 34,.32 Q25,1.87 16,1.35 L19,2.5 Q10,4.16 -3,3.22 Q-21,4.56 -26,1.4 L-16,1.54 Q-28,1.34 -34,-.26Z","664A89A4");
            Fill("M-23,1 Q-10,-1.65 4,-.74 Q15,-2.28 23,.11 Q21,2.46 11,2.25 Q7,3.26 -3,3.01 Q-13,3.51 -23,1Z","9686C8CD");
            Fill("M-16,.4 Q-4,-2.73 15,-.28 Q10,2 -2,2 Q-12,2 -16,.4Z","B33F708A");
            g.Pop();
            for(int i=0;i<2;i++){
                double age=Wrap(time*.49+.5*i,1);
                double r=7+31*age;
                double bias=-4.6*age+drift*age;
                double a=time*.27+i*3.53;
                g.PushOpacity((.44+.45*Pulse(age))*(1-Ramp(age,.58,1)));
                WakeArc(bias,.55,r,.18+.18*Math.Sin(a),1.36,.99,"C14E889E");
                WakeArc(bias,0,r,.22+.18*Math.Sin(a),1.06,.94,"E3ECFAEF");
                WakeArc(bias,.07,r,1.68+.41*Math.Cos(a),1.24,1.18,"C59CDDE2");
                WakeArc(bias,0,r,2.56+.18*Math.Cos(a),.86,1.23,"DEEDF8E7");
                WakeArc(bias,0,r,3.88+.49*Math.Sin(a),.93,.71,"A092C3CF");
                WakeArc(bias,0,r,5.16+.26*Math.Sin(a),.85,1.13,"CCA9E2E4");
                g.Pop();
            }
            // A few facets brighten and vanish in place instead of
            // orbiting the float in phase with the larger swells.
            for(int i=0;i<7;i++){
                double v=Wrap(time*(.66+.036*i)+i*.63,1);
                double glint=Pulse(v);
                double px=(i%2==0?1:-1)*(15+(i*7)%24)-v*5;
                double py=-3.7+(i*13)%9+.83*Math.Sin(time*1.94+i);
                g.PushOpacity(glint);
                At(px,py,glint*(i%3==0?.86:1.14));
                Fill("M-4,0 Q-1,-1.11 4,-.3 Q1,.91 -4,0Z","D1D5F5EC");
                if(i==0 || i==5)Fill("M-2.6,0 Q0,-.18 0,-2.49 Q.34,0 2.45,0 Q.15,.28 0,2.67 Q0,.24 -2.6,0Z","F6FFF3CC");
                g.Pop();g.Pop();
            }
            if(impact>=0 && impact<1){
                g.PushOpacity((1-impact)*(1-impact));
                double r=6+39*Math.Sqrt(impact);
                WakeArc(0,0,r,.09,2.82,2.5,"F3D7FCFA");
                WakeArc(0,0,r,3.37,2.62,1.72,"F2C3F4F0");
                WakeArc(0,0,r*.64,.69,2.57,2.37,"D063ABC2");
                g.Pop();
            }
            if(pull>0){
                g.PushOpacity(pull);
                WakeArc(0,0,11+3*Math.Sin(time*19),0,2.53,2.45,"E6F7FFFF");
                WakeArc(0,0,17,2.02,2.64,1.67,"F1C8EDE6");g.Pop();
            }
            g.Pop();
        }
        void FloatBody(Point bob,double surface,double tilt,double size,string paint,bool wet){
            if(wet){
                // The coloured reflection contracts as the tip goes under.
                double k=1-Ramp((bob.Y-surface)/size,-1,8);
                if(k>.01){
                    g.PushOpacity(.49*k);
                    At(bob.X,surface,size);
                    Oval(.4,2.4,3.13,.79,paint);Oval(-1.06,3.91,1.93,.48,paint);
                    g.Pop();g.Pop();
                }
                g.PushClip(new RectangleGeometry(new Rect(bob.X-23,surface-55,46,56)));
            }
            At(bob.X,bob.Y,size,tilt);
            Rule(0,-15,0,-5,ShipInk,2.46);Rule(0,-13.6,0,-8.2,ShipCream,1.11);
            Dot(0,-15,1.85,ShipInk);Dot(0,-15,1.29,"FFCE75");
            Fill("M0,-8.81 C-4.16,-8.81 -5.59,-3.94 -5.22,1 C-4.91,5.58 -2.69,8.71 0,9 C2.69,8.71 4.91,5.58 5.22,1 C5.59,-3.94 4.16,-8.81 0,-8.81Z","FFF2D9",ShipInk,1.25);
            Fill("M-4.58,-1.32 C-4.3,-10.67 4.2,-10.67 4.58,-1.32 Q0,.6 -4.58,-1.32Z",paint);
            Fill("M-4.43,1.66 Q0,3.07 4.43,1.66 L4,3.23 Q0,4.62 -4,3.23Z",paint);
            Fill("M.91,-7.9 Q5.32,-5.75 4.43,1.87 Q3.64,7.91 -.41,8.17 Q2.28,6.34 2.95,1.33 Q3.36,-5.19 .91,-7.9Z","54343A59");
            Oval(-1.74,-4.69,.91,1.82,"FFF4D6");Dot(.06,-6.54,.54,"FAFFF7");
            g.Pop();
            if(wet){
                At(bob.X,surface,size);
                WakeArc(0,-.22,9.41,.02,2.81,1.49,"E7EFFFF5");
                WakeArc(0,.51,6.58,1.04,1.96,1.01,"D0A5DFE6");
                g.Pop();g.Pop();
            }
        }
        // Coordinates run along the pole, positive y towards the reel.
        // The supporting palm goes behind the shaft. Only the fingertips
        // are allowed around its lower edge. The near hand wraps the butt.
        void RodFingers(PuppetPose p,Point hand,Vector span,double bend){
            var axis=GripAxis(span,bend);
            double angle=Math.Atan2(axis.Y,axis.X)*(180/Math.PI);
            var fore=hand+SupportPoint(span,bend);
            double wrap=1-Ramp(((fore-hand)-(p.Right-p.Left)).Length,.7,3.7);
            if(wrap>0){
                g.PushOpacity(wrap);
                Pin(fore.X,fore.Y,1,1,angle);
                Silk("M-3.86,3.97 C-4.42,2.4 -3.53,.73 -2.14,1.12 Q-1.47,-.26 .04,.64 Q1.2,-.59 2.45,.53 Q4.29,.1 4.38,2.48 C4.3,5.27 2.24,5.85 -.06,5.64 Q-2.79,5.51 -3.86,3.97Z","FFF0E0","F7C8B7","603440",.82);
                SeamLine("M-2.14,1.12 L-1.98,2.87 M.04,.64 L.25,2.26 M2.45,.53 L2.5,1.99","C38076",.53);
                g.Pop();g.Pop();
            }
            Pin(hand.X,hand.Y,1,1,angle);
            Silk("M-4.75,-2.89 C-4.39,-5.17 -1.23,-5.66 1.76,-4.38 Q5.26,-4.05 5.83,-1.46 Q6.33,.14 4.58,.77 Q5.11,2.71 3.91,3.5 Q3.44,5 1.77,4.7 Q.29,5.94 -1.17,4.65 C-3.41,5.08 -5.16,3.31 -4.94,.18Z","F9C3B1","FFEADB","582F40",.88,.17);
            Fill("M-4,-1.81 Q-.18,-3.63 3.08,-1.84 Q4.37,-.75 3.13,.85 C1.34,.52 .2,3.81 -2.58,2.2 Q-4.17,1.04 -4,-1.81Z","FFF3E7");
            SeamLine("M4.58,.77 Q3.73,.57 2.94,-.41 M3.83,3.39 L3.35,2.11 M1.77,4.61 L1.52,3.17 M-1.17,4.61 L-1.12,3.37","BE7369",.57);
            g.Pop();
        }
        void Tackle(Point hand,Point tip,Point bob,double waterY,double bend,double pull,
                    double landing,double release,bool airborne,double waterScale,PuppetPose pose,double castTilt=double.NaN){
            double time=Now;
            bool contact=!airborne && release<0;
            double tilt=contact?FloatRoll(time)-12*pull:Math.Max(-32,Math.Min(32,(tip.X-bob.X)*.44));
            if(!double.IsNaN(castTilt))tilt=castTilt;
            double angle=tilt*Math.PI/180;
            var knot=bob+new Vector(15*Math.Sin(angle),-15*Math.Cos(angle));
            double slackMix=double.IsNaN(castTilt)?1:Ramp(landing,-.22,.32);
            var slack=(1-pull)*(airborne?4:4+(6+1.2*Math.Sin(time*1.44))*slackMix);
            var mid=tip+(knot-tip)*.5+new Vector(-slack,slack*.8);
            var line=ArcLine(tip,mid,knot);
            if(release>=0){
                Point center;double width,angleFish;
                CatchPose(release,out center,out width,out angleFish);
                var lip=center-new Vector(Math.Cos(angleFish*Math.PI/180),Math.Sin(angleFish*Math.PI/180))*(width*.44);
                g.DrawLine(Stroke(B("E7F9FFFF"),1.1),bob,lip);
            }
            g.DrawGeometry(null,Stroke(B("A11F3753"),2.35),line);
            g.DrawGeometry(null,Stroke(B("F9F6FAF2"),1.04),line);
            DrawPole(hand,tip,book.Rod,bend);
            RodFingers(pose,hand,tip-hand,bend);

            double waterX=release>=0?265:bob.X;
            if(!airborne || release>=0){
                if(landing>=0)waterScale*=.32+.68*Ramp(landing,0,.18);
                At(waterX,waterY,waterScale);
                Water(0,0,time,pull,release>=0?release/.65:landing/.63);
                if(landing>=0)Splash(0,0,landing/.40,.79);
                if(release>=0)Splash(0,0,release/.59,1.13);
                g.Pop();
            }
            FloatBody(bob,waterY,tilt,1,"D06B5C",contact);
            if(contact && pull>.55)Splash(bob.X,waterY,(pull-.55)/.45,.6);
        }
        double Waterline {get{return (FishLeft?283:FishingArrow.Top-18)-boatLift-100*boatSin;}}
        void CatchPose(double t,out Point center,out double width,out double tilt){
            double k=Ease(t/.85);
            center=new Point(265-8*k,(Waterline+19)*(1-k)+137*k-80*Pulse(k)+Wave(Now)*2);
            width=39+65*k;
            tilt=58*(1-k)+Wave(Now)*4;
        }
        const int CreelSlots=50;
        const double CreelX=87,CreelY=215,CreelScale=1.54,DropStart=2.28,DropEnd=3.02;
        static DrawingGroup basketBack,basketFront;
        // The edge of this mask also defines the inner curve of the lip.
        // Tails can break the upper silhouette, but never cover the front.
        static readonly Geometry creelOpening=Geometry.Parse(
            "M-30,-45 H30 V-10 L26.6,-2.7 C26.6,7.1 -26.6,7.1 -26.6,-2.7 L-30,-10Z");
        void CreelBackArt(){
            // Broad willow strips curve under the basket. Two alternating
            // rows suggest the weave without a fine repeating texture.
            Fill("M-29,-3 H29 L26.2,12 C24.2,23 -24.2,23 -26.2,12 Z",ShipWood,ShipInk,1.13);
            Fill("M-28.2,0 Q-19,5 -16,5 L-14,17 Q-25,15 -25.7,11 Z","C99F78");
            Fill("M12,4 L28,-1 L25.7,12 Q24.5,16 11,18Z","AE805F");
            Fill("M-27,1 Q0,13 27,1 L26.5,5 Q0,15 -26.5,5Z","B88A67");
            Fill("M-24.6,7 Q-21,9 -16.8,9.4 L-16,13 Q-21,12 -24,10Z M-9.6,10.4 Q-5.4,11.3 -1.9,11 L-1.8,15 Q-6,15 -9,14.2Z M6,11 L13.2,10 L12.6,14 Q10,14.6 6,15Z M19,9 Q22,8.6 25.5,6 L24.6,10 Q21,12 18.7,12Z","BC906C");
            Shape("M-26,5.6 C-19,12.9 19,12.9 26,5.6 M-17,5 L-16,14 M16.7,6 L15.5,14",ShipOak,.64);
            Shape("M-22.5,7.3 Q-19.8,8.6 -17.4,8.7 M-14.4,9.6 L-10,10.1 M8,10.7 L13.5,10.1","F6D8AD",.61);
            // Reinforced base, seen slightly from above.
            Fill("M-27,9.6 C-20.4,17.3 20.4,17.3 27,9.6 L26.4,13 C22.2,22 -22.2,22 -26.4,13Z",ShipNavy,ShipInk,1);
            Shape("M-25.3,12.3 Q-21,15.8 -9.6,16.3 M10,16.3 Q20,15.9 24.8,12.7",DustBlue,.73);
            // Far half of the rolled rim surrounds a deep, empty cavity.
            g.DrawEllipse(B(ShipBrass),Stroke(B(ShipInk),1.14),new Point(0,-2.7),29.4,9.15);
            g.DrawEllipse(B("715244"),Stroke(B("664644"),.76),new Point(0,-2.7),26.6,7.35);
            Fill("M-26,-3 C-24,-12 24,-12 26,-3 Q22,.2 17.8,.9 C13,-4 -11,-5 -23,-.5 Q-25,-1.2 -26,-3Z","544149");
            Shape("M-26,-6 Q-18,-10.8 -3,-10.8",ShipCream,.7);
        }
        void CreelFrontArt(){
            Fill("M-26.6,-2.7 C-26.6,7.1 26.6,7.1 26.6,-2.7 L29.4,-2.7 C30,11.7 -30,11.7 -29.4,-2.7Z",
                ShipBrass,ShipInk,1.01);
            Shape("M-28,-2.1 C-25,4.8 -5,5.8 10,4.9","F8DBAD",.83);
            // Two canvas bindings and a stamped fish on the front buckle.
            for(int i=-1;i<=1;i+=2){
                At(i*22.7,2.2,1,-i*12);
                Box(-1.77,-2.3,3.54,5.5,.8,B(ShipSea),ShipInk);
                Rule(-.75,-1.46,-.75,2,"BCE0CC",.62);
                g.Pop();
            }
            Fill("M-6.5,6.3 Q0,7 6.5,6.3 L6,14.7 Q0,18.9 -6,14.7Z",ShipNavy,ShipInk,.85);
            Fill("M-4.9,11.5 Q-1.7,7.8 2,10.8 L4.5,9.2 4.2,13.9 2,12.2 Q-1.7,15.3 -4.9,11.5Z","EBC48C");
            Dot(-2.45,11.3,.56,ShipInk);
        }
        void CreelArt(int count,double time){
            if(basketBack==null)basketBack=Cel(CreelBackArt);
            if(basketFront==null)basketFront=Cel(CreelFrontArt);
            g.DrawDrawing(basketBack);
            if(count>0){
                g.PushClip(creelOpening);
                for(int i=0;i<count;i++)RestingFish(i,count,time);
                g.Pop();
            }
            g.DrawDrawing(basketFront);
        }
        void EmptyCreel(){
            At(244,168,1.45);CreelArt(0,0);g.Pop();
        }
        static readonly Point[] baseLayer={new Point(0,.15),new Point(-9,1),new Point(10,0),
            new Point(-14,-2),new Point(13,-3),new Point(1,-4)};
        static Point FishSlot(int i){
            if(i<baseLayer.Length)return baseLayer[i];
            int j=i-baseLayer.Length,row=j/4;
            double x=((j*3+row)%4-1.5)*(10.5-row*.33)+(i*7%5-2)*.75;
            double y=-4.7-row*1.8+Math.Abs(x)*.2+(i*19%7-3)*.33;
            return new Point(x,y);
        }
        static double SlotAngle(int i){return i==0?-5:(i*29%39)-19;}
        static double SlotWidth(int i){return i==0?37:i<6?27:i<18?21+i%3:16+i%5;}
        readonly int[] displayFish=new int[CreelSlots];
        // Reserve the top slot for the newest catch. Sample distinct species
        // first, then duplicates. The limit applies only to the drawing.
        internal int FillCreel(bool arriving){
            int last=LandingInStock?landed:book.LastFish;
            if(cast==Cast.Won && !LandingInStock)arriving=false;
            if(last>=0 && book.Bag[last]==0)last=-1;
            int count=0,limit=CreelSlots-(!arriving && last>=0?1:0);
            for(int copy=0;copy<limit && count<limit;copy++){
                int before=count;
                for(int id=0;id<book.Bag.Length && count<limit;id++){
                    if(book.Bag[id]>(id==last?1:0)+copy)displayFish[count++]=id;
                }
                if(count==before)break;
            }
            if(!arriving && last>=0)displayFish[count++]=last;
            return count;
        }
        void RestingFish(int slot,int count,double time){
            int id=displayFish[slot];
            Point p=FishSlot(slot);
            double w=SlotWidth(slot);
            // Stagger short bursts along the exposed layer. Buried fish stay still.
            double period=3.7+(slot*13%8)*.37;
            double phase=(time+slot*1.617+.8)%period;
            double kick=slot>=count-9 && phase<.64?Pulse(phase/.64):0;
            double wave=kick*Math.Sin(phase*24);
            double lift=kick*(1.6+1.5*wave*wave);
            double angle=SlotAngle(slot)+9*wave;
            Oval(p.X,p.Y+1.4,w*.4,1.65,"50281D1B");
            At(p.X,p.Y-lift,1,angle);
            bool flip=slot%2!=0 && slot<count-1;
            if(flip)g.PushTransform(new ScaleTransform(-1,1));
            if(kick<.01 || id==20)FishIcon(id,0,0,w);
            else{
                // Bend the caudal fin around the narrow part of the body.
                double joint=w*.235;
                g.PushClip(new RectangleGeometry(new Rect(-w,-w,w+joint+.4,w*2)));
                FishIcon(id,0,0,w);g.Pop();
                g.PushTransform(new RotateTransform(-25*wave,joint,0));
                g.PushClip(new RectangleGeometry(new Rect(joint-.5,-w,w,w*2)));
                FishIcon(id,0,0,w);g.Pop();g.Pop();
            }
            if(flip)g.Pop();
            g.Pop();
        }
        void DrawCreel(double offset,bool success){
            double t=elapsed,time=Now;
            int count=FillCreel(success && t<DropEnd);
            bool hot=AtLake && !PanelOpen && !Returning && DeckTarget(Hover)=="creel";
            At(offset+CreelX,CreelY,CreelScale);
            Oval(0,18.5,25.5,3.5,"62283550");
            if(hot)Glow(0,4,40,26,"90FFF1C3");
            double hop=success?Pulse((t-DropEnd)/.23)*1.2:0;
            At(0,-hop);
            CreelArt(count,time);
            g.Pop();g.Pop();
        }
        static PuppetPose Angling(double time,double lean,double closed,double lift,double pull,
                                     double windup,double angle,double bend,double length){
            var p=FrontIdle(time);
            p.Turn=.81-.37*lift-.17*windup;
            p.Yaw=PuppetPose.SideYaw-.16*lift-.07*windup;
            p.Profile=PuppetPose.SideView-.31*lift-.14*windup;
            p.TailTurn=.89-.19*lift;
            p.Pitch=.27-.66*lift+.2*pull+.39*closed;
            p.GazeX=.54;p.GazeY=.52-1.16*lift;
            p.Blink=closed;p.Mouth=.4*lift;p.Brow=.77*lift;
            p.Smile=.12+.46*lift;p.Roll=lean-5*lift;
            p.MoveBody(-3*windup-5*lift,2.8*pull);
            p.Tilt(lean*1.25-2*lift,.8*closed,0);
            p.Sway-=1.05*lean+4*lift;p.Tail+=.45*lift;
            // The reel hangs between two separate grips. Keep the stock
            // clear of the chin, even at the top of the cast.
            var handle=p.Chest+new Vector(12.55-1.7*windup+2.8*lift,
                24.35-3.58*windup-3.86*lift+.88*Math.Sin(time*2.55));
            var span=new Vector(length*Math.Cos(angle),length*Math.Sin(angle));
            var along=GripAxis(span,bend);
            var fore=handle+SupportPoint(span,bend);
            p.Reach(-1,handle.X,handle.Y,1,.38);
            p.LUpper=BendElbow(p,-1)-Shoulder(p,-1);
            // In this view the far elbow is behind the bodice. Its upper
            // arm points down; the forearm reaches forward under the shaft.
            p.RUpper=new Vector(3.14+1.17*lift+.82*windup,16.18-.89*lift-.74*windup);
            p.Right=fore;
            p.LFree=p.RFree=1;
            p.RodHold=1;
            p.GripAngle=Math.Atan2(along.Y,along.X)*(180/Math.PI);
            return p;
        }
        // Blend the actual arm links rather than moving the wrist on a
        // chord through the elbow while stowing or retrieving the pole.
        static void BlendRod(PuppetPose p,PuppetPose held,double contact){
            if(contact<=0)return;
            if(held.RodHold<=0 || contact>=1){p.Blend(held,1-contact);return;}
            Vector left=BendElbow(p,-1)-Shoulder(p,-1),right=BendElbow(p,1)-Shoulder(p,1);
            Vector foreL=p.Left-Shoulder(p,-1)-left,foreR=p.Right-Shoulder(p,1)-right;
            p.Blend(held,1-contact);
            for(int s=-1;s<=1;s+=2){
                Vector upper=BendElbow(held,s)-Shoulder(held,s);
                Vector lower=held.Wrist(s)-Shoulder(held,s)-upper;
                upper=RotateLink(s<0?left:right,upper,contact);
                lower=RotateLink(s<0?foreL:foreR,lower,contact);
                Point wrist=Shoulder(p,s)+upper+lower;
                if(s<0){p.LUpper=upper;p.Left=wrist;}
                else {p.RUpper=upper;p.Right=wrist;}
            }
        }
        // One timeline drives shoulder loading, tip flex, payout and impact.
        // Pre-roll keeps the float suspended as the hands take the rod back.
        const double CastRelease=.49,CastSplash=1.10,CastEnd=1.68;
        static Point CastFloat(double t,Point tip,Point target,out double tilt){
            double load=Ramp(t,0,.43);
            double after=t-CastSplash;
            if(after>=0){
                double ripple=after*23;
                tilt=10*Math.Sin(ripple)*Math.Exp(-after*6);
                return target+new Vector(1.6*Math.Sin(after*12)*Math.Exp(-after*7),
                    6.4*Math.Sin(ripple)*Math.Exp(-after*6.6));
            }
            // A short leader trails the moving tip. Blend into the free
            // flight just before release to preserve the launch velocity.
            var hanging=tip+new Vector(-9-9*load,48+5*load);
            double u=(t-CastRelease)/(CastSplash-CastRelease);
            double free=Ramp(t,.36,.55);
            double x=236+82*u+(target.X-318)*u*u;
            double y=166-33*u+(target.Y-133)*u*u;
            // Keep the leader below the flexing blank, including the antenna
            // and the last guide. Ease the constraint near the lowest point.
            double floor=tip.Y+30;
            y=.5*(y+floor+Math.Sqrt((y-floor)*(y-floor)+9));
            tilt=(1-free)*(9+13*load)+free*(-18*Pulse(u)+8*Pulse(2*u));
            return hanging+(new Point(x,y)-hanging)*free;
        }
        double stowedAlpha=1;
        void DrawLake(){DrawLakeLayers(false);}
        void DrawLakeLayers(bool gearOnly){
            bool eating=cast==Cast.Eating,success=cast==Cast.Won;
            double t=elapsed,wave=Wave(Now);
            if(!gearOnly)LakeBackdrop();
            double lids,jolt,thoughtTime=Now-thoughtStart;
            double leanAngle=FishingLean(thoughtTime,out lids,out jolt);
            bool casting=cast==Cast.Wait && t<CastEnd;
            bool rigging=Fishing && (success && t>2.87 || eating && t>2.38);
            double pull=success?1-Ease(t/.29):Tension();
            double lift=success?Gate(t,0,.49,2.66,3.04):0;
            double windup=casting?Gate(t,0,.38,.40,.72):0;
            double swing=casting?Gate(t,.50,.77,.80,1.21):0;
            double spring=casting?Beat(t,.75,.92,1.14):0;
            double flex=casting?Beat(t,.32,.50,.64):0;
            double angle=(-27+Wave(Now-.24)*.72+pull*11+leanAngle*1.3-jolt*4-22*windup+6*swing-4*spring-31*lift)*Math.PI/180;
            double length=114-6*pull-2*flex;
            double bend=14+pull*32+7*flex-9*spring+Pulse(lift)*18+wave*.65;
            leanAngle+=-2.9*windup+2.25*swing;
            var pose=Angling(Now,leanAngle,lids,lift,pull,windup,angle,bend,length);
            if(casting){
                pose.GazeY-=.80*Gate(t,.05,.40,.67,1.15);
                pose.Pitch-=.30*windup;pose.Tuft+=4.3*(windup-spring);
                pose.TailBend+=.36*swing-.20*windup;
            }
            if(Dreaming && !Nodding){
                double look=Gate(thoughtTime,0,.52,3.83,4.52);
                pose.GazeY-=1.42*look;pose.Pitch-=.88*look;pose.Smile+=.5*look;
            }
            if(BowlRaised && HasFood && !success && !eating && cast!=Cast.Bite){
                var food=Unmirror(ricePointer);
                double look=Ease((Now-bucketDown-BowlHold)/.22);
                pose.GazeX+=(Math.Tanh((food.X-AnglerX)/45)-pose.GazeX)*look;
                pose.GazeY+=(Math.Tanh((food.Y-135)/45)-pose.GazeY)*look;
                if(BowlOnActor(ricePointer)){
                    pose.Smile+=.51*look;pose.Stars=.72*look;pose.Blush+=.4*look;
                }
            }
            if(DeckTouch)pose=Respond(pose,true);
            if(eating){
                var meal=FrontIdle(Now);SnackTime(meal,t);
                BlendRod(meal,pose,1-Gate(t,0,.26,2.38,2.70));pose=meal;
                if(handOffPending && t<.34){
                    var start=new Point(handOff.X-AnglerX-pose.X,handOff.Y-FootY);
                    double u=Ease(t/.34);
                    pose.Snack=start+(pose.Snack-start)*u-new Vector(0,7*Pulse(u));
                    pose.Rice=1;
                }
            }else if(success){
                var happy=FrontIdle(Now);
                if(t<2.30)HappyHop(happy,Math.Max(0,t-.5)*1.195/1.80);
                double joy=Gate(t,1.35,1.72,2.68,3.12);
                happy.Yaw=.38*joy;happy.GazeX=.82*joy;
                happy.Reach(-1,happy.Chest.X-11,happy.Chest.Y+5,joy,.76);
                happy.Reach(1,happy.Chest.X+11,happy.Chest.Y+5,joy,.72);
                happy.Smile+=.76*joy;happy.Mouth=Math.Max(happy.Mouth,.48*joy);
                if(t>2.6)pose=Angling(Now,0,0,0,0,0,-.47,14,114);
                BlendRod(happy,pose,1-Gate(t,.37,.64,2.87,3.25));pose=happy;
            }
            if(!gearOnly){
                DrawAngler(pose);
                Daydream(thoughtTime);DrawTouch(true);
            }
            // Stow the tackle before moving both hands to food or the catch.
            double rodAlpha=eating?1-Gate(t,0,.145,2.54,2.7):success?1-Gate(t,.36,.50,3.085,3.25):1;
            if(DeckTouch && Darting && !ShortRetreat)rodAlpha*=1-Gate(PatAge,0,.18,4.5,DashTime);
            if(!gearOnly)rodAlpha*=RodVisibility;
            stowedAlpha=rodAlpha;
            if(rodAlpha>.001){
                bool reeling=success && t<.50;
                double land=casting?t-CastSplash:-1;
                double surface=Waterline+wave*.62;
                double drift=FloatDrift(Now);
                double bx=263+drift+4*pull-57*lift;
                double by=surface-3.1+pull*11.4-149*lift+.27*Math.Sin(Now*2.55-.77);
                if(reeling){
                    Point center;double width,tilt;
                    CatchPose(t,out center,out width,out tilt);
                    bx=center.X-width*.44*Math.Cos(tilt*Math.PI/180);
                    by=center.Y-width*.44*Math.Sin(tilt*Math.PI/180)-9-16*lift;
                }
                var hand=pose.Left+new Vector(AnglerX+pose.X,FootY);
                Point tip=hand+new Vector(length*Math.Cos(angle),length*Math.Sin(angle));
                var bob=new Point(bx,by);
                double bobTilt=double.NaN;
                if(casting || rigging){
                    bob=CastFloat(casting?t:0,tip,bob,out bobTilt);
                    if(land>=0)bobTilt+=Ramp(land,0,.46)*FloatRoll(Now);
                }
                if(rodAlpha<1)g.PushOpacity(rodAlpha);
                Tackle(hand,tip,bob,surface,bend,pull,land,reeling?t:-1,
                    (casting && land<0) || rigging || reeling,1,pose,bobTilt);
                if(rodAlpha<1)g.Pop();
            }
            if(!gearOnly)LakeForeground(success);
            if(success && t<DropEnd){
                double k=Ease(t/.85);
                if(t>=.36 && t<1.05){
                    g.PushOpacity(Ease((t-.36)/.14)*(1-Ease((t-.55)/.5)));
                    Water(265,Waterline,Now,0,t/.66);g.Pop();
                }
                if(k>=1 && t<DropStart){
                    int sparks=2+Fishery.Rank[landed]*2;
                    for(int i=0;i<sparks;i++)Star(257+Math.Cos(i*Math.PI*2/sparks+Now)*58,137+Math.Sin(i*Math.PI*2/sparks+Now)*42,3+i%3);
                    double labelX=RoomWidth-77;
                    if(FishLeft)g.PushTransform(new ScaleTransform(-1,1,labelX,0));
                    CatchLabel(landed,labelX,192);
                    if(FishLeft)g.Pop();
                }
                Point center;double width,tilt;
                CatchPose(t,out center,out width,out tilt);
                if(t>=DropStart){
                    if(!LandingInStock)return;
                    double u=(t-DropStart)/(DropEnd-DropStart);
                    int slot=FillCreel(false)-1;
                    if(slot<0)return;
                    Point target=FishSlot(slot);
                    var end=new Point(CreelX+target.X*CreelScale,CreelY+target.Y*CreelScale);
                    // Clear the character's face, then descend beside her hair.
                    center+=u*(end-center)+new Vector(-56*Pulse(u),-4*126*u*(1-u));
                    width+=(SlotWidth(slot)*CreelScale-width)*Ease(u/.81);
                    tilt+=(SlotAngle(slot)-tilt)*u-22*Math.Sin(2*Math.PI*u);
                }
                g.PushClip(new RectangleGeometry(new Rect(0,0,326,285)));
                FishIcon(landed,center.X,center.Y,width,tilt);g.Pop();
            }
        }
    }
}
