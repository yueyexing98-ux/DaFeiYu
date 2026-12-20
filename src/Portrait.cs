using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // Local coordinates run from the tip of the cowlick (-54) to the
        // bottom of the curls (+76). The head pivots between the two ears.
        const string HairInk="18234B", Lash="291F39";
        static LinearGradientBrush Tints(string a,string b,string c,double at=.56){
            var brush=Grad(a,c);
            brush.GradientStops.Add(new GradientStop(C(b),at));
            brush.Freeze();
            return brush;
        }
        // Keep the art brushes lazy: the other Face partials own the UI palette.
        static class Tones {
            public static readonly Brush Curl=Tints("243161","3F5EAD","73A9EE",.71),
                Wave=Tints("27366D","465DA7","5F90DE",.68),
                Tie=Tints("4CB8EF","438BD2","24558F"),
                Wing=Tints("F0E8EF","D4DBF3","9DAADA"),
                Lace=Tints("FFFAEC","FFF8F5","D5CDE0",.45),
                Skin=Tints("F4B7A6","FFE3D6","FFF6E9",.60),
                Fringe=Tints("35457E","5267AE","6777AD",.65),
                Bang=Tints("374885","5368AD","7B87BA",.65),
                Iris=Tints("15224D","3554A7","76DEFF",.62),
                WhiteEye=Tints("AC9FBE","FFFBF4","FFFCF7",.39),
                Fin=Tints("26396E","455EA2","728ED1");
            public static readonly Brush Rouge=RougeBrush();
            static Brush RougeBrush(){
                var brush=new RadialGradientBrush(C("EBFF8F87"),C("00FC8C79"));
                brush.GradientStops.Add(new GradientStop(C("77FF9887"),.48));
                brush.Freeze();return brush;
            }
        }
        static DrawingGroup fullBack,ringlet,earFin,ribbon,ruffleBand,plume,iris,starPupil,lidFold;
        DrawingGroup Cel(Action draw){
            var group=new DrawingGroup();var prior=g;
            try{using(var layer=group.Open()){g=layer;draw();}}
            finally{g=prior;}
            group.Freeze();return group;
        }
        void InkShape(string path,Brush fill,string edge=null,double width=1){
            g.DrawGeometry(fill,edge==null?null:Stroke(B(edge),width),Geometry.Parse(path));
        }
        void SideCurl(){
            // A loose strand ends in the hollow between two locks.
            Fill("M34,10 C39,25 53,26 50,43 C50,35 43,32 40,30 Q35,26 34,10 Z","33477E",HairInk,.95);
            InkShape("M29,10 C34,26 38,32 53,42 C67,53 55,65 46,62 C55,59 57,51 46,46 C47,53 38,65 50,66 Q55,67 53,63 C57,64 56,73 49,74 Q43,75 40,71 Q40,76 45,76 C34,81 31,70 27,68 C10,58 21,43 25,39 Q32,30 29,10 Z",Tones.Curl,HairInk,1.15);
            Fill("M30,15 C33,37 12,43 25,64 Q18,50 31,43 Q27,49 30,59 C34,44 43,46 43,38 Q31,31 30,15 Z","72212E61");
            InkShape("M31,22 Q34,35 44,40 C53,49 40,58 46,65 Q47,67 52,68 Q47,71 42,68 Q45,72 48,72 C43,78 40,74 39,68 Q38,72 42,76 C36,76 33,68 35,61 C39,49 28,49 31,39 Z",Tones.Curl);
            Fill("M36,31 C40,42 52,44 55,49 Q53,45 49,43 Z M36,38 C35,48 27,50 30,60 C29,51 37,49 36,38 Z M41,42 Q50,49 44,56 Q48,50 41,42 Z M38,65 Q38,73 46,75 Q41,77 38,73 Z","57223364");
            Fill("M38,64 C38,54 50,52 44,44 Q50,48 45,54 Q40,60 42,65 Q44,69 49,68 C43,72 39,68 38,64 Z M31,58 Q29,53 35,49 Q32,52 34,55 Q35,56 31,58 Z M50,44 Q62,52 52,60 Q60,53 50,44 Z","3BA1DCFF");
            Fill("M43,73 Q48,75 51,70 Q50,74 43,73 Z M46,60 Q52,61 53,55 Q53,61 46,61 Z","665DA0E9");
            Shape("M26,39 C15,54 33,56 28,66 M48,40 C54,43 61,49 58,55","65314479",.65);
        }
        static double TurnTo(double before,double after,double t){return before+(after-before)*t;}
        // The two curls gather behind the neck. All their painted details
        // travel with them at the same scale, including the loose tips.
        static double HairTrail(double profile,int side){
            return -(side*profile>0?47:4)*profile;
        }
        void BackMass(double profile){
            // The dark underlayer fills the rounding of the crown as the
            // lace turns away. Only the long ends trail behind the shoulders.
            double round=EaseDepth(3.9*Math.Abs(profile));
            Func<double,double,Point> at=(x,y)=>new Point(x-profile*
                (19+.40*x*Math.Sign(profile))*EaseDepth((y-9)/38),y);
            var back=new StreamGeometry();
            using(var c=back.Open()){
                c.BeginFigure(at(-39,9),true,true);
                c.BezierTo(at(-42-9.1*round,-16),at(-26-6.8*round,-35),at(-3,-36),true,true);
                c.BezierTo(at(21+8.2*round,-38),at(42+8.6*round,-19),at(39,8),true,true);
                c.BezierTo(at(38,25),at(47,36),at(41,47),true,true);
                c.BezierTo(at(36,57),at(42,67),at(34,73),true,true);
                c.QuadraticBezierTo(at(31,72),at(29,69),true,true);
                c.QuadraticBezierTo(at(28,74),at(21,74),true,true);
                c.QuadraticBezierTo(at(25,71),at(22,67),true,true);
                c.QuadraticBezierTo(at(0,61),at(-22,67),true,true);
                c.QuadraticBezierTo(at(-25,71),at(-21,74),true,true);
                c.QuadraticBezierTo(at(-28,74),at(-29,69),true,true);
                c.QuadraticBezierTo(at(-31,72),at(-34,73),true,true);
                c.BezierTo(at(-42,68),at(-36,57),at(-42,47),true,true);
                c.BezierTo(at(-51,31),at(-40,26),at(-39,9),true,true);
            }
            g.DrawGeometry(Tones.Wave,Stroke(B(HairInk),1.28),back);
            var shade=new StreamGeometry();
            using(var c=shade.Open()){
                c.BeginFigure(at(-33,5),true,true);
                c.BezierTo(at(-26,21),at(-32,38),at(-41,46),true,true);
                c.BezierTo(at(-34,44),at(-25,39),at(-26,30),true,true);
                c.QuadraticBezierTo(at(-25,48),at(-34,71),true,true);
                c.QuadraticBezierTo(at(-31,67),at(-30,62),true,true);
                c.QuadraticBezierTo(at(-27,72),at(-24,71),true,true);
                c.QuadraticBezierTo(at(-26,65),at(-22,62),true,true);
                c.QuadraticBezierTo(at(0,69),at(22,62),true,true);
                c.QuadraticBezierTo(at(26,65),at(24,71),true,true);
                c.QuadraticBezierTo(at(27,72),at(30,62),true,true);
                c.QuadraticBezierTo(at(31,67),at(34,71),true,true);
                c.BezierTo(at(29,55),at(25,44),at(26,30),true,true);
                c.QuadraticBezierTo(at(31,45),at(41,46),true,true);
                c.BezierTo(at(30,34),at(28,23),at(33,5),true,true);
            }
            g.DrawGeometry(B("26376F"),null,shade);
        }
        // The outer locks swing behind the shoulders when the body turns.
        void HairBehind(PuppetPose p){
            if(fullBack==null)fullBack=Cel(()=>BackMass(0));
            if(ringlet==null)ringlet=Cel(SideCurl);
            double u=p.Yaw,lag=p.Sway,k=p.FrontRest?0:Math.Abs(p.FaceTurn);
            double profile=p.FrontRest?0:p.FaceTurn;
            // The ends hang toward the floor even when the skull tilts.
            // The ringlets bunch at the shoulders as she settles to sleep.
            double sit=p.Sit;
            double gravity=-p.Roll*(.24+.65*sit);
            g.PushTransform(new RotateTransform(gravity,0,8));
            g.PushTransform(new ScaleTransform(1+.055*sit,1-.22*sit,0,7));
            At(-4.4*u*(1-k)-18*profile,-2*k,1,-.48*lag+3*profile);
            g.PushTransform(new ScaleTransform(1-.14*k,1+.15*k));
            if(p.FrontRest && p.FaceTurn!=0)BackMass(p.FaceTurn);
            else g.DrawDrawing(fullBack);
            g.Pop();g.Pop();
            for(int side=-1;side<=1;side+=2){
                double far=side*u;
                bool leading=side*p.FaceTurn>0;
                double x=-5*u*(1-k)+(p.FrontRest?HairTrail(p.FaceTurn,side):-(leading?35:19)*profile);
                At(x,1+1.2*k,.995,-.76*lag+1.3*u);
                g.PushTransform(new ScaleTransform(side*TurnTo(1-.125*far,leading?.58:1,k),1-.045*far+.02*k));
                g.DrawDrawing(ringlet);g.Pop();g.Pop();
            }
            g.Pop();g.Pop();
        }

        void WingArt(){
            InkShape("M-6,-4 C1,-5 7,8 19,6 Q19,10 14,11 Q14,14 9,14 Q7,18 2,15 Q-2,19 -6,15 Z",Tones.Wing,HairInk,1.15);
            Fill("M-5,2 Q6,7 18,7 Q16,10 10,10 L14,11 Q10,13 5,11 L7,14 Q3,13 0,11 L-4,14 Z","6A6579AD");
            InkShape("M-7,-7 C4,-8 5,4 19,6 Q15,11 8,8 Q10,10 11,10 Q7,11 4,9 Q5,11 6,11 Q-4,11 -7,7 Z",Tones.Fin,HairInk,1.06);
            Fill("M0,-3 Q6,5 15,6 Q10,7 6,5 Q8,8 10,8 Q4,7 0,1 Z","5E95C6FD");
            Shape("M14,11 Q11,11 9,10 M9,14 L6,12 M2,15 L0,12","808194C1",.68);
            Shape("M5,10 L7,12 M10,9 L13,10 M0,12 Q1,14 2,14","F9F7FC",1.2);
        }
        void BowArt(){
            InkShape("M0,0 Q4,-5 6,-5 Q9,-1 6,1 Q7,3 6,6 Q4,6 0,2 Q-3,8 -5,6 Q-7,3 -6,1 Q-8,-4 -6,-5 Q-5,-6 0,0 Z",Tones.Tie,HairInk,1.04);
            Fill("M1,1 Q4,-2 6,-2 L3,1 L5,3 Z M-1,1 Q-4,-3 -6,-2 L-4,1 L-6,2 Z","3166A6");
            Shape("M3,-2 L5,-3 M-3,-1 L-5,-3","80CFF7",.82);
            Dot(0,.6,1.92,"253461");Dot(0,.6,1.46,"E2A056");Dot(-.3,.2,.96,"FFE9A9");
        }
        void Ear(PuppetPose p,int side,bool bow,bool overHair=false){
            if(earFin==null)earFin=Cel(WingArt);
            if(ribbon==null)ribbon=Cel(BowArt);
            double far=Math.Max(0,p.Yaw*side),near=Math.Max(0,-p.Yaw*side);
            double x=side*(36-14*near*near-1.5*far-6*far*far);
            double k=p.FrontRest?0:Math.Abs(p.FaceTurn);
            bool front=p.FaceTurn*side<0;
            x=TurnTo(x,side*(front?30.3:28),k);
            double y=TurnTo(.6-1.4*p.Pitch+Math.Max(0,p.Puff)*.36,-.45,k);
            if(p.FrontRest){
                // The far fin slips behind the cheek. The near one stays
                // attached to its bow without magnifying as it comes forward.
                double turn=Math.Abs(p.FaceTurn);
                if(front)x=side*(36-10*turn);
                else if(bow)x=side*(36-8*Ramp(turn,.1,.55));
                else if(turn!=0)x=side*(36-26*turn);
                y+=bow?-.28:2.05;
            }
            At(x,y,1,side*(p.Smile*-4+p.Brow*-2+p.Tuft*.26));
            g.PushTransform(new ScaleTransform(side*TurnTo(1-.79*far+.79*near*near,front?1.59:.18,k),1-.18*far));
            if(overHair){
                // The ribbon holds the base of the fin. Reveal it from
                // behind the temple with a moving edge, not a scaled fin.
                var edge=new StreamGeometry();
                double seam=2.7-4.5*Math.Abs(p.FaceTurn);
                using(var c=edge.Open()){
                    c.BeginFigure(new Point(seam,-5),true,false);
                    c.BezierTo(new Point(seam-.6,1),new Point(seam+.7,9),new Point(seam-2,16.25),true,true);
                    c.LineTo(new Point(20,18),false,true);
                    c.LineTo(new Point(20,-8),false,true);
                }
                g.PushClip(edge);g.DrawDrawing(earFin);g.Pop();
                g.DrawGeometry(null,Stroke(B(HairInk),1),edge);
            }else if(!bow){
                g.DrawDrawing(earFin);
            }
            else{
                g.PushTransform(new ScaleTransform(TurnTo(.91-.11*near,.71,k),.91));
                At(.6,-2,1,-12+11*k);g.DrawDrawing(ribbon);g.Pop();g.Pop();
            }
            g.Pop();g.Pop();
        }
        static DrawingGroup laceFold,turnedLace;
        void Ruffles(){LaceArc(0);}
        void LaceArc(double turn){
            if(laceFold==null)laceFold=Cel(LaceFold);
            double arc=1-.232*turn;
            g.PushTransform(new ScaleTransform(arc,1));
            InkShape("M-39,1 C-43,-19 -27,-42 0,-41 Q35,-41 39,1 L32,0 Q29,-30 0,-30 Q-28,-30 -32,0 Z",Tones.Lace,HairInk,1.1);
            g.Pop();
            for(int i=-5;i<=5;i++){
                double angle=15*i,rad=angle*Math.PI/180;
                At(36.5*arc*Math.Sin(rad),-1.8-34*Math.Cos(rad),1,angle);
                g.DrawDrawing(laceFold);
                g.Pop();
            }
        }
        void LaceFold(){
            InkShape("M-5.7,3 C-7,-1 -6,-6 -3,-5 Q-1,-8 2,-5.7 Q6,-6 6,1 L5,5 L-4,5 Z",Tones.Lace,"8B819F",.75);
            Fill("M-5,1 Q-3,2 -3,-3 Q0,-4 -1,.5 L2,3 Q2,-4 4,-3 L5,4 H-5 Z","779382AE");
            Fill("M-4,-1 Q-4,-5 -1,-5 Q-3,-3 -2,1 Z M2,-5 Q5,-5 4,-1 Z","FFFFFF");
            Shape("M-4,3 Q0,1 5,3","CFB8BCDC",1);
        }
        static Point PlumeContour(double t,double side,double edge){
            // Evaluate the original inner cubic and outside cubic + tip.
            double u=1-t;
            Point inner=new Point(-u*u*u-12*u*u*t-81*u*t*t-29*t*t*t,-39*u*u*t-18*u*t*t+6*t*t*t);
            double v=t<.74?t/.74:(t-.74)/.26,w=1-v;
            Point outer=t<.74?
                new Point(w*w*w+3*w*w*v-54*w*v*v-28*v*v*v,.2*w*w*w-51*w*w*v-51*w*v*v-6*v*v*v):
                new Point(-28*w*w-68*w*v-29*v*v,-6*w*w+6*w*v+6*v*v);
            var point=outer+(inner-outer)*(.5+.5*edge*side);
            point.X*=side;
            return point;
        }
        // A strand rooted under the centre of the lace. The near edge is
        // always at least a few units wide in the end-on view. Projecting
        // a centre curve and its normal avoids a zero-width mirror frame.
        static double CurlHeading(PuppetPose p){
            double turn=-.68*p.Profile-.32*p.TailTurn;
            return 1-2*Ramp(turn,0,.96);
        }
        static Point StrandPoint(double s,double t,double edge){
            double u=1-t,h=1-s*s;
            var a=new Vector(-1.7*s,-15.9+7.8*h);
            var b=new Vector(-29.7*s+4.1*h,-12.4-2.8*h);
            var c=new Vector(-29.1*s,5.6-25.6*h);
            Vector centre=a*(3*u*u*t)+b*(3*u*t*t)+c*(t*t*t);
            Vector tangent=a*(u*u)+(b-a)*(2*u*t)+(c-b)*(t*t);
            Vector n=new Vector(tangent.Y,-tangent.X);
            double width=(1.09*u+3.08*Math.Pow(Math.Sin(Math.PI*t),.7));
            var strand=new Point()+centre+n*(edge*width/Math.Max(.001,tangent.Length));
            double fit=Ramp(Math.Abs(s),.62,1);
            if(fit>0)strand+=(PlumeContour(t,Math.Sign(s),edge)-strand)*fit;
            return strand;
        }
        static Geometry StrandLayer(double s,double start,double end,double a,double b){
            var path=new StreamGeometry();
            const int steps=24;
            using(var c=path.Open()){
                c.BeginFigure(StrandPoint(s,start,a),true,true);
                for(int i=1;i<=steps;i++)
                    c.LineTo(StrandPoint(s,start+(end-start)*i/steps,a),true,true);
                for(int i=steps;i>=0;i--)
                    c.LineTo(StrandPoint(s,start+(end-start)*i/steps,b),true,true);
            }
            return path;
        }
        void TurningCurl(double s){
            g.DrawGeometry(Tones.Fringe,Stroke(B(HairInk),1.32),StrandLayer(s,0,1,-1,1));
            g.DrawGeometry(B("273967"),null,StrandLayer(s,.14,.978,.22*s,.89*s));
            g.DrawGeometry(B("819CE1"),null,StrandLayer(s,.484,.738,-.61*s-.13,-.61*s+.13));
        }
        void Cowlick(PuppetPose p,double u,double profile,double k){
            double s=CurlHeading(p);
            double root=-7.6*u*(1-k)-2.2*profile-2.15*p.FaceTurn;
            At(root,-39-.23*p.Pitch-2.1*k,1+.24*k+(p.FrontRest?.058:0),p.Tuft*.54);
            if(Math.Abs(s)>=1){
                if(plume==null)plume=Cel(()=>TurningCurl(1));
                Pin(0,0,Math.Sign(s),1);
                g.DrawDrawing(plume);g.Pop();
            }else TurningCurl(s);
            g.Pop();
        }

        void IrisArt(){
            g.DrawEllipse(Tones.Iris,Stroke(B("243463"),.87),new Point(),5.1,6.25);
            Fill("M-4.4,1 Q-3,4 -2,3 Q1,5 4.6,.6 C4,7 -4,8 -4.4,1 Z","509CF1");
            Fill("M-3.3,3 L-2.3,3.6 L-2.5,2 L-1.1,4 L.3,3 L1.4,4 L2.6,2 L2.5,3.3 L4,2.4 Q3,5 0,5.9 Q-2.6,5.5 -3.3,3 Z","79DAFF");
            Oval(0,-1,2.72,4.1,"24366F");Oval(0,-1.5,1.82,3.15,"14234E");
            Fill("M-4,-2 Q0,-5 4,-1 Q2,-7 0,-6 Q-4,-5 -4,-2 Z","8E122045");
            Oval(.1,4.9,1.5,.75,"C9FFFF");
            Dot(3.27,2.35,.55,"AAEAFD");
            Dot(-2.8,-2.93,1.45,"FFFEF9");Dot(-.5,-3.9,.53,"FFFCF7");
            Dot(2.06,1.7,.96,"FDFEFD");Dot(-2.5,2.4,.55,"BBFFFFFF");
        }
        static DrawingGroup restingIris;
        void FrontIrisArt(){
            var blue=Tints("141E4A","3B59A3","8BE2FF",.52);
            g.DrawEllipse(blue,Stroke(B("233664"),.65),new Point(),5.58,6.23);
            Fill("M-5.12,-.28 Q-4.4,2.5 -2.16,2.04 Q.58,4.14 4.86,.27 Q4.31,5.9 .09,6.09 Q-4.31,5.62 -5.12,-.28Z","64B2EF");
            Fill("M-4.06,3.04 Q-1.72,4.47 -.7,3.49 L0,4.42 Q1.32,3.21 2.27,3.67 L4.28,2.49 Q2.69,5.88 -.24,5.94 Q-3.62,5.41 -4.06,3.04Z","A0E7FF");
            Oval(0,-1.18,2.33,3.88,"233771");Oval(.12,-1.9,1.43,2.62,"121E47");
            Fill("M-5.02,-2.22 Q-.51,-5.64 5.13,-2.06 C4.82,-7.75 -4.73,-7.88 -5.02,-2.22Z","A1101B43");
            Dot(-2.41,-3.43,1.16,"E8F4FFFF");Dot(-.61,-3.99,.49,"DDF6FEFF");
            Oval(-.3,4.62,1.55,.73,"E2FCFF");Dot(2.69,2.03,.53,"D5F7FFFF");
        }
        void StarArt(){
            Fill("M0,-4.6 L1.1,-1.5 L4.3,-.9 L1.8,1.1 L2.6,4.2 L0,2.6 L-2.6,4.2 L-1.8,1.1 L-4.3,-.9 L-1.1,-1.5 Z","FFD866","FFFFD8",.65);
            Fill("M0,-3 L.7,-.8 L2.9,-.5 L0,0 L-1.5,2.6 L-1,.7 L-2.7,-.6 L-.9,-.9 Z","FFFFE6");
        }
        void EyeLidFold(){
            Shape("M5,4 Q7.4,2 7,0","DC9D89",.68);
            Shape("M-5,-7.8 Q1,-11.8 5,-8","BBAA7372",.58);
        }
        void AnimeEye(PuppetPose p,int side){
            if(iris==null)iris=Cel(IrisArt);
            double u=p.Yaw,far=Math.Max(0,side*u);
            double x=18.7*u+side*(13.05-2.8*u*u);
            double y=15.65+3.9*p.Pitch-.67*far;
            double width=1-.49*far*far;
            double k=Math.Abs(p.FaceTurn),away=side*p.FaceTurn>0?1:0;
            // The rounder front eyelids and wider iris project toward the same
            // narrow profile as the head turns. Keep the far eye foreshortened.
            double front=p.FrontRest?1-k:0;
            double eyeStyle=p.FrontRest?.24+.76*k*away:k;
            double eyeX=p.FrontRest?(away>0?30.17:11.35):(away>0?35.6:12.5);
            x=TurnTo(x,Math.Sign(p.FaceTurn)*eyeX,k);
            y=TurnTo(y,(away>0?13.5:15.2)+1.95*p.Pitch,k);
            if(p.FrontRest)y+=k*(away>0?1.9:1.85);
            double eyeWidth=p.FrontRest?(away>0?.405:.995):(away>0?.375:1.1);
            width=TurnTo(width,eyeWidth,k);
            width+=.035*front;x+=(side*.31-.35)*front;y+=.27*front;
            // A deliberate wink fades out as both eyes close.
            double wink=side<0?p.Wink*(1-p.Blink):0;
            double closed=1-((1-p.Blink)*(1-wink)),open=1-closed;
            double happy=Math.Max(p.Smile,0)*(1-eyeStyle),sad=Math.Max(-p.Smile,0);
            At(x,y);
            g.PushTransform(new ScaleTransform(side*width,1-.1*away*k));

            // Eyebrows tilt into an arch for a startled look, or pinch at
            // the inside corner when concentrating.
            At(0,-13.3-2*p.Brow-1.5*sad-3.1*k,1,-7*happy+16*sad+15*Math.Min(0,p.Brow));
            Fill("M-6,.5 Q1,-2.8 7,.1 Q2,-1 -6,1.2 Z","6F4C5C");
            g.Pop();
            var a=new Point(-7.35,.84-(3.64+2.24*eyeStyle)*open-.45*sad);
            var z=new Point(7.25,.5-(3.2+1.5*eyeStyle)*open+.2*p.Brow);
            a.Y+=1.05*open*front;z.Y+=1.21*open*front;
            // Expression belongs to the whole face. Projecting the far eye
            // must never turn a smiling crescent into a sleeping one.
            double cheer=Math.Max(0,Math.Min(1,(p.Smile-.25)/.48))*(1-p.Sit);
            cheer=Math.Max(cheer,wink);
            // A resting lid bows down. A cheerful or deliberately winking
            // eye closes in an upward crescent, along the cheek.
            double lid=(5.4-8.1*cheer)*closed-open*(8.7+p.Brow-1.6*happy-.5*p.Puff);
            lid+=(1.13*front-.49*p.Worried)*open;
            // The fringe hides the inner brow. Carry its tilt through the lash line.
            double pinch=p.Scowl*open;
            a.Y+=4.16*pinch;z.Y-=1.4*pinch;
            var b=new Point(-4.9,lid+1.05*open+5.8*pinch);
            var d=new Point(3.7,lid-(.35-.8*eyeStyle)*open+.84*pinch);
            if(open>.005){
                var mask=new StreamGeometry();
                using(var c=mask.Open()){
                    c.BeginFigure(a,true,true);
                    c.BezierTo(b,d,z,true,true);
                    double rim=lid-1.10*open*front+3.2*p.Worried*open;
                    c.BezierTo(new Point(6.6,rim+18*open),new Point(-7,rim+17.5*open),a,true,true);
                }
                g.DrawGeometry(Tones.WhiteEye,null,mask);
                g.PushClip(mask);
                At(TurnTo(.15+side*(p.GazeX*1.74-.7*u),away>0?.55:-1.45,k),(p.FrontRest?TurnTo(.11,.45,k):.45)+1.56*p.GazeY,1);
                g.PushTransform(new ScaleTransform(side,1));
                g.PushTransform(new ScaleTransform(1-.185*eyeStyle-.19*p.Worried,1+.035*eyeStyle-.18*p.Worried));
                if(p.FrontRest){
                    if(restingIris==null)restingIris=Cel(FrontIrisArt);
                    g.DrawDrawing(restingIris);
                }else g.DrawDrawing(iris);
                if(k>0 && !p.FrontRest){
                    g.PushOpacity(k);
                    g.DrawEllipse(Tones.Iris,null,new Point(),5.1,6.48);
                    Oval(-.6,.4,1.36,2.5,"26366D");
                    Oval(0,4.3,2.37,1.9,"86C9FF");
                    Dot(-2.87,-2,.76,"BCD5E8FF");g.Pop();
                }
                g.Pop();
                if(p.Stars>.002){
                    if(starPupil==null)starPupil=Cel(StarArt);
                    At(0,-.5,p.Stars,-4+p.Tuft*.35);
                    g.DrawDrawing(starPupil);g.Pop();
                }
                g.Pop();g.Pop();
                g.Pop();
                // Outer lid, two fine skin folds, a tapered lower lash.
                At(0,0,open);
                if(lidFold==null)lidFold=Cel(EyeLidFold);
                g.DrawDrawing(lidFold);
                g.Pop();
            }
            var lashes=new StreamGeometry();
            using(var c=lashes.Open()){
                c.BeginFigure(a,true,true);
                c.BezierTo(b,d,z,true,true);
                c.LineTo(new Point(z.X-.25,z.Y+4.1*open),true,true);
                c.LineTo(new Point(z.X+1.54,z.Y+.38),true,true);
                c.QuadraticBezierTo(new Point(z.X+2.63,z.Y-.28),new Point(z.X+3.12,z.Y-1.95),true,true);
                c.LineTo(new Point(z.X+.95,z.Y-1.36),true,true);
                c.LineTo(new Point(z.X+1.5,z.Y-3),true,true);
                c.LineTo(new Point(z.X-.13,z.Y-2.23),true,true);
                c.BezierTo(new Point(3,lid-3.32+.87*closed+.84*pinch),new Point(-5.05,lid-2.08+.51*closed+5.8*pinch),a,true,true);
            }
            g.DrawGeometry(B(Lash),Stroke(B(Lash),p.FrontRest?TurnTo(.62,.4,k):.4),lashes);
            g.Pop();g.Pop();
        }
        static Point FaceMouth(PuppetPose p){
            return new Point(18.8*p.Yaw*(1-Math.Abs(p.FaceTurn))+(p.FrontRest?23.65:28.2)*p.FaceTurn,26.2+3.55*p.Pitch-.5*p.Puff-.62*p.Mouth);
        }
        void Lips(PuppetPose p){
            var pos=FaceMouth(p);
            double open=p.Mouth,smile=p.Smile,puff=p.Puff;
            // Preserve the two tiny ellipses through the whole breathing cycle.
            // Beyond that range their edges follow the same curves as the smile.
            double rest=0;
            if(p.FrontRest){
                double expression=Math.Max(0,Math.Max(smile-.18,.14-smile));
                rest=1-EaseDepth(Math.Max(Math.Max(3*expression,2*Math.Abs(p.FaceTurn)),2.5*Math.Max(open,puff)));
            }
            if(rest==1){
                Oval(pos.X-.32,pos.Y+.57,1.44,.69,"D98C84");
                Oval(pos.X-.30,pos.Y+.86,.82,.34,"FFBBB0");
                return;
            }
            double width=(1.55+Math.Abs(smile)*1.27+1.69*open)*(1-.13*puff)*(1-.19*p.Yaw*p.Yaw);
            width=TurnTo(width,1.44,rest);
            At(pos.X-.32*rest,pos.Y+TurnTo(-.43*smile,.57,rest),1-.55*Math.Abs(p.FaceTurn));
            var path=new StreamGeometry();
            double h=.34+1.56*smile-.98*p.Scowl;
            using(var c=path.Open()){
                c.BeginFigure(new Point(-width,0),open>0 || rest>0,true);
                if(rest>0){
                    // Elevate the upper quadratic to a cubic to match the oval.
                    double top=TurnTo((h-3.6*open)*2/3,-.92,rest);
                    double span=width*TurnTo(1.0/3,1,rest),offset=-.37*p.Yaw*(1-rest)*2/3;
                    c.BezierTo(new Point(offset-span,top),new Point(offset+span,top),new Point(width,0),true,true);
                }else c.QuadraticBezierTo(new Point(-.37*p.Yaw,h-3.6*open),new Point(width,0),true,true);
                double depth=TurnTo(h+3.95*open,.92,rest),spanBottom=width*(.75+.25*rest);
                c.BezierTo(new Point(spanBottom,depth),new Point(-spanBottom,depth),new Point(-width,0),true,true);
            }
            Brush lip=rest==0?B("A84652"):new SolidColorBrush(Color.FromRgb(
                (byte)(168+49*rest),(byte)(70+70*rest),(byte)(82+50*rest)));
            g.DrawGeometry(lip,Stroke(B("974450"),.59*(1-rest)),path);
            if(open>.005 || rest>0){
                g.PushClip(path);
                Oval(TurnTo(.16,.02,rest),TurnTo(h*.77+3*open,.29,rest),TurnTo(width*.82,.82,rest),
                    TurnTo(1.96*open,.34,rest),"FF8D91");
                if(rest>0){
                    g.PushOpacity(rest);Oval(.02,.29,.82,.34,"FFBBB0");g.Pop();
                }
                if(smile>.4 && open>.005){
                    double teeth=p.FrontRest?EaseDepth((smile-.4)/.23):1;
                    Oval(0,-1.39*open,width*.74*teeth,.92*open*teeth,"FFF8E9");
                }
                g.Pop();
            }
            g.Pop();
        }
        void Cheek(PuppetPose p,int side){
            double t=p.Yaw*side,far=Math.Max(t,0);
            At(TurnTo(14.5*p.Yaw+side*(16-1.8*p.Yaw*p.Yaw),Math.Sign(p.FaceTurn)*(side*p.FaceTurn>0?35:p.FrontRest?9.7:11),Math.Abs(p.FaceTurn)),22.7+3*p.Pitch-1.25*p.Puff);
            g.PushTransform(new ScaleTransform(1-.52*far,1+.26*p.Puff));
            g.PushOpacity(Math.Min(1,(p.FrontRest?TurnTo(.37,.52,Math.Abs(p.FaceTurn)):.52)+.46*p.Blush)*(1-(p.FrontRest?.25:.55)*Math.Abs(p.FaceTurn)));
            g.DrawEllipse(Tones.Rouge,null,new Point(),8,4.35);
            for(int i=-1;i<2;i++)Rule(1.35*i-.44,.57,1.35*i+.48,-.68,"A0EA897F",.5);
            g.Pop();g.Pop();g.Pop();
        }
        void Skin(PuppetPose p){
            double u=p.Yaw,tilt=p.Pitch,big=p.Puff;
            double shift=8.3*u*(1-Math.Abs(p.FaceTurn))+(p.FrontRest?4.7:8.8)*p.FaceTurn;
            u=TurnTo(u,Math.Sign(p.FaceTurn)*(p.FrontRest?1.08:1.31),Math.Abs(p.FaceTurn));
            // Wrap the jaw around the collar. Keep its lowest point at
            // the same height as the front pose throughout the turn.
            double turn=p.FrontRest?p.FaceTurn:0;
            double chin=13*u+2.8*turn;
            double jaw=12.3-4.7*Math.Abs(turn);
            double jawCenter=15*u+.64*turn;
            var contour=new StreamGeometry();
            using(var c=contour.Open()){
                c.BeginFigure(new Point(1.8*u,-26+tilt*3),true,true);
                c.BezierTo(new Point(29+shift,-28),new Point(31+shift,1),new Point(29.8+shift,12+tilt*3),true,true);
                c.BezierTo(new Point(28.4+shift+big*4+16*Math.Min(0,turn),28+tilt*4),new Point(jawCenter+jaw+2*big,33+3.9*tilt),new Point(chin,33+4*tilt),true,true);
                c.BezierTo(new Point(jawCenter-jaw-2*big,33+3.9*tilt),new Point(-28.4+shift-big*4+16*Math.Max(0,turn),28+tilt*4),new Point(-29.8+shift,12+tilt*3),true,true);
                c.BezierTo(new Point(-31+shift,1),new Point(-29+shift,-28),new Point(1.8*u,-26+tilt*3),true,true);
            }
            g.DrawGeometry(Tones.Skin,Stroke(B("57344B"),1),contour);
            g.PushClip(contour);
            if(turn!=0){
                // A narrow warm cast shadow gives the swept fringe depth.
                // Paint it beneath the lashes, clipped to the face.
                double k=Math.Abs(turn);
                g.PushOpacity(k*k);
                Pin(13*turn,2.7*tilt,Math.Sign(turn),1);
                Fill("M-13,-14 H20 V11 C10,14 3,8 1,-3 C.3,5 -5,9 -11,12 Z","40CE746C");
                g.Pop();g.Pop();
            }
            Cheek(p,-1);Cheek(p,1);
            AnimeEye(p,-1);AnimeEye(p,1);
            Lips(p);g.Pop();
        }

        // Project the controls of the fringe around the forehead, with the
        // lower tips carried further by rotation than the roots at the crown.
        struct HairProjection {
            readonly double yaw,pitch,side,drop,toss,profile,sweep;
            readonly bool fixedHead;
            public HairProjection(PuppetPose p,int s,bool rigid=false,bool forelock=false){
                fixedHead=p.FrontRest;
                sweep=fixedHead && forelock?p.FaceTurn:0;
                yaw=p.Yaw;pitch=p.Pitch;side=s;profile=fixedHead && rigid?0:p.FaceTurn;
                drop=p.Sway*.16;toss=p.Tuft*.03;
            }
            Point Map(double x,double y,double[] target,int index){
                double a=x*side,reach=Math.Abs(x);
                double high=Math.Max(0,Math.Min(1,-y/32));
                double center=(18.5-14.5*high*high)*yaw;
                double far=(a<0?-1:1)*yaw;
                double factor=1-.122*yaw*yaw-.077*far;
                double rim=Math.Min(1,Math.Max(0,(reach-20)/15));
                double shift=center*(1-rim)+rim*yaw*3.3;
                double scale=factor*(1-rim)+rim;
                double lift=1-.46*Math.Min(1,reach/36);
                double px=shift+a*scale,py=y;
                if(sweep!=0){
                    // Roots follow the top of the skull. The lower strands
                    // curl out over the brow and carry their glints with them.
                    double root=EaseDepth(-y/32);
                    double tip=EaseDepth((y+6)/17);
                    px+=sweep*(26.8-9.1*root-3.65*tip)-1.02*Math.Abs(sweep)*tip;
                    py-=Math.Abs(sweep)*(3.3*root+1.1*tip);
                }
                if(profile!=0){
                    double dir=Math.Sign(profile),k=Math.Abs(profile);
                    if(target!=null){
                        px=TurnTo(px,dir*target[index],k);
                        py=TurnTo(py,target[index+1],k);
                    }else if(fixedHead){
                        // The parting travels over the crown. Keep colour
                        // accents near the outer edge of each lock anchored.
                        px+=profile*(a*dir<0?13.5-4*rim:14.5-8*rim);
                    }else{
                        // Highlights stick to their respective locks.
                        double tex=a*dir;
                        double rx=tex<0?Math.Max(-20,21+tex*1.13):22+tex*.62;
                        px=TurnTo(px,dir*(rx-5*high),k);
                        py=TurnTo(py,tex>14&&y>0?.23*y:y-4*high,k);
                    }
                }
                return new Point(px+drop*Math.Max(0,(y-17)/28)+toss*lift*Math.Max(0,(y+13)/28),
                    py+pitch*(4-2*high)*lift*(1-.54*Math.Abs(profile)));
            }
            // Fixed-size cubic outlines only; no sample-dependent path cache.
            public Geometry Path(params double[] v){return TurnPath(null,v);}
            public Geometry TurnPath(double[] target,params double[] v){
                var curve=new StreamGeometry();
                using(var c=curve.Open()){
                    c.BeginFigure(Map(v[0],v[1],target,0),true,true);
                    for(int i=2;i<v.Length;i+=6)
                        c.BezierTo(Map(v[i],v[i+1],target,i),Map(v[i+2],v[i+3],target,i+2),Map(v[i+4],v[i+5],target,i+4),true,true);
                }
                return curve;
            }
        }
        static double EaseDepth(double u){
            u=Math.Max(0,Math.Min(1,u));return u*u*(3-2*u);
        }
        // The two parting points coincide at every angle. Keep the outside
        // arc against the lace while the temple moves across the cheek.
        static readonly double[] nearLock={
            11,-34.3, -12,-37.4,-27,-21.8,-27.9,-.6,
            -29,10,-26.5,18.4,-23,22.7, -23.7,20.2,-24,18,-23.6,15.4,
            -20.5,26.6,-10.8,33.5,2.3,32.8, -.2,31.6,-2.7,29.6,-3.2,27.3,
            .9,29.2,5.9,28,8,26.3, 3.4,26.3,.5,23,.3,19.6,
            -.2,14.9,1.9,12.2,4.1,9.9, 9.4,4.8,11.3,-1,12.35,-8.5, 13.6,-17.8,15.7,-28,11,-34.3
        };
        static readonly double[] farLock={
            11,-34.3, 29.5,-33.3,43.6,-18.5,43.3,-1.1,
            43.2,5,42.4,8.6,40.7,11.6, 41,9,40.9,7.8,40.2,5.7,
            39.9,11.9,37.6,15.4,34.1,17.6, 35.2,15.1,35.6,13.7,35.4,10.7,
            34.7,12.4,33.5,13.3,32.5,13.9, 34.3,10.5,34.2,7.1,32.7,3.4,
            31.4,-1,28,-3,25,-6, 20,-10,18,-13,15.1,-19, 12,-24,11.5,-29,11,-34.3
        };
        void TempleCurl(PuppetPose p,int side){
            // Small tip that curls down beside the collar.
            double depth=Math.Max(0,p.Yaw*side);
            bool near=side*p.FaceTurn<0;
            double show=1-EaseDepth((depth-.25+.13*Math.Abs(p.FaceTurn))/(.58-.24*Math.Abs(p.FaceTurn)));
            if(p.FrontRest && p.FaceTurn!=0){
                // Keep the short curls the same length. The far curl
                // disappears behind the jaw before it reaches the edge.
                show=near?1:1-EaseDepth(Math.Abs(p.FaceTurn)/.53);
                if(show<=.001)return;
                At((near?10:-8)*p.FaceTurn,near?0:-6*(1-show));
            }
            // Brush the loose tips back as the arms open. The roots stay
            // attached at the temple, and settle just after the wrist lowers.
            double lift=Articulated(p,side)?Ramp(p.Palm(side),.1,.63):0;
            g.PushOpacity(show);
            g.PushTransform(new ScaleTransform(1,(p.FrontRest && p.FaceTurn!=0?1:.34+.66*show)-.47*lift,0,22));
            var profileCurl=p.FrontRest?null:near?new double[]{-21,12, -25,28,-12,32,-6,35, 1,39,1,43,-4,45, 5,47,6,44,4,39, 3,35,1,34,-2,31, -13,27,-17,21,-21,12}:new double[]{38,3, 42,5,42,9,41,10, 40,14,40,16,39,17, 39,17,38,17,37,17, 40,16,40,13,40,11, 40,9,38,6,38,3};
            var curlMap=new HairProjection(p,side,true);
            var curl=curlMap.TurnPath(profileCurl,p.FrontRest?new double[]{
                23,16, 36,24,22,29,25,36, 26,39,30,40,30,38, 31,43,24,44,21,40, 17,35,24,30,21,27, 20,23,22,20,23,16
            }:new double[]{
                23,16, 38,16,32,28,26,31, 22,35,30,41,27,45, 27,41,21,46,18,41, 22,43,23,38,21,35, 17,31,21,24,23,16
            });
            g.DrawGeometry(Tones.Curl,Stroke(B(HairInk),.97),curl);
            var profileGleam=p.FrontRest?null:near?new double[]{-11,30, -3,37,4,40,-2,45, 5,42,2,37,-7,31}:new double[]{40,12, 40,13,40,14,38,16, 40,15,40,14,40,12};
            g.DrawGeometry(B("5AACDFFF"),null,curlMap.TurnPath(profileGleam,p.FrontRest?
                new double[]{23,32, 20,36,22,42,29,41, 23,43,19,37,23,32}:
                new double[]{22,31, 19,36,26,39,22,42, 26,39,21,34,26,30}));
            g.Pop();g.Pop();
            if(p.FrontRest && p.FaceTurn!=0)g.Pop();
        }
        void Fringe(PuppetPose p,int side){
            var h=new HairProjection(p,side);
            bool near=side*p.FaceTurn<0;
            if(!p.FrontRest || side*p.FaceTurn<=0)TempleCurl(p,side);
            double[] profileLock=p.FrontRest?(near?nearLock:farLock):near?new double[]{
                5,-38, -13,-39,-24,-23,-22,-4,
                -24,12,-21,20,-17,23, -16,21,-17,19,-17,17,
                -14,27,-5,31,6,32, 4,31,2,29,1,27,
                5,28,7,27,9,27, 5,24,3,23,2,19,
                0,15,-1,13,1,11, 10,7,15,-2,17,-10, 18,-29,14,-37,5,-38
            }:new double[]{
                5,-38, 27,-39,45,-21,47,-4,
                48,1,48,5,45,8, 45,6,45,4,44,1,
                44,8,41,13,38,16, 38,14,39,12,38,10,
                38,11,36,10,36,9, 37,7,37,5,37,2,
                37,-1,37,-4,36,-8, 33,-16,30,-22,25,-24, 15,-26,5,-26,5,-38
            };
            var lockHair=h.TurnPath(profileLock,0,-31, 18,-34,34,-18,36,-1,
                40,9,35,17,34,22, 33,21,33,20,33,19,
                32,26,27,30,21,32, 24,29,24,29,24,27,
                22,29,19,27,18,25, 23,25,22,24,23,21,
                26,16,20,11,18,8, 12,3,12,-3,9,-9, 5,-14,0,-22,0,-31);
            g.DrawGeometry(Tones.Fringe,Stroke(B(HairInk),.97),lockHair);
            g.PushClip(lockHair);
            g.DrawGeometry(B("66323E71"),null,h.Path(6,-24, 17,-23,22,-13,23,3, 22,-13,17,-24,5,-21));
            g.DrawGeometry(B("66233167"),null,h.Path(34,-6, 38,3,33,21,27,25, 30,19,29,18,29,15, 32,21,34,2,34,-6));
            g.DrawGeometry(B("6037457F"),null,h.Path(13,-11, 16,-4,21,3,19,8, 19,5,14,4,13,-11));
            g.DrawGeometry(B("444663B7"),null,h.Path(23,-21, 35,-9,34,6,26,23, 28,13,25,-12,23,-21));
            g.DrawGeometry(B("416688D6"),null,h.Path(17,-23, 20,-18,28,-4,24,13, 25,-9,16,-22,17,-23));
            g.DrawGeometry(B("6693AFFF"),null,h.Path(20,-16, 21,-17,24,-13,23,-12, 23,-11,19,-14,20,-16));
            g.DrawGeometry(B("447FA5EF"),null,h.Path(25,-15, 27,-14,28,-10,27,-9, 25,-8,23,-16,25,-15));
            if(near || p.FaceTurn==0)
                g.DrawGeometry(B("6F9CBAFF"),null,h.Path(24,22, 26,23,29,20,29,18, 29,21,28,24,24,22));
            g.Pop();
        }
        // Clip just the root shadows to the two moving crown arcs. There is
        // no clipping at the eyes, so the fringe can lift and settle freely.
        static Geometry CrownMask(double turn){
            double t=Math.Abs(turn),d=Math.Sign(turn);
            Func<double,double,double,double,Point> point=(x,y,u,v)=>
                new Point(d*TurnTo(x,u,t),TurnTo(y,v,t)+.66);
            var arc=new StreamGeometry();
            using(var c=arc.Open()){
                c.BeginFigure(point(-36,-1,nearLock[6],nearLock[7]),true,true);
                c.BezierTo(point(-34,-18,nearLock[4],nearLock[5]),point(-18,-34,nearLock[2],nearLock[3]),
                    point(0,-31,nearLock[0],nearLock[1]),true,true);
                c.BezierTo(point(18,-34,farLock[2],farLock[3]),point(34,-18,farLock[4],farLock[5]),
                    point(36,-1,farLock[6],farLock[7]),true,true);
                c.LineTo(new Point(45*d,26),true,true);
                c.LineTo(new Point(-36*d,26),true,true);
            }
            return arc;
        }
        void Forelock(PuppetPose p){
            double profile=p.FrontRest?0:p.FaceTurn;
            bool walking=p.FrontRest && p.FaceTurn!=0;
            if(walking)g.PushClip(CrownMask(p.FaceTurn));
            var h=new HairProjection(p,1,true,true);
            var profileBang=p.FrontRest?null:p.FaceTurn<0?new double[]{
                36,-9, 31,-33,14,-39,9,-20, 9,-16,9,-11,15,-8, 16,-7,17,-7,18,-6, 
                20,3,24,6,22,13, 23,13,25,11,27,8, 26,9,26,10,25,12, 32,9,38,3,36,-9}:new double[]{
                9,-20, 14,-39,31,-33,36,-9,
                38,3,32,9,25,12, 26,10,26,9,27,8,
                25,11,23,13,22,13, 24,6,20,3,18,-6,
                17,-7,16,-7,15,-8, 9,-11,9,-16,9,-20};
            var lockHair=h.TurnPath(profileBang,p.FrontRest?new double[]{
                -10,-11, -11,-34,9,-34,10,-9,
                11,-1,10,5,7,11, 7,8,6,7,6,6,
                5,10,4,12,6,16, 2,16,-1,13,-3,10,
                -3,11,-2,13,-1,14, -8,11,-12,0,-10,-11
            }:new double[]{
                -10,-11, -11,-34,9,-34,10,-9,
                10,-1,10,6,5,12, 6,9,6,9,5,8,
                4,12,4,13,5,16, 0,15,-3,12,-5,9,
                -5,11,-4,13,-3,14, -9,9,-12,1,-10,-11
            });
            g.DrawGeometry(Tones.Bang,Stroke(B("263565"),.92),lockHair);
            g.PushOpacity(1-Math.Abs(profile));
            g.DrawGeometry(B("FF3F538F"),null,h.Path(-11,-9, -8,-25,-7,-25,-1,-22, 4,-25,9,-18,10,-9, 14,-27,4,-33,-8,-28, -14,-25,-13,-22,-11,-9));
            g.DrawGeometry(B("9B172552"),null,h.Path(-16,-13, -15,-21,-8,-28,-3,-24, -9,-25,-14,-19,-16,-13));
            g.DrawGeometry(B("9B172552"),null,h.Path(1,-24, 4,-29,14,-21,16,-13, 12,-21,6,-25,1,-24));
            g.Pop();
            if(profile!=0){
                // Keep the turning highlights on the fringe, above the eyes.
                g.PushClip(lockHair);
                g.PushOpacity(Math.Abs(p.FaceTurn));
                g.PushTransform(new ScaleTransform(Math.Sign(p.FaceTurn),1));
                Fill("M-10,-26 Q12,-44 29,-26 Q34,-19 35,-12 Q25,-25 16,-8 Q15,-1 6,5 Q0,-12 -10,-26 Z","465B9B");
                Fill("M-1,9 Q-1,-29 14,-32 Q17,-33 19,-31 Q4,-28 -1,9Z","2E3D74");
                Fill("M37,-8 Q43,-2 41,9 Q44,4 43,1Z","31447F");
                g.Pop();g.Pop();g.Pop();
            }
            g.PushClip(lockHair);
            g.DrawGeometry(B("57314584"),null,h.Path(-8,-3, -9,2,-5,6,-3,10, -5,5,-8,0,-8,-3));
            g.DrawGeometry(B("76334583"),null,h.Path(6,-11, 8,-9,9,1,6,9, 8,6,11,1,6,-11));
            g.DrawGeometry(B("5F92B5FC"),null,h.Path(-9,-12, -7,-17,-6,-12,-5,-12, -5,-17,-2,-14,-1,-11, -2,-8,-4,-11,-5,-10, -6,-7,-9,-10,-9,-12));
            g.DrawGeometry(B("4E84A8FC"),null,h.Path(0,-12, 2,-14,3,-10,2,-9, 1,-8,-1,-10,0,-12));
            g.DrawGeometry(B("4E9FBFFF"),null,h.Path(4,-12, 5,-13,7,-11,6,-10, 5,-9,3,-10,4,-12));
            g.Pop();
            if(walking)g.Pop();
        }
        void Portrait(PuppetPose p){
            if(ruffleBand==null)ruffleBand=Cel(Ruffles);
            double u=p.Yaw;
            double profile=p.FrontRest?0:p.FaceTurn;
            double k=Math.Abs(profile);
            Cowlick(p,u,profile,k);
            At(-7.4*u*(1-k)+3.67*profile,-.22*p.Pitch-2.7*k);
            // As the temple turns away the lace recedes behind the new
            // swept fringe, still seated at the original crown height.
            double band=p.FrontRest?Math.Abs(p.FaceTurn):0;
            g.PushTransform(new ScaleTransform(TurnTo(1-.06*u*u,.88,k),1+.026*k));
            if(band==0)g.DrawDrawing(ruffleBand);
            else if(band==1){
                if(turnedLace==null)turnedLace=Cel(()=>LaceArc(1));
                g.DrawDrawing(turnedLace);
            }else LaceArc(band);
            g.Pop();g.Pop();
            Ear(p,-1,false);Ear(p,1,false);
            if(p.FrontRest && p.FaceTurn!=0)TempleCurl(p,Math.Sign(p.FaceTurn));
            // The face turns inside the hair mass; its far cheek is clipped
            // by the trailing locks instead of compressing the entire head.
            Skin(p);
            Fringe(p,-1);Fringe(p,1);Forelock(p);
            if(p.FrontRest && p.FaceTurn!=0)Ear(p,-Math.Sign(p.FaceTurn),false,true);
            for(int side=-1;side<=1;side+=2){
                double far=Math.Max(0,side*u);
                double visible=1-Math.Min(1,far*far*far*2.45);
                if(p.FrontRest && side*p.FaceTurn>0){
                    // The far bow passes behind the edge of the temple.
                    double turn=Math.Abs(p.FaceTurn);
                    if(turn>=.55)continue;
                    double edge=27+10*Ramp(turn,.04,.38);
                    g.PushClip(new RectangleGeometry(new Rect(side>0?edge:-60,-16,60-edge,32)));
                    Ear(p,side,true);
                    g.Pop();
                    continue;
                }
                if(visible>0){
                    if(visible<1)g.PushOpacity(visible);
                    Ear(p,side,true);
                    if(visible<1)g.Pop();
                }
            }
        }
    }
}
