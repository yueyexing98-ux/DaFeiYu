using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pulse {
    partial class Face {
        // Time is the computer's local civil time. The independent animation
        // clock never jumps on a timezone change, resume or midnight rollover.
        internal double? SampleHour=null;
        internal double LocalHour {get{return SampleHour??DateTime.Now.TimeOfDay.TotalHours;}}
        sealed class Outlook {
            internal readonly Rect Box;
            internal readonly double Horizon,Radius;
            internal readonly int Key;
            internal Brush Sky,Sea;
            internal string Far,Near,Cloud,Shade,Sun,Surf,ShadeSea;
            internal double SunX,SunY,Night,Warm,Day;
            readonly double centre,high;
            readonly Color[] noon;
            int lastMinute=-1;
            static readonly Color[] dawn=Colors("9BA3C0 F4BFAB FFE0B5 8C9DB2 87ACB6 5F869C B49FAD 858BA4 FFEBCE DCAFA6 FFE9B7 FFE9D7 516E8D");
            static readonly Color[] evening=Colors("777FA7 DCA5AA FFCC93 95839C 708DA5 4E708C B88D9C 8D738C FFE0BF D28F90 FFDEA4 F9CCB7 575D80");
            static readonly Color[] midnight=Colors("192846 354675 70688B 303E66 39557A 233856 4E5076 343D60 889AB6 4D6287 AFD4F1 90B0CC 192A4D");
            static Color[] Colors(string rgb){return Array.ConvertAll(rgb.Split(' '),c=>C(c));}
            static byte Channel(double v){return (byte)Math.Max(0,Math.Min(255,Math.Round(v)));}
            static Color Mix(Color a,Color b,double k){
                return Color.FromRgb(Channel(a.R+(b.R-a.R)*k),Channel(a.G+(b.G-a.G)*k),Channel(a.B+(b.B-a.B)*k));
            }
            internal Outlook(int key,Rect box,double horizon,double x,double y,double r,string colors){
                Key=key;Box=box;Horizon=horizon;centre=x;high=y;Radius=r;
                noon=Colors(colors);SetHour(12);
            }
            internal Outlook SetHour(double h){
                int minute=(int)Math.Floor(Wrap(h,24)*60);
                if(lastMinute==minute)return this;
                lastMinute=minute;h=minute/60.0;
                Night=1-Gate(h,4.8,6.5,18.0,19.92);
                Warm=1-Gate(h,6.3,9.3,15.7,18.18);
                Day=(1-Night)*(.54+.46*(1-Warm));
                var p=new string[noon.Length];
                var tint=h<12?dawn:evening;
                for(int i=0;i<p.Length;i++){
                    Color c=Mix(noon[i],tint[i],Warm);
                    c=Mix(c,midnight[i],Night);
                    p[i]=(c.R<<16 | c.G<<8 | c.B).ToString("X6");
                }
                Sky=Wash(p[0],p[1],p[2],.61);
                Sea=Wash(p[3],p[4],p[5],.47);
                Far=p[6];Near=p[7];Cloud=p[8];Shade=p[9];Sun=p[10];Surf=p[11];ShadeSea=p[12];
                // A shallow arc keeps the disk within the different window
                // shapes. Moon and stars take over as solar light falls.
                double a=(h-12)*Math.PI/12;
                SunX=centre+(Key==0?8:Key==3?36:21)*Math.Sin(a);
                SunY=high-2.1+(Horizon-high-5.4)*(1-Math.Abs(Math.Cos(a)));
                return this;
            }
            static Brush Wash(string top,string mid,string bottom,double split){
                var brush=Grad(top,bottom);
                brush.GradientStops.Add(new GradientStop(C(mid),split));
                brush.Freeze();return brush;
            }
        }
        // The framing of each bay is set in its own camera space. The piano
        // room has no exterior opening. Keep the entire deck transparent.
        static readonly Outlook[] looks={
            new Outlook(0,new Rect(58,39,70,66),75.2,103,61,5.35,
                "80B1C9 D3E4DD FBE7CA 76A1AA 78B3B4 508594 B2ADB0 869DA2 FFF6DD E5CEBB FFF4C9 FDEAD2 42738C"),
            new Outlook(1,new Rect(66,22,199,77),62.6,118,36,6.15,
                "669DBD B4DAE3 E7E8D6 6397AE 74B7BC 55989F 9AB7C3 749AAA FFFBEA D6E1E0 FFF2CD EBF8EA 3F7994"),
            new Outlook(2,new Rect(93,26,171,74),65,191,49.8,5.14,
                "8AB8CB C7E1E7 F5E4CA 75A9BB 78BEC0 4C8D9F 9EBDC8 819EAF FDF8E9 E3DCCF FFF3CF DFF8F1 5486A7"),
            new Outlook(3,new Rect(32,5,283,155),62.1,98,43.6,8.25,
                "759CC2 BBD6E8 ECEAD7 6692B5 72ABB7 467E99 A1B3C6 7B9FB2 FFF8E6 DBE0DF FFF0CB DBEFE8 436F91"),
            new Outlook(4,new Rect(46,12,222,65),50.7,194,29.7,6.3,
                "7A99BC B3D5E3 F6E1C8 6A9DB5 75B0B7 56899A A5B2C4 829CAF FFF7E5 E0DEDC FFF1C8 D7E7DE 527693")
        };
        Outlook LookFor(int bay){
            if(bay==0)return looks[ViewTier==2?0:ViewTier==3?1:3];
            return bay==ViewTier-2?looks[ViewTier==3?2:4]:null;
        }
        static readonly Lazy<BitmapSource[]> harborImages=new Lazy<BitmapSource[]>(delegate{
            var sheet=MarineResource("harbor");
            var cells=new BitmapSource[6];
            for(int i=0;i<cells.Length;i++){
                var im=new CroppedBitmap(sheet,new Int32Rect(720*(i%3),i<3?0:634,720,i<3?420:265));
                im.Freeze();cells[i]=im;
            }
            return cells;
        });

        static double Daylight(Outlook o,double t){
            double clears=.5+.5*Math.Sin(t*.63+o.Key*1.31+.18*Math.Sin(.23*t));
            return .41+.46*clears+.13*(.5+.5*Math.Cos(t*1.14+o.Key));
        }
        void DrawQuarters(double scroll){
            var plate=interiors[ViewTier-2].Value;
            double t=Now,hour=LocalHour;
            double night=looks[0].SetHour(hour).Night;
            int n=plate.Views.Length;
            int start=Math.Max(0,Math.Min(n-1,(int)Math.Floor(scroll/RoomWidth)));
            int end=Math.Min(n-1,Math.Max(0,(int)Math.Ceiling(scroll/RoomWidth)));
            for(int i=start;i<=end;i++){
                var o=LookFor(i);if(o==null)continue;
                o.SetHour(hour);
                At(i*RoomWidth,0);
                g.PushClip(new RectangleGeometry(o.Box));
                double k=ExposureAt(i);
                if(k>.0001)PaintSea(o,t);
                if(i!=0)DrawShutters(i,k);
                g.Pop();g.Pop();
            }
            g.DrawDrawing(start==end?plate.Views[start]:plate.All);
            if(night>.001){
                g.PushOpacity(night*.34);
                g.DrawRectangle(B("172644"),null,new Rect(scroll,0,RoomWidth,RoomHeight));
                g.Pop();
            }
            for(int i=start;i<=end;i++){
                var o=LookFor(i);if(o==null)continue;
                double k=ExposureAt(i);if(k<.001)continue;
                double light=Daylight(o,t)*k*o.Day;
                if(light<.001)continue;
                At(i*RoomWidth,0);
                g.PushOpacity(light*(i==0?.32:.245));
                g.DrawImage(plate.Light[i],new Rect(0,0,RoomWidth,RoomHeight));g.Pop();
                Sunbeam(o,light,t);g.Pop();
            }
            PaintLamps(scroll,night);PaintFittings(start,end);
        }
        void Sunbeam(Outlook o,double power,double t){
            bool amber=o.Warm>.47;
            double u=1.28*Math.Sin(.44*t+o.Key);
            double x=o.Key==0?90:o.SunX,y=o.Key==0?57:o.SunY;
            At(x+u,y,o.Key==0?.66:.88);
            g.PushOpacity(power);
            var light=Grad(amber?"29FFD997":"2AFFF4D1","00FFDEAA",.03,.88);
            g.DrawGeometry(light,null,BeamShape);
            Glow(0,4,47,42,amber?"40FFCE87":"33FFEDBE");
            g.Pop();g.Pop();
        }
        static readonly Geometry BeamShape=Geometry.Parse("M-8,1 L8,-2 L143,191 L80,198 Z M12,0 L16,0 L177,183 L159,185Z");
        void Heaven(Outlook o,double x,double y,double t){
            double daylight=1-o.Night;
            if(daylight>.001){
                g.PushOpacity(daylight);
                Glow(x,y,o.Radius*5.9,o.Radius*4.35,o.Warm>.5?"C9FFC57F":"A1FFE7A6");
                Glow(x,y,o.Radius*2.67,o.Radius*2.5,"CEFFEAAC");
                Dot(x,y,o.Radius+.65,"AAFFF6CE");Dot(x,y,o.Radius,o.Warm>.5?"FFF1C6":"FFFBE3");
                g.Pop();
            }
            if(o.Night<.001)return;
            g.PushOpacity(o.Night);
            for(int i=0;i<(o.Key==0?8:26);i++){
                double px=o.Box.Left+o.Box.Width*Wrap(.61803*i+.079*o.Key,1);
                double py=o.Box.Top+(.19+.56*Wrap(.34841*i+.217*o.Key,1))*(o.Horizon-o.Box.Top);
                if((px-x)*(px-x)+(py-y)*(py-y)<196)continue;
                double flicker=.68+.3*Math.Sin(.96*t+1.72*i);
                g.PushOpacity(flicker);
                Dot(px,py,i%5==0?.83:.54,i%3==0?"FFDEAD":"DEEDFF");
                if(i%5==0){
                    Rule(px-1.65,py,px+1.65,py,"BAFDF4CF",.52);
                    Rule(px,py-1.85,px,py+1.85,"DEEFF7FF",.51);
                }
                g.Pop();
            }
            y-=1.75*o.Night;
            Glow(x,y,o.Radius*4.4,o.Radius*3.73,"81AFCBFB");
            At(x,y,o.Radius/8,-18);
            Fill("M3.54,-7.08 C-1.1,-5.1 -1.2,3.5 7.13,3.4 A8,8 0 1 1 3.54,-7.08Z","FDF2D1");
            g.Pop();g.Pop();
        }
        // Tint only opaque pixels of distant land and boats, keeping their
        // cut-out silhouettes and reflections. Build each mask just once.
        static readonly Lazy<BitmapSource[]> nightHarbor=new Lazy<BitmapSource[]>(delegate{
            var original=harborImages.Value;var result=new BitmapSource[original.Length];
            for(int i=0;i<original.Length;i++){
                var src=original[i];int w=src.PixelWidth,h=src.PixelHeight;
                var bytes=new byte[w*h*4];
                new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0).CopyPixels(bytes,w*4,0);
                for(int n=0;n<bytes.Length;n+=4){
                    int luma=(bytes[n]*3+bytes[n+1]*6+bytes[n+2])/10;
                    bytes[n]=(byte)(60+luma*39/100);
                    bytes[n+1]=(byte)(40+luma*31/100);
                    bytes[n+2]=(byte)(28+luma*30/100);
                }
                result[i]=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,bytes,w*4);result[i].Freeze();
            }
            return result;
        });
        void MarineSilhouette(int id,Rect at,double night){
            if(night<1)g.DrawImage(harborImages.Value[id],at);
            if(night>.001){
                g.PushOpacity(night);
                g.DrawImage(nightHarbor.Value[id],at);
                g.Pop();
            }
        }
        static readonly Point[] harborLights={
            new Point(.15,.80),new Point(.255,.755),new Point(.319,.74),new Point(.434,.674),
            new Point(.49,.705),new Point(.576,.73),new Point(.68,.57),new Point(.765,.739)
        };
        void TownLights(Rect at,double night,double t){
            if(night<=.02)return;
            g.PushOpacity(night);
            for(int i=0;i<harborLights.Length;i++){
                var p=harborLights[i];
                double x=at.X+p.X*at.Width,y=at.Y+p.Y*at.Height;
                Glow(x,y,4.76,3.77,"86FFC97D");
                Box(x-.57,y-.8,1.16,1.6,.16,B("FFE2A3"));
                if(i%3!=1)continue;
                for(int j=0;j<4;j++){
                    double u=Math.Sin(j*3.61+t*2.1+i);
                    Rule(x-1.7+u,at.Bottom+1.1+j*1.63,x+.17+j*.48+u,at.Bottom+1.1+j*1.63,
                        j<2?"BCFFDA97":"68FEC385",.72);
                }
            }
            g.Pop();
        }
        void PaintSea(Outlook o,double t){
            var r=o.Box;
            double h=o.Horizon+.76*Math.Sin(1.27*t+.35*o.Key)+.22*Math.Sin(2.24*t);
            double drift=1.21*Math.Sin(t*.58+.7*o.Key);
            g.DrawRectangle(o.Sky,null,new Rect(r.Left,r.Top,r.Width,h-r.Top+1.7));
            int id=o.Key;bool golden=o.Warm>.5;
            double sun=o.SunX+drift*.38,altitude=o.SunY+.34*(h-o.Horizon);
            double light=Daylight(o,t);
            Heaven(o,sun,altitude,t);
            g.PushOpacity(1-.45*o.Night);
            CloudBanks(o,t);g.Pop();
            Pin(drift*.51+(id==2?-20:id==4?37:0),h,1,id==0?.61:id==2?.49:id==4?.74:1);
            Fill("M5,1 L5,-6 Q24,-9 37,-8 C65,-10 72,-23 87,-17 L98,-11 C110,-13 124,-8 132,-5 C153,-13 154,-9 165,-10 Q183,-9 199,-18 C220,-25 227,-13 237,-13 Q254,-10 267,-6 L294,-10 Q314,-12 330,-5 V1Z",o.Far);
            g.Pop();
            At(1.42*drift,h);
            if(id==0 || id==2 || id==3){
                Fill("M0,0 V-10 C53,-10 67,-13 75,-8 Q88,-3 109,-3 Q127,-2 137,-6 Q155,-10 162,-6 L174,-4 Q190,-3 223,-11 L252,-5 L295,-16 L329,-8 V1Z",o.Near);
            }else Fill("M0,0 V-5 L52,-7 Q67,-10 76,-8 Q91,-4 106,-4 Q129,-3 133,-6 C148,-8 159,-4 166,-3 Q180,-1 204,-8 L219,-10 L236,-7 L249,-6 Q277,-4 301,-12 L330,-5 V1Z",o.Near);
            g.Pop();
            g.DrawRectangle(o.Sea,null,new Rect(r.Left,h-.24,r.Width,r.Bottom-h+.55));
            Rule(r.Left,h,r.Right,h,o.Surf,.58);
            Glow(sun,h+7,o.Radius*4,o.Radius*3,o.Night>.55?"65A7CFFE":golden?"6BFFCE94":"4EFFFFDA");
            SeaBands(o,h,t);
            if(id==0)Coast(0,67+2*drift,h+4,49,t,o);
            if(id==1)Coast(1,226+1.4*drift,h+4.6,73,t,o);
            if(id==2)Coast(0,110+2*drift,h+5.3,69,t,o);
            if(id==3)Coast(2,259+drift,h+6,109,t,o);
            if(id==4)Coast(1,77+drift,h+2.5,54,t,o);
            Reflections(o,sun,h,t,light);
            PassingShip(o,h,t);
        }

        static double Wrap(double x,double d){return x-Math.Floor(x/d)*d;}
        void CloudBanks(Outlook o,double t){
            double span=o.Box.Width+125;
            int count=o.Key==0?4:o.Key==3?8:6;
            for(int i=0;i<count;i++){
                bool far=(i&1)==0;
                double x=o.Box.Left-62+Wrap(91.3*i+19.6*o.Key+t*(far?1.44:3.66),span);
                double y=o.Box.Top+o.Box.Height*(o.Key==3?.26:.44)*(.27+.59*Wrap(i*.674+o.Key*.29,1))+
                    (far?o.Key==3?19:11:-4)+.53*Math.Sin(t*.58+i);
                double w=(i%3==0?1.49:i%3==1?1:.73)*(o.Key==0?.63:1);
                if(x+37*w<o.Box.Left || x-38*w>o.Box.Right)continue;
                Pin(x,y,w,w*(far?.37:.66),0);
                g.PushOpacity(far?.67:.92);
                Fill("M-35,1 Q-34,-1 -28,-1 C-28,-4 -24,-6 -19,-5 Q-16,-11 -10,-9 C-5,-18 8,-18 12,-9 Q19,-10 22,-4 Q27,-5 29,-2 Q36,-2 36,1 Q23,2 10,2 Q-15,4 -35,1Z",o.Shade);
                Fill("M-32,-.1 Q-31,-1.5 -28,-1.4 Q-27,-5 -19,-5 Q-17,-11 -10,-9 C-5,-18 8,-18 12,-9 Q18,-10 22,-4 Q26,-4.8 27,-3 L17,-2 Q16,-5 11,-4 Q6,-6 4,-4 Q-4,-10 -12,-3 L-21,-2Z",o.Cloud);
                Fill("M-19,3.1 L3,3.3 L-1,4.2 L-17,4.1Z M23,3.2 L32,2.9 L28,4.1 L23,3.9Z",o.Cloud);
                g.Pop();g.Pop();
            }
        }
        // Curves change their height, length and phase in depth. Keep strokes
        // in a handful of geometry batches so no per-wave visual nodes survive.
        void SeaBands(Outlook o,double h,double t){
            double depth=o.Box.Bottom-h;
            var shade=new StreamGeometry();var crests=new StreamGeometry();
            using(var s=shade.Open())using(var f=crests.Open()){
                int count=o.Key==3?15:8;
                for(int i=0;i<count;i++){
                    double p=(i+.39)/count,near=p*p;
                    double length=9+near*33;
                    double side=i%3==0?-1:1;
                    double offset=Wrap(t*(3.4+near*10)*side+i*13.9,length*2);
                    double baseline=h+1+near*(depth-1);
                    for(double x=o.Box.Left+offset-2*length;x<o.Box.Right;x+=length){
                        double a=t*(1.74+near*.65)+x*.076+i*1.32;
                        double y=baseline+(.34+near*1.02)*Math.Sin(a);
                        double d=.37+near*1.04;
                        double size=length*(.76+.18*Math.Sin(a+.85));
                        s.BeginFigure(new Point(x,y),true,true);
                        s.BezierTo(new Point(x+.31*size,y+d*.2),new Point(x+.54*size,y-d*1.47),new Point(x+size,y+.15*d),false,false);
                        s.QuadraticBezierTo(new Point(x+.34*size,y+d*1.47),new Point(x,y),false,false);
                        double at=x+length*.42,foam=length*(.31+.21*Math.Cos(.2*x+.72*t+i));
                        f.BeginFigure(new Point(at,y-.6*d),true,true);
                        f.QuadraticBezierTo(new Point(at+foam*.39,y-1.62*d),new Point(at+foam,y-.62*d),false,false);
                    }
                }
            }
            g.PushOpacity(.36);g.DrawGeometry(B(o.ShadeSea),null,shade);g.Pop();
            g.PushOpacity(.61);g.DrawGeometry(B(o.Surf),null,crests);g.Pop();
        }
        void Coast(int index,double center,double y,double width,double t,Outlook o){
            var mass=harborImages.Value[index];
            double h=width*420/720;
            double left=center-width*.5;
            g.PushOpacity(o.Key==4?.76:.94);
            var at=new Rect(left,y-h,width,h);
            MarineSilhouette(index,at,o.Night);
            g.Pop();
            if(index==2)TownLights(at,o.Night,t);
            // Compressed shoreline reflection, broken into irregular wavelets.
            g.PushOpacity(.24);
            for(int i=0;i<5;i++){
                double offset=1+Math.Sin(t*2.87+i*1.52)*(.62+i*.42);
                double dy=y+.47+i*1.54+.22*Math.Cos(t*3.59+i);
                g.PushClip(new RectangleGeometry(new Rect(left-4,dy,width+8,1.25)));
                Pin(center+offset,y,1,-.46);
                MarineSilhouette(index,new Rect(-width*.5,-h,width,h),o.Night);
                g.Pop();g.Pop();
            }
            g.Pop();
            Rule(left+width*.1,y,center+width*.4,y,o.Surf,.59);
        }
        void Reflections(Outlook o,double x,double h,double t,double light){
            double depth=Math.Min(o.Box.Bottom-h,o.Key==3?66:40);
            var waves=new StreamGeometry();var tips=new StreamGeometry();
            using(var c=waves.Open())using(var d=tips.Open()){
                int count=(int)Math.Ceiling(depth*.74);
                for(int i=0;i<count;i++){
                    double u=Wrap(i+t*.99,count)/count;
                    double y=h+1+u*depth;
                    double phase=t*2.56+i*2.42;
                    double w=(6.7+o.Radius*.45+u*5.9)*(1+.53*Math.Cos(phase))*(1-Ramp(u,.77,1));
                    double pos=x+u*5.87+(3.1+4.52*u)*Math.Sin(phase*.64);
                    double v=.76+.48*Math.Sin(phase+1.7);
                    c.BeginFigure(new Point(pos-w,y),true,true);
                    c.QuadraticBezierTo(new Point(pos-w*.16,y-1.06*v),new Point(pos+w,y-.15),false,false);
                    c.LineTo(new Point(pos+w*.16,y+v*.63),false,false);
                    double tip=pos+.5*w*Math.Sin(phase*1.05);
                    d.BeginFigure(new Point(tip-.44*w,y),true,true);
                    d.LineTo(new Point(tip,y-.48*v),false,false);
                    d.LineTo(new Point(tip+w*.41,y+.16),false,false);
                    d.LineTo(new Point(tip-1,y+v*.53),false,false);
                }
            }
            g.PushOpacity(.31+.27*light);g.DrawGeometry(B(o.Sun),null,waves);g.Pop();
            g.PushOpacity(.71+.27*light-.18*o.Night);g.DrawGeometry(B(o.Night>.6?"C4E1FF":"FFFBE3"),null,tips);g.Pop();
        }
        void PassingShip(Outlook o,double h,double t){
            // One passage per irregular 64–95 second berth. No render-time
            // random calls, and no resetting the sea clock when UI opens.
            int i=o.Key;
            double local=t-(8.7+2.1*i);
            if(local<0)return;
            int trip=(int)Math.Floor(local/81);
            double start=trip*81+(trip==0?0:8.1+7.8*Math.Sin(trip*7.17+3.81*i));
            if(local<start)return;
            double duration=(i==0?13.6:21.6)+1.7*Math.Sin(trip*1.77+i);
            double u=(local-start)/duration;
            if(u<0 || u>1)return;
            int s=(trip+i)%2==0?1:-1;
            double width=i==0?25:i==3?48:i==4?32:38;
            double x=o.Box.Left-width+(s==1?u:1-u)*(o.Box.Width+width*2);
            double phase=2.67*t+.6*i;
            double water=h+(i==0?11.3:i==4?9.9:15)+.61*Math.Sin(phase);
            Pin(x,water,s*width/42,width/42);
            // Fan-like wake remains horizontal as the boat pitches.
            Oval(0,.4,18.8,1.58,"52476681");
            for(int j=0;j<5;j++){
                double v=Wrap(t*.87+j/5.0,1);
                double xx=-13.5-18*v,yy=v*(j%2==0?2.72:-1.29);
                g.PushOpacity(1-v);
                Oval(xx,yy,4.9+v*2,.45+.52*(1-v),o.Surf);g.Pop();
            }
            int type=(i+trip)%3+3;
            int beacon=type-3;
            var size=new Rect(-21,-15.46,42,15.48);
            Pin(0,.48,1,-.37);
            g.PushOpacity(.23);MarineSilhouette(type,size,o.Night);g.Pop();g.Pop();
            At(0,0,1,1.64*Math.Sin(phase-.61));
            MarineSilhouette(type,size,o.Night);
            if(o.Night>.01){
                g.PushOpacity(o.Night);
                double mast=beacon==1?-2:1;
                Glow(mast,-6.4,3.25,3.17,"CFFFAD73");Dot(mast,-6.4,.72,"FFECB9");
                g.Pop();
            }
            g.Pop();
            Fill("M-22,.1 Q-18,-.7 -14,-.2 L3,-.1 Q11,.48 16,-1 L20,-1.46 19,-.31 Q14,1 8,.48 L-22,.88Z",o.Surf);
            for(int j=0;j<3;j++){
                double v=Wrap(.94*t+j*.33,1);
                Dot(15.6+3.86*v,-.37-1.82*Pulse(v),.58*Pulse(v),o.Surf);
            }
            g.Pop();
        }
    }
}
