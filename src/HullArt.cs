using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // Local x=0 is the left edge of the fishing viewport. The camera
        // tracks one uninterrupted deck through every exterior view.
        static readonly DrawingGroup[] hullCels=new DrawingGroup[5];
        static DrawingGroup sternCel;
        const string RustRed="AF7175";

        void HullFinish(){
            int tier=book.HullTier;
            if(hullCels[tier]==null)hullCels[tier]=Cel(()=>{
                At(DeckOffset,0);
                switch(tier){
                    case 1:PatchedHull();break;
                    case 2:LaunchHull();break;
                    case 3:SportHull();break;
                    case 4:LinerHull();break;
                }
                g.Pop();
            });
            double time=Now;
            // Clip the submerged part of the hull to the SAME moving crest as
            // the foam. The one-unit overlap hides subpixel antialias seams.
            var visible=new StreamGeometry();
            using(var cut=visible.Open()){
                cut.BeginFigure(new Point(-450,-20),true,true);
                cut.LineTo(new Point(-450,296),false,false);
                for(int x=-450;x<210;x+=6){
                    double a=HullCrest(x,time),b=HullCrest(x+6,time);
                    cut.QuadraticBezierTo(new Point(x+3,2*HullCrest(x+3,time)-(a+b)*.5+1.5),
                        new Point(x+6,b+1.5),false,true);
                }
                cut.LineTo(new Point(210,-20),false,false);
            }
            var contact=StemContact(tier,time);
            At(DeckOffset,0);
            BowPool(contact,time);
            g.PushClip(visible);At(-DeckOffset,0);
            g.DrawDrawing(hullCels[tier]);
            g.Pop();g.Pop();g.Pop();
            if(tier==1){At(-SternShift,0);BareStern();g.Pop();}
            At(DeckOffset,0);
            HullFoam(contact,time);
            g.Pop();
        }
        double boatLift,boatSin,boatCos=1;
        // A single slow swell for the deck, actor and fixtures. Buttons stay
        // in screen space. Inverse coordinates follow the last painted frame.
        void PushBoatMotion(double amplitude=1){
            double t=Now,weight=.50*amplitude*(1-.112*(book.HullTier-1));
            double angle=weight*(.265*Math.Sin(t*1.12+.36)+.094*Math.Sin(t*1.83-.9));
            boatLift=weight*(1.18*Math.Sin(t*1.52)+.42*Math.Sin(t*2.21+.68));
            boatSin=Math.Sin(angle*Math.PI/180);boatCos=Math.Cos(angle*Math.PI/180);
            var m=Matrix.Identity;
            m.Translate(-163,-FootY);m.Rotate(angle);m.Translate(163,FootY+boatLift);
            g.PushTransform(new MatrixTransform(m));
        }
        // Find the moving intersection on the painted bow, including the
        // flare of the stem. Each row is the actual quadratic in the cel.
        static readonly double[,] stems={
            {192,230,168,286,98}, {193,230,167,285,93},
            {194,227,163,287,83}, {194,221,192,296,120}
        };
        double HullCrest(double x,double t){
            // The hull rides the swell while the surface stays nearly level.
            return 291.54-.74*boatLift+.89*Math.Sin(.063*x+1.37*t)
                +.52*Math.Sin(.139*x-1.96*t+.64)+.18*Math.Sin(.282*x+2.05*t);
        }
        Point StemContact(int tier,double t){
            int j=tier-1;
            double lo=0,hi=1,x=0;
            for(int k=0;k<12;k++){
                double v=(lo+hi)*.5,u=1-v;
                x=u*u*stems[j,0]+2*u*v*stems[j,2]+v*v*stems[j,4];
                double y=u*u*stems[j,1]+2*u*v*stems[j,3]+v*v*305;
                if(y<HullCrest(x,t))lo=v;else hi=v;
            }
            return new Point(x,HullCrest(x,t));
        }
        // The far ripple disappears behind the hull. Nearer arcs run around
        // the stem and dissipate in the transparent space before the floats.
        void BowPool(Point contact,double t){
            double drift=1.7*Math.Sin(t*1.43)+.84*Math.Cos(t*2.17);
            Pin(contact.X,contact.Y,1+.021*drift,1);
            Fill("M-33,1 Q-15,-4 2,-4 L-5,-5 Q11,-6 27,-3.4 L18,-3 Q33,-3 43,-.4 L35,-.5 Q44,0 52,1.2 L38,2 Q32,5 14,5.3 L25,6.4 Q0,8 -21,6.6Z","724F98AF");
            Fill("M-18,-.4 Q-5,-4.9 20,-2.5 L14,-1.8 Q24,-2.1 36,0 Q30,2 12,2.4 L21,3 Q-1,6 -20,4Z","B575BDC6");
            Fill("M-25,1 Q-3,-2 16,-.6 Q9,2 19,2 Q9,4 -25,5Z","D347849B");
            WakeArc(2,0,32+drift,4.46,1.53,1.15,"AB99DBDE");
            WakeArc(4,.2,20-drift,4.93,1.15,.86,"D6F4FFF0");
            g.Pop();
        }
        static readonly Brush hullReflection=Tints("35407188","E3397089","9F78B9BE",.49);
        void HullFoam(Point bow,double t){
            // All three passes share the crest. Deep water rolls into a
            // broken reflection, then a thin meniscus laps over the planks.
            var shadow=new StreamGeometry();
            var wash=new StreamGeometry();
            var lace=new StreamGeometry();
            double step=(bow.X+450)/96;
            using(var a=shadow.Open())using(var b=wash.Open())using(var c=lace.Open()){
                var p=new Point(-450,HullCrest(-450,t));
                a.BeginFigure(new Point(p.X,p.Y-2.4),true,true);
                b.BeginFigure(p,true,true);
                for(int i=1;i<=96;i++){
                    double x=-450+step*i;
                    var q=new Point(x,HullCrest(x,t));
                    var m=new Point(x-step*.5,2*HullCrest(x-step*.5,t)-(p.Y+q.Y)*.5);
                    var lift=new Vector(0,-2.4);
                    a.QuadraticBezierTo(m+lift,q+lift,true,true);
                    b.QuadraticBezierTo(m,q,true,true);p=q;
                }
                a.BezierTo(bow+new Vector(1.2,-1.4),bow+new Vector(8,2),bow+new Vector(23,2.1),true,true);
                a.QuadraticBezierTo(bow+new Vector(15,4.7),bow+new Vector(-6,5.3),true,true);
                a.QuadraticBezierTo(bow+new Vector(5,6.3),bow+new Vector(12,6.5),true,true);
                a.QuadraticBezierTo(bow+new Vector(-5,9.8),new Point(bow.X-23,301.28-.8*boatLift),true,true);
                for(int i=0;i<21;i++){
                    double x=bow.X-23-i*28;
                    double y=301.28-.8*boatLift+.57*Math.Sin(x*.087+t*1.68);
                    a.QuadraticBezierTo(new Point(x-11,y+1.3),new Point(x-20,y+.36),true,true);
                    a.LineTo(new Point(x-15,y-.47),true,true);
                    a.QuadraticBezierTo(new Point(x-22,y-.92),new Point(x-28,y),true,true);
                }
                b.QuadraticBezierTo(bow+new Vector(7,1.66),bow+new Vector(18,1.1),true,true);
                b.QuadraticBezierTo(bow+new Vector(8,3.7),bow+new Vector(-4,2.3),true,true);
                for(int i=1;i<=48;i++){
                    double x=bow.X-step*2*i;
                    b.QuadraticBezierTo(new Point(x+step,HullCrest(x+step,t)+3.7+Math.Sin(t*2+x*.21)),
                        new Point(x,HullCrest(x,t)+2.2+.93*Math.Cos(x*.173-t*1.9)),true,true);
                }
                for(int i=0;i<20;i++){
                    double x=bow.X-19-31*i+5*Math.Sin(i*1.74+t*1.34);
                    double y=HullCrest(x,t),f=.5+.5*Math.Cos(1.62*t+i*2.41);
                    double width=4+11*f;
                    c.BeginFigure(new Point(x-width,HullCrest(x-width,t)+.68),true,true);
                    c.QuadraticBezierTo(new Point(x-width*.14,y-1.82*f),
                        new Point(x+width,HullCrest(x+width,t)+.15),true,true);
                    c.QuadraticBezierTo(new Point(x,y+1.59+.81*f),
                        new Point(x-width,HullCrest(x-width,t)+.68),true,true);
                }
            }
            g.DrawGeometry(hullReflection,null,shadow);
            g.DrawGeometry(B("B79CDEDA"),null,wash);
            g.DrawGeometry(B("EAF2FFF3"),null,lace);
            for(int i=0;i<18;i++){
                double x=bow.X-11-34*i+4.7*Math.Cos(i*2.34+t*1.13);
                double y=297.45+.75*Math.Sin(t*1.9-i*2);
                double w=.56+.38*Math.Cos(t*1.57+i*1.29);
                Pin(x,y,w,1);
                Fill("M-17,0 Q-7,-1.55 7,-.26 L4,.08 Q10,-.45 16,.14 Q11,1 0,.52 L-6,1Z","C69FDCD8");
                if(i%2==0)Fill("M-21,5.4 Q-12,3.65 3,4.4 L-1,4.8 Q11,4.7 14,5.4 Q1,6 -21,5.4Z","9F5799AD");
                g.Pop();
            }
            At(bow.X,bow.Y);
            // Small pressure wave: a thin forward lip, then backwash down
            // the near side. No fixed splash on a boat at rest.
            double push=.5+.5*Math.Sin(t*1.62+.63*Math.Sin(.87*t));
            Pin(0,0,.82+.24*push,.54+.58*push);
            Fill("M-26,1 C-17,3 -10,-.4 -5,-1 Q0,-2.1 3,-4 Q2,-1.6 11,-1 Q8,.5 19,.6 Q12,3 1,2 L5,3 Q-8,4.2 -26,1Z","A5DBD7");
            Fill("M-20,1.2 Q-12,1 -8,-.72 Q-4,-2.1 -2,-1.8 L3,-3.7 Q1.8,-1.2 12,-.56 L6,.2 Q9,1 16,.82 Q9,2.3 1,.9 Q-3,-.56 -10,1.36Z","F1FFF5");
            g.Pop();
            for(int i=0;i<2;i++){
                double v=Wrap(t*.34+i*.5,1);
                g.PushOpacity(Pulse(v));
                double r=14+32*v;
                WakeArc(-1,1.1,r,-.42,.94,1.13,"C264ABB9");
                WakeArc(0,.87,r,.13,.92,1.07,"EDF3FFF1");
                WakeArc(-1,.96,r,1.36,.94,.96,"D38ED0D2");
                g.Pop();
            }
            for(int i=0;i<7;i++){
                double v=Wrap(t*(.43+i*.015)+i*.31,1),s=Pulse(v);
                double x=9+i*5.2-8*v,y=(i%2==0?3.2:-2.7)+.68*Math.Sin(t*2+i);
                Oval(x,y,s*(2.7+i%3),.68*s,i%2==0?"D4ECFFF9":"CB8ACCD2");
            }
            g.Pop();
        }
        void RiggingLine(string path,double size){
            Shape(path,ShipInk,size+1.85);Shape(path,ShipWood,size);
        }
        void DeckPlanks(string color){
            // Perspective widens the foreground planks. Only the wide boards
            // and the cast shadow from the far rail break up the walking area.
            // Hold the near edge level through the boots and contact shadow
            // (x=114..178, y=238 +/- 4) before curving up to the bow.
            Fill("M-423,225 H136 Q166,225 193,226 L181,242 Q170,249 142,249 H-423Z",color,ShipInk,1.6);
            Fill("M-423,226 H149 L175,228 H-423Z","44734745");
            Shape("M-423,232 H105 Q145,232 172,229 M-423,240 H83 Q140,240 180,236 M-274,232 L-277,240 M-76,226 L-77,232 M53,232 L55,240","72734C44",.95);
        }
        void Patch(double x,double y,double angle){
            At(x,y,1,angle);
            Fill("M-17,-6 L17,-5 18,6 -18,6 -16,2Z",ShipWood,ShipInk,1.15);
            Fill("M-17,3 L17,4 17,5 -17,5Z","B78E70");
            Dot(-11,0,1.48,ShipInk);Dot(11,0,1.48,ShipInk);
            g.Pop();
        }
        void PatchedHull(){
            Fill("M-423,237 L191,231 Q168,286 98,305 H-423Z",ShipOak,ShipInk,1.8);
            Fill("M-423,266 H-44 Q87,269 170,258 Q160,268 151,273 Q106,283 30,281 H-423Z","B5896B");
            Fill("M-423,284 H42 Q96,284 144,277 Q127,297 97,303 H-423Z","735554");
            Shape("M-423,266 H-44 Q101,269 170,257 M-423,281 H29 Q108,283 149,273","554048",1.15);
            Fill("M-204,281 L-189,274 -195,274 -183,268 -190,273 -184,273Z M14,266 L25,261 21,258 36,254 26,258 30,262Z M94,283 L115,278 104,278 128,270 114,277 123,276Z","59434B");
            for(int x=-285;x<=83;x+=118){
                At(x,276,1,x<0?-5:5);
                Fill("M-5,-19 H5 V19 H-4Z","77737A",ShipInk,1.16);
                Dot(0,-8,1.5,"D2C8B4");Dot(0,12,1.5,"D2C8B4");g.Pop();
            }
            Fill("M192,230 Q168,286 98,305 L89,305 Q162,281 184,233Z","80574C",ShipInk,1.22);
            Shape("M184,241 Q166,274 125,292","D2A177",1.35);
            Patch(-241,273,-25);Patch(-94,272,20);Patch(24,274,-21);
            DeckPlanks("CFA982");
            Fill("M-423,246 H-128 L-84,245 -72,249 -63,246 38,248 C105,249 151,250 172,244 C185,240 188,223 196,225 L195,232 Q179,260 64,259 L42,257 H-423Z",ShipOak,ShipInk,1.6);
            Fill("M-423,247 H-128 L-84,246 -72,250 -63,247 38,249 C106,250 151,251 172,245 Q151,253 54,252 L-423,250Z","D5A578");
            At(133,251.6,1,-7);
            RiggingLine("M-3,-4 Q-4,2 -2,10 M2,-4 Q1,2 3,10 M7,-4 Q6,2 8,10",3.5);
            g.Pop();
        }
        void LaunchHull(){
            // A soft round stem, ivory clinker strakes and one navy boot stripe.
            Fill("M-423,237 L190,232 Q166,285 93,305 H-423Z","EAD9C4",ShipInk,1.8);
            Fill("M-423,251 H69 Q134,253 176,244 L167,260 Q94,273 28,270 H-423Z","F8E9D6");
            Shape("M-423,270 H23 Q119,271 167,260","B79680",1.1);
            Fill("M-423,283 H6 Q94,284 153,273 Q131,299 87,305 H-423Z",ShipNavy,ShipInk,1.15);
            Fill("M-423,283 H6 Q94,284 153,273 Q126,285 34,286 H-423Z",ShipBrass);
            Fill("M193,230 Q167,285 93,305 H78 Q157,282 186,232Z",ShipNavy,ShipInk,1.22);
            Shape("M178,251 Q160,276 126,291",ShipBrass,1.3);
            DeckPlanks(ShipWood);
            Fill("M-423,247 H88 C151,247 170,248 182,239 Q188,234 192,225 Q202,225 195,235 C181,259 131,260 19,260 H-423Z",ShipOak,ShipInk,1.7);
            Fill("M-423,248 H88 C151,248 170,249 182,240 Q189,234 193,226 C180,252 162,252 70,252 H-423Z","EAC590");
            for(int x=-342;x<=130;x+=78){
                double y=x>115?252:254;
                Dot(x,y,2.1,"604950");Dot(x,y-.4,1.49,ShipBrass);
            }
            // A slack rope between two capped posts. The starboard post
            // stands behind the rice bin even while the viewport is panning.
            RiggingLine("M-9,204 Q8,224 27,204",3.6);
            foreach(int x in new[]{-9,27}){
                At(x,226);
                Oval(0,1,9,1.5,"605B4040");
                Box(-5,-30,10,31,2,B(ShipOak),ShipInk);
                Fill("M-4,-28 H-1 V-2 H-4Z","C29273");
                Oval(0,-29,5,1.8,ShipInk);Oval(0,-29,4.2,1.1,ShipWood);
                RiggingLine("M-5,-22 Q0,-20 5,-22",3.5);g.Pop();
            }
            At(-9,220,1,14);
            g.DrawEllipse(null,Stroke(B(ShipInk),8),new Point(),9,9);
            g.DrawEllipse(null,Stroke(B(ShipCream),6),new Point(),9,9);
            for(int i=0;i<4;i++){
                At(0,0,1,i*90);
                Fill("M-5,-10.9 Q0,-13 5,-10.9 L2.6,-5.4 Q0,-6.6 -2.6,-5.4Z",RustRed);
                g.Pop();
            }
            g.Pop();
        }
        void SportHull(){
            // A continuous sweep of recessed glass follows the hard chine.
            Fill("M-423,238 H121 L194,227 Q163,287 83,305 H-423Z","ECEEE5",ShipInk,1.8);
            Fill("M-423,249 H86 Q144,247 185,239 Q146,269 45,269 H-423Z","CBD8D4");
            Fill("M-423,271 H46 Q111,272 167,255 Q135,281 42,280 H-423Z",ShipCream);
            Fill("M-423,282 H23 Q114,282 162,261 Q133,299 77,305 H-423Z",ShipSea,ShipInk,1.17);
            Fill("M-423,291 H56 Q115,291 146,275 Q110,300 75,305 H-423Z","5C7F83");
            Fill("M-423,257 H118 L97,271 H-423Z",ShipNavy,ShipInk,1.2);
            Fill("M-423,267 H102 L98,270 H-423Z",DustBlue);
            Fill("M-136,258 H-103 L-116,267 H-149Z M-35,258 H-12 L-25,267 H-48Z M35,258 H57 L44,267 H22Z M62,258 H72 L59,267 H49Z","68859A");
            for(int x=-381;x<=85;x+=64){
                At(x,257);Fill("M0,0 H6 L-3,14 H-9Z","E4EAE1");g.Pop();
            }
            Shape("M130,258 Q142,256 156,252",ShipNavy,3.6);
            Shape("M183,241 Q149,289 83,302",ShipNavy,2.1);
            Shape("M170,255 Q147,280 118,290",ShipSea,1.3);
            DeckPlanks("E8D2B4");
            Fill("M-423,246 H118 C169,246 175,247 192,224 Q201,222 195,231 Q179,255 108,255 H-423Z","547F80",ShipInk,1.6);
            Fill("M-423,247 H118 C169,247 176,248 193,225 Q176,250 117,250 H-423Z","ACCDC4");
            for(int x=-408;x<139;x+=54){
                Rule(x,225,x-5,210,ShipInk,3.65);Rule(x,225,x-5,210,"C9D4D9",1.6);
            }
            string tube="M-423,210 H119 Q147,210 163,225";
            Shape(tube,ShipInk,4.2);Shape(tube,"CEE0DE",1.98);
        }
        void BrassPort(double x,double y,bool lit){
            At(x,y);
            Dot(0,0,8,ShipInk);Dot(0,0,6.85,ShipBrass);Dot(0,0,5.1,ShipInk);
            Dot(0,0,4.15,lit?"F5D9A4":"698498");
            Fill("M-4,0 Q-3,-3.7 .2,-4 L-3.2,2Z",lit?ShipCream:"ADC4CB");g.Pop();
        }
        void LinerHull(){
            // A tall, near-vertical stem and an unbroken brass rubbing strip
            // give the liner a heavier silhouette than the pleasure boat.
            Fill("M-423,232 H136 L194,221 Q192,296 120,305 H-423Z",ShipNavy,ShipInk,1.8);
            Fill("M-423,256 H46 Q149,256 191,234 L188,246 Q143,263 67,263 H-423Z","324360");
            Fill("M-423,285 H39 Q150,286 178,271 Q162,300 114,305 H-423Z","945961",ShipInk,1.14);
            Fill("M-423,286 H54 Q149,286 176,273 Q148,292 74,291 H-423Z",RustRed);
            Shape("M-423,282 H46 Q141,283 177,267",ShipBrass,1.14);
            for(int i=-10;i<4;i++)BrassPort(19+i*36,i==3?266:270,i%3!=1);
            Shape("M191,237 Q183,287 141,295",ShipInk,2);
            Shape("M190,238 Q185,271 164,284",ShipBrass,1.25);
            DeckPlanks("C69C7E");
            Fill("M-423,247 H118 C173,247 182,248 192,219 L195,219 L193,238 Q180,259 109,259 H-423Z","EADCC8",ShipInk,1.2);
            Fill("M-423,246 H117 C170,246 181,248 192,218 Q197,217 197,221 L195,230 Q185,254 116,254 H-423Z","88585A",ShipInk,1.6);
            Shape("M-423,248 H117 C171,248 182,250 194,219.6",ShipBrass,1.18);
            // Cast winged compass on the prow, with the same four-point
            // needle seen on the pennant of the old wooden boat.
            At(160,260,1,-13);
            Fill("M-20,-5 L-5,-4 0,-9 5,-4 18,-5 12,1 6,2 0,9 -6,2 -13,1Z",ShipBrass,ShipInk,1.12);
            Dot(0,0,5.55,ShipNavy);
            Fill("M0,-7 L1.5,-1 5,0 1.4,1.1 0,7 -1.5,1 -5,0 -1.3,-1Z",ShipCream);g.Pop();
            for(int x=-385;x<=95;x+=48){
                Rule(x,225,x,205,ShipInk,4.6);Rule(x,225,x,205,"EFD7B8",2.35);
            }
            Rule(-423,215,95,215,ShipInk,2.7);Rule(-423,215,95,215,ShipBrass,1.12);
            Rule(-423,204,97,204,ShipInk,5.3);Rule(-423,204,97,204,ShipOak,3.1);
            Rule(-423,203.3,97,203.3,ShipBrass,.96);
        }
        void LashPost(double x,double y,double width){
            Pin(x,y,width/18,1);
            RiggingLine("M-9,-1 Q0,2 9,-1 M-9,3 Q0,6 9,3",3.4);
            g.Pop();
        }
        void CrackedPost(double x,double angle){
            At(x,226,1,angle);
            Oval(.8,1,15,1.9,"574D383C");
            Fill("M-8,0 L-7,-38 -2,-37 1,-32 4,-40 7,-39 8,0 Q0,2 -8,0Z",ShipOak,ShipInk,1.6);
            Fill("M-5,-36 L-1,-35 -4,-3 -6,-1Z","C79671");
            LashPost(0,-26,15);g.Pop();
        }
        void BrokenMast(){
            RiggingLine("M136,205 Q142,139 183,76 M184,74 Q259,222 396,200",2.5);
            RiggingLine("M138,203 Q160,218 182,213 Q287,231 395,204",3.2);
            CrackedPost(143,-9);CrackedPost(392,9);
            Oval(196,230,29,3,"624D383C");
            Fill("M182,229 L176,26 181,36 183,18 186,33 190,23 191,41 202,228 Q190,233 182,229Z",ShipOak,ShipInk,1.75);
            Fill("M178,32 L181,39 184,27 186,37 189,29 189,40 185,48 182,42 181,64Z",ShipWood);
            Fill("M178,50 L183,57 190,211 187,205 185,216Z","C59B76");
            Fill("M184,92 L187,123 185,119 187,148 183,112 185,117Z M195,155 L201,226 194,228 194,214 197,203Z","655056");
            LashPost(184,44,15);LashPost(185,72,16);LashPost(191,190,21);
            Oval(171,237,27,2.8,"614D383C");
            for(int i=0;i<3;i++){
                At(170+i,232-i*4,1,i==1?3:-3);
                g.DrawEllipse(null,Stroke(B(ShipInk),6),new Point(),19,4.3);
                g.DrawEllipse(null,Stroke(B(ShipWood),4.1),new Point(),19,4.3);
                g.Pop();
            }
            RiggingLine("M168,221 C196,214 171,244 212,236 Q216,235 222,236",2.7);
        }
        void BareStern(){
            if(sternCel==null)sternCel=Cel(BrokenMast);
            g.DrawDrawing(sternCel);
            // The hoist stays attached at both knots. Phase travels from
            // the mast to the torn fly, with a larger excursion at the tip.
            double t=Now*3.4+.29*Math.Sin(Now*1.8);
            Func<double,double,Point> sail=(x,y)=>{
                double u=x/51;
                return new Point(179+.039*y-x+u*2.2*Math.Sin(t-2*u),
                    47+y+u*(6.4+5.2*Math.Sin(t-5*u)+1.75*Math.Sin(1.67*t-6.1*u)));
            };
            var cloth=new StreamGeometry();
            using(var line=cloth.Open()){
                line.BeginFigure(sail(0,0),true,true);
                line.BezierTo(sail(16,-4),sail(39,5),sail(51,2),true,true);
                line.LineTo(sail(48,8),true,false);
                line.LineTo(sail(37,10),true,false);
                line.LineTo(sail(41,13),true,false);
                line.LineTo(sail(32,14),true,false);
                line.LineTo(sail(49,23),true,false);
                line.LineTo(sail(43,24),true,false);
                line.LineTo(sail(32,22),true,false);
                line.LineTo(sail(34,25),true,false);
                line.BezierTo(sail(23,21),sail(11,30),sail(0,27),true,true);
            }
            g.DrawGeometry(B(RustRed),Stroke(B(ShipInk),1.6),cloth);
            g.PushClip(cloth);
            var fold=new StreamGeometry();
            using(var line=fold.Open()){
                line.BeginFigure(sail(-1,6),true,true);
                line.BezierTo(sail(10,-1),sail(29,10),sail(56,5),true,true);
                line.LineTo(sail(56,-10),true,false);
                line.LineTo(sail(-1,-10),true,false);
            }
            g.DrawGeometry(B("D49A86"),null,fold);
            var mark=sail(14,13);
            At(mark.X,mark.Y,1,6*Math.Sin(t-1));
            Fill("M-7,0 L-2,-2 0,-8 2,-2 7,0 2,2 0,8 -2,2Z",ShipCream);
            g.Pop();g.Pop();
        }
    }
}
