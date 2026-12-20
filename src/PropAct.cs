using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // Open once. Repeat the middle three page turns until a tap cues the
        // closing gesture. Paper, eyes, hands and page sounds share this phase.
        const double ReadStart=5.5,ReadEnd=23.5,ReadSpan=ReadEnd-ReadStart,BookClose=23.82;
        static readonly double[] pageTurns={6.35,12.37,19.0};
        static double BookOpening(double t){return Gate(t,.72,1.66,24.14,25.05);}
        // We are looking at the outside of the book. The front board
        // opens on the viewer's right, with the back board on the left.
        static double CoverSpan(double t){return Math.Sin(BookOpening(t)*Math.PI*.5);}
        static double AtlasSpine(double t){return 10.4*(1-CoverSpan(t));}
        static double BookAngle(double t){
            double phase=2*Math.PI*t/ReadSpan;
            return 4*Beat(t,.21,.60,1.70)+.94*Math.Sin(3*phase)-1.35*Math.Sin(2*phase)
                   -2.5*Beat(t,14.32,15.51,16.68)-5.2*Beat(t,24.1,25.24,25.96);
        }
        static double PaperTurn(double t){return Ramp(t,0,.92);}
        static double PaperLift(double u){return Math.Sin(Math.PI*u);}

        // Short fixations within each line followed by a quick return sweep.
        static void ReadLines(double t,double begin,double end,out double x,out double y){
            double line=ClothClamp((t-begin)/(end-begin))*5;
            int row=Math.Min(4,(int)line);
            double q=line-row;
            double r=row==4?0:Ramp(q,.83,1);
            double across=.39*Ramp(q,.01,.29)+.32*Ramp(q,.33,.51)+.29*Ramp(q,.58,.82);
            x=.78-1.49*(across-r);
            y=1.01+.178*(row+r);
        }
        static void LeafThrough(PuppetPose p,double t){
            double reach=Gate(t,0,.55,25.43,26);
            double lift=Gate(t,.22,1.33,24.83,25.87);
            double read=Gate(t,.39,1.64,23.82,24.92);
            double look=Gate(t,.09,.74,24.71,25.47);
            double flick=0,pick=0,arc=0,settle=0;
            double sx,sy;
            if(t<6.35)ReadLines(t,1.60,6.31,out sx,out sy);
            else if(t<12.37)ReadLines(t,7.29,12.24,out sx,out sy);
            else if(t<19.0)ReadLines(t-1.64*Ramp(t,14.71,16.42),13.29,17.30,out sx,out sy);
            else {
                ReadLines(t,20.01,23.87,out sx,out sy);
                double x,y,match=Gate(t,22.72,23.35,23.56,23.82);
                ReadLines(t-ReadSpan,1.60,6.31,out x,out y);
                sx+=(x-sx)*match;sy+=(y-sy)*match;
            }
            for(int i=0;i<pageTurns.Length;i++){
                double dt=t-pageTurns[i];
                if(dt<-.52 || dt>1.21)continue;
                pick=Gate(dt,-.50,.09,.36,1.055);
                flick=Beat(dt,.005,.315,.65);
                arc=PaperLift(PaperTurn(dt));
                settle=Beat(dt,.64,.925,1.205);
                if(dt>=0 && dt<=.92){
                    double follow=Ramp(dt,.046,.806);
                    sx=-.71+1.49*follow;
                    sy=1.722-.712*follow-.14*arc;
                }
            }
            double ponder=Gate(t,14.64,15.12,15.95,16.56);
            double tilt=Gate(t,14.70,15.35,15.95,16.83);
            double nod=Beat(t,16.27,16.57,17.10);
            double near=Gate(t,9.18,10.08,10.99,11.89)+Gate(t,20.62,21.31,22.01,22.78);
            double smile=Gate(t,21.46,22.13,22.86,23.5)+Gate(t,24.15,24.84,25.28,25.94);
            double sway=Math.Sin(4*Math.PI*t/ReadSpan-.59)*read;
            double blink=Beat(t,3.62,3.71,3.85)+Beat(t,7.19,7.28,7.41)+Beat(t,11.82,11.92,12.05)
                +Beat(t,14.66,14.77,14.93)+Beat(t,16.23,16.33,16.50)+Beat(t,20.01,20.11,20.25)
                +Gate(t,24.62,24.89,25.14,25.4);
            p.MoveBody(.83*sway,1.24*lift+.79*near+.88*nod-.51*settle);
            p.Tilt(.71*sway+.68*arc+1.61*tilt,1.22*read+1.27*near-2.08*ponder+.95*nod,
                2.31*sway+7.7*tilt-2.08*arc+1.18*settle-3.7*smile);
            p.Pitch+=.62*read+.29*near-1.06*ponder+.34*nod+.27*smile;
            p.Yaw+=.087*sway+.17*tilt;
            p.GazeX+=(TurnTo(sx,.91,ponder)-p.GazeX)*look;
            p.GazeY+=(TurnTo(sy,-.83,ponder)-p.GazeY)*look;
            p.Blink=Math.Max((1-look)*p.Blink,blink);
            p.Brow+=-.26*read-.25*near+.73*ponder+.42*nod+.54*smile;
            p.Mouth+=.19*ponder+.17*nod+.26*smile;
            p.Smile+=-.145*read-.18*ponder+.17*nod+.64*smile;
            p.Blush+=.12*read+.33*smile;
            p.Skirt-=.79*sway;
            p.Tail+=.13*sway+.27*arc-.23*ponder+.28*nod+.37*smile;
            p.TailBend+=.23*arc-.22*settle-.3*tilt+.42*nod+.36*smile;
            p.Sway+=-1.46*sway-3.18*tilt+.84*settle;
            p.Tuft+=2.32*sway+5.63*arc-4.08*settle+5.43*tilt-7.92*nod+4.55*smile;

            p.Book=Gate(t,.24,.61,25.36,25.77);
            p.Page=t;
            p.BookCenter=p.Chest+new Vector(.46*sway-.75*arc-.78*tilt,
                24.48-10.35*lift+.49*sway+.99*arc+.67*near+2.02*ponder-1.43*smile);
            double angle=BookAngle(t)*Math.PI/180;
            double spine=AtlasSpine(t);
            // Her left hand carries the book. Her right thumb catches the
            // upper edge from behind, releasing the page before it crosses
            // the binding. The knuckles stay outside the back board.
            double right=spine+.45+19.05*CoverSpan(t);
            double left=spine-19.5-2.64*pick+1.15*flick;
            for(int side=-1;side<=1;side+=2){
                double x=side<0?left:right;
                double y=side<0?4.32-12.45*pick-1.97*flick:4.56+.76*pick;
                Point hand=p.BookCenter+new Vector(x*Math.Cos(angle)-y*Math.Sin(angle),
                    x*Math.Sin(angle)+y*Math.Cos(angle));
                p.Reach(side,hand.X,hand.Y,reach,side<0?.76-.26*pick:.76);
            }
            p.LOut=(.254-.04*pick)*(1-p.LFree);
            p.ROut=.254*(1-p.RFree);
        }

        static void SnackTime(PuppetPose p,double t){
            double hold=Ramp(t,.008,.26)*(1-Ramp(t,1.525,1.914));
            double first=Gate(t,.36,.69,.771,.986);
            double second=Gate(t,1.074,1.344,1.493,1.717);
            double firstBite=Ramp(t,.678,.79),eaten=Ramp(t,1.353,1.535);
            double early=Gate(t,.749,.835,1.089,1.201);
            double chew=early+Gate(t,1.417,1.554,1.962,2.097);
            double jaw=.5+.5*Math.Cos((t-.857)*Math.PI*8.2);
            double swallow=Beat(t,1.826,2.073,2.385);
            double joy=Gate(t,1.59,1.97,2.271,2.621);
            double wipe=Gate(t,1.636,1.844,2.126,2.468);
            double look=Gate(t,0,.21,1.316,2.32);
            double mouth=Beat(t,.465,.679,.825)+Beat(t,1.129,1.354,1.502);
            p.MoveBody(0,1.28*hold+1.27*chew*jaw-2.2*swallow);
            p.Tilt(0,.61*chew*jaw,-5.55*joy+1.83*first);
            p.Pitch+=.43*hold-.31*swallow+.18*chew*jaw;
            p.GazeX*=1-look;p.GazeY+=(.79-p.GazeY)*look;
            p.Brow+=.32*swallow;
            p.Smile+=.59*chew+.72*joy;
            p.Blush+=.69*chew+.46*joy;
            p.Mouth=mouth*.92+.28*joy*(1-swallow);
            p.Puff=chew*(.45+.55*jaw);
            p.Sway+=1.86*joy;
            p.Tail+=.29*first-.42*second+.28*Math.Sin(t*8.1)*chew+.41*joy;
            p.TailBend+=.38*joy-.31*swallow;
            p.Tuft+=7.4*chew*Math.Sin(14*t)-9.1*swallow;
            p.Blink*=1-look;
            CloseEyes(p,Gate(t,.615,.721,.884,1.051)+Gate(t,1.279,1.372,1.674,1.823));
            CloseEyes(p,Gate(t,1.933,2.051,2.203,2.405));
            Point lips=MouthJoint(p);
            double lift=first+second;
            double depth=10.8-4.55*firstBite-2.34*eaten;
            p.Snack=new Point(TurnTo(p.Chest.X,lips.X,lift),
                TurnTo(p.Chest.Y+17.6-2.1*early,lips.Y+depth,lift));
            p.Rice=Ramp(t,0,.246)*(1-Ramp(t,1.553,1.84));
            p.Bite=.44*firstBite+.56*eaten;
            p.Crumbs=Gate(t,.703,.776,.806,1.033)+Gate(t,1.405,1.502,1.531,1.799);
            double span=10.82-1.09*Ramp(t,1.553,1.84);
            for(int s=-1;s<=1;s+=2)
                p.Reach(s,p.Snack.X+s*span,p.Snack.Y+5.1-.68*eaten,hold,.68);
            p.Reach(1,lips.X-4.6+15.9*Ramp(t,1.838,2.158),lips.Y+3.41,wipe,.84);
        }

        static DrawingGroup bookArt;
        void HeldRice(Point center,double size){
            RiceBowl.Draw(g,center.X,center.Y,size,0);
        }
        // Only the outer cloth, the binding and a sliver of the page block
        // are visible from the audience. The printed sides face the reader.
        static DrawingGroup atlasFront,atlasBack,atlasBinding;
        void AtlasBoard(bool front){
            Silk("M.7,-9.42 L21.02,-13.65 Q22.34,-13.85 22.31,-12.42 L21.81,9.38 Q21.8,10.1 20.9,10.39 L.76,14.69Z",
                front?"357EA0":"336C8E",front?"194168":"18395B","16223F",1.11,.31);
            Fill("M1,-8.8 L21.8,-13.06 L21.78,-12.17 L2,-8Z M4,-7.6 L10.5,-8.9 4,4Z","456DB6CA");
            Fill("M1.1,-8.87 L3.6,-9.3 3.12,13.6 1.1,14.1Z","243A5F");
            Shape("M3.74,-9.3 L3.33,13.51","62A7B8",.47);
            Shape("M5.02,-8.09 L20.24,-11.28 L19.88,8.52 L4.65,11.89Z","EFC887",.55);
            Fill("M4.95,-8.12 L7.73,-8.67 Q7.73,-6.48 4.9,-5.54Z M20.17,-11.32 L20.12,-8.57 Q17.39,-8.54 17.51,-10.79Z M4.66,11.94 L4.73,9.33 Q7.22,9.07 7.42,11.28Z M19.95,8.52 L17,9.16 Q17.29,6.86 20,5.91Z","F3CF88");
            if(front){
                // Gilt whale and spray, matching the small tail on the apron.
                Fill("M6.17,.49 C6.23,-4.18 12.26,-5.79 14.36,-1.92 Q15.1,-1.3 15.62,-2.64 Q14.46,-3.07 14.99,-5.04 Q16.58,-4.86 16.79,-3.95 Q17.35,-5.62 19.17,-5.54 Q19.17,-3.28 17.13,-2.47 C16.87,2.11 10.8,5.44 7.29,3.07 Q6.06,2.17 6.17,.49Z","FFDA8B","273956",.47);
                Fill("M6.68,1.12 Q9.74,3.79 14.64,.41 Q11.28,4.25 7.68,2.78 Q6.99,2.46 6.68,1.12Z","FFF1C9");
                Dot(8.8,-.17,.73,"29385D");
                Shape("M9.47,-5.35 Q9.14,-6.26 8.23,-6.28 M10.97,-5.51 Q11.09,-6.91 12.02,-7.21","FFE2A7",.85);
                Shape("M7.12,5.95 Q8.76,4.96 10.09,5.32 Q11.96,5.93 13.41,4.64 Q14.89,3.68 16.65,4.05 M9.33,7.64 Q11.44,8.02 13.32,6.88","93D5D3",.77);
            }else{
                Shape("M5.24,5.87 C8.62,2.49 11.92,6.42 16.61,2.79 Q18.1,1.57 19.88,1.37 M6.18,7.73 Q9.26,6.16 11.9,6.85 Q13.92,7.27 16.91,5.36","5897AF",.66);
                Fill("M12.38,-5.29 Q12.72,-1.71 15.76,-1.87 Q12.44,-.62 12.17,2.83 Q11.63,-.46 8.79,-.47 Q12.03,-1.67 12.38,-5.29Z","FFDA8B");
                Dot(7.72,-4.31,.58,"FFE8AB");Dot(16.33,-6.02,.49,"FFE8AB");
            }
        }
        void AtlasBinding(){
            Silk("M-2.16,-9.41 Q0,-10.5 2.16,-9.41 L2.06,14.1 Q.1,15.66 -2.06,14.1Z","345C88","202D53","15213E",.86);
            Shape("M-.94,-8.89 L-1,13.8","567DA0",.64);
            Shape("M-1.79,-7.79 Q0,-8.32 1.79,-7.79 M-1.73,-5.76 Q0,-6.24 1.73,-5.76 M-1.8,10.71 Q0,11.21 1.8,10.71 M-1.8,12.71 Q0,13.21 1.8,12.71","F6CB7B",.82);
            Fill("M0,-.11 L1.27,2.24 0,4.55 -1.27,2.24Z","FFDB88");
        }
        void AtlasPaper(){
            Silk("M0,-11.52 Q7.91,-15.2 20.27,-15.95 L21.17,-11.47 L0,-7.17Z","FFFEF1","F5C991","70515B",.76);
            Shape("M.94,-10.41 Q9.67,-13.73 20.01,-14.78","DCA769",.55);
            Shape("M2.13,-10.45 Q10.1,-13.17 19.5,-14.03","FFF5D7",.59);
        }
        void AtlasLeaf(double u,double transfer){
            // The upper edge bows as the sheet flicks over and then sinks
            // into the opposite stack. The boards occlude its lower portion.
            double rise=PaperLift(u);
            double x=-19.1*Math.Cos(Math.PI*u);
            double y=-15.71-x*transfer-3.50*rise;
            var leaf=new StreamGeometry();
            using(var c=leaf.Open()){
                c.BeginFigure(new Point(0,-11.18),true,true);
                c.BezierTo(new Point(.21*x-4.37*rise,-13.77-3.25*rise),
                    new Point(.68*x-5.71*rise,y-1.57*rise),new Point(x+2.4*rise,y),true,true);
                c.QuadraticBezierTo(new Point(x+.84*rise,y+2.72),new Point(.96*x+3.34*rise,-9.55),true,true);
                c.LineTo(new Point(0,-8.41),true,true);
            }
            g.DrawGeometry(Grad("FFFFF4","F1CBA0"),Stroke(B("8B635A"),.68),leaf);
        }
        void TurnAtlasPage(double t){
            if(bookArt==null)bookArt=Cel(AtlasPaper);
            if(atlasBack==null)atlasBack=Cel(()=>AtlasBoard(false));
            if(atlasFront==null)atlasFront=Cel(()=>AtlasBoard(true));
            if(atlasBinding==null)atlasBinding=Cel(AtlasBinding);
            double span=CoverSpan(t),progress=0,leaf=0;
            At(AtlasSpine(t),0);
            for(int i=0;i<pageTurns.Length;i++){
                double turn=PaperTurn(t-pageTurns[i]);
                if(turn>0 && turn<1)leaf=turn;
                progress+=turn;
            }
            // A little paper thickness travels with each turned sheet.
            double transfer=.069*span*(2*progress*(1-Ramp(t,20.1,ReadEnd))/pageTurns.Length-1);
            if(leaf>0)AtlasLeaf(leaf,transfer);
            g.PushTransform(new MatrixTransform(-1,transfer,0,1,0,0));
            g.DrawDrawing(bookArt);g.Pop();
            if(span>.001){
                g.PushTransform(new MatrixTransform(span,-transfer,0,1,0,0));
                g.DrawDrawing(bookArt);g.Pop();
                Pin(0,0,span,1);
                Fill("M9.08,9.75 L12.56,8.86 L12.22,17 L10.39,15.42 L8.63,17.39Z","EF7868","7D3C4D",.73);
                g.DrawDrawing(atlasFront);g.Pop();
            }
            Pin(0,0,-1,1);
            g.DrawDrawing(atlasBack);g.Pop();
            g.DrawDrawing(atlasBinding);
            g.Pop();
        }
        void PropArt(PuppetPose p){
            if(p.Book>.001){
                At(p.BookCenter.X,p.BookCenter.Y,p.Book,BookAngle(p.Page));
                TurnAtlasPage(p.Page);
                g.Pop();
            }
            if(p.Rice>.001)RiceBowl.Draw(g,p.Snack.X,p.Snack.Y,29*p.Rice,p.Bite);

        }
    }
}
