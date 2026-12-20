using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // The two breaths share the original 3.51 s cadence, with different
        // inhalation lengths. Only the rib cage rises; the shoes stay planted.
        internal const double FrontLoop=7.0;
        const double Stance=9.55,ShoulderOffset=13.25;
        static double FrontBlink(double seconds){
            double t=seconds%FrontLoop;
            return Gate(t,2.31,2.386,2.418,2.552)+Gate(t,6.02,6.102,6.117,6.25);
        }
        internal static PuppetPose FrontIdle(double seconds){
            double t=seconds%FrontLoop;
            double cycle=t*(Math.PI*2/FrontLoop);
            double phase=2*cycle+.19*Math.Sin(cycle)+.25*(1-Math.Cos(2*cycle));
            double inhale=.5-.5*Math.Cos(phase);
            double follow=.5-.5*Math.Cos(phase-.32);
            var p=new PuppetPose{FrontRest=true,LFree=1,RFree=1};
            p.Hip=new Point(0,-58.35);
            p.Chest=new Point(.42*Math.Sin(cycle),-77.05-.96*inhale);
            p.Head=new Point(-.61+.57*Math.Sin(cycle-.18),-114.72-1.08*follow);
            p.Roll=.76*Math.Sin(cycle-.5)-.18;
            p.Pitch=.092*Math.Sin(phase-.53);
            p.Tuft=3.6*Math.Sin(phase-.93);
            p.Sway=1.22*Math.Sin(phase-1.31)+.48*Math.Sin(cycle);
            p.Skirt=.43*Math.Sin(phase-.62);
            p.Tail=.17*Math.Sin(cycle-.37)+.042*Math.Sin(phase-.25);
            p.TailBend=.42+.17*Math.Sin(cycle-.99)+.10*Math.Sin(phase-.81);
            p.Blink=FrontBlink(t);
            p.GazeX=-.23+.096*Math.Sin(cycle-.26);
            p.GazeY=.09*Math.Sin(phase-.32);
            p.Smile=.14+.04*follow;
            p.LFoot=new Point(-Stance,0);p.RFoot=new Point(Stance,0);

            // The upper arm clears the bodice. The forearm hangs nearly
            // vertically from the elbow, with the thumb behind the skirt.
            for(int s=-1;s<=1;s+=2){
                double humerus=.313+s*.006+.006*Math.Sin(phase-.54);
                double forearm=.111-s*.007+.009*Math.Sin(phase-.93);
                Vector upper=new Vector(s*16.15*Math.Sin(humerus),16.15*Math.Cos(humerus));
                Vector lower=new Vector(s*15.45*Math.Sin(forearm),15.45*Math.Cos(forearm));
                Point hand=Shoulder(p,s)+upper+lower;
                if(s<0){p.LUpper=upper;p.Left=hand;}
                else {p.RUpper=upper;p.Right=hand;}
            }
            return p;
        }

        static DrawingGroup frontHand,frontCuff;
        void RestHandArt(){
            // Back of the relaxed hand. The thumb rests behind the palm,
            // leaving a continuous contour from the lace to the index finger.
            Silk("M-4.05,-4.4 C-1.8,-5.25 2.68,-5.12 3.96,-3.71 C4.61,-2.48 4.84,-.32 4.46,1.3 Q4.23,2.47 3.22,2.66 Q2.76,4.06 1.21,3.94 Q.03,5.19 -1.35,4.32 C-2.94,4.61 -3.83,3.45 -4.07,1.91 Q-4.65,-1.14 -4.05,-4.4Z",
                "F2B6A7","FFE9DB","56323F",.94,.38);
            RestKnuckles();
        }
        void RestKnuckles(){
            Fill("M-3.66,-1.12 Q-.5,-3.4 3.76,-1.7 Q4.15,-.36 3.92,.74 C1.63,-.34 -.48,3.15 -2.69,2.29 Q-3.6,1.85 -3.66,-1.12Z","FFF1E4");
            Fill("M-3.28,2.45 Q-2.53,3.63 -1.31,3.64 Q-.33,4.29 .93,3.52 Q.05,4.66 -1.3,3.84 Q-2.9,4.04 -3.28,2.45Z","F1B1A1");
            // Taper the folds into the knuckles, keeping the dark outline intact.
            Fill("M-1.61,3.94 Q-1.22,3.35 -1.4,2.39 Q-.77,2.86 -1.06,4.02Z M.95,3.59 Q1.32,3.03 1.13,2.1 Q1.81,2.59 1.48,3.51Z M2.94,2.36 Q3.25,1.93 3.12,1.22 Q3.69,1.62 3.44,2.27Z","AE675F");
        }
        void RestCuffArt(){
            Silk("M-6.8,-2.2 Q.18,-.25 6.9,-2.4 L7.35,.93 Q8.98,3.32 6.11,4.28 Q5.45,6.25 3.41,5.3 Q1.52,7.12 -.54,5.43 Q-2.34,6.61 -4.03,5.07 Q-6.32,6.09 -6.71,3.95 Q-8.96,3.22 -7.25,.49Z",
                "CCC7D9","FFF9F5",Thread,.87);
            Fill("M-6.15,2 L-5.27,4.08 L-4.92,2.25 L-1.82,5.05 L-1.4,2.8 L1.17,5.08 L2.43,2.77 L4.33,4.32 L5.33,2.09Z","FFFFFC");
            SeamLine("M-4.2,2.37 L-4.03,4.72 M-.73,2.75 L-.54,5.35 M3.31,2.48 L3.41,4.87","BBA5B5",.74);
            Silk("M-7.41,-3.88 Q-.5,-1.63 7.29,-4.02 L7.91,.65 Q0,3.36 -7.74,.92Z","2E3D6C","232C50",Seam,.94);
            SeamLine("M-7,-1.8 Q-.28,.78 7,-1.97","D4A56C",.74);
            Dot(5.08,-1.19,.89,"B77E44");Dot(4.88,-1.39,.57,"FFE4A8");
        }
        // Paint a continuous outside contour for a bent sleeve. Its two
        // panels share the elbow centre. Paint both edges before either
        // lining, or an end-cap sticks out through the adjacent panel.
        static readonly Geometry upperPanel=Geometry.Parse(
            "M-5.45,-1 C-4.3,-7 3.46,-7.28 5.68,-1.84 Q8.52,3.54 5.38,9.57 Q6.16,11.71 5.49,15.66 C5.36,22.96 -5.51,23.16 -5.77,15.94 Q-6.1,12.54 -5.4,9.39 Q-7.94,4.56 -5.45,-1 Z");
        static readonly Geometry lowerPanel=Geometry.Parse(
            "M-5.68,-.52 C-5.2,-7.3 4.44,-7.83 5.47,-1.16 Q6.34,.47 5.97,2.01 Q7.56,5.45 6.47,9.52 Q.37,11.32 -6.33,9.61 Q-7.7,5.45 -5.68,-.52 Z");
        static DrawingGroup upperTucks,lowerTucks;
        void UpperTucks(){
            Fill("M-5.34,-.16 Q-6.9,4.86 -4.89,9.71 L-5.3,13 L-3.54,11.32 L-.58,10.76 Q-5.27,8.28 -5.34,-.16Z","20284E");
            Fill("M3.75,-2.84 Q7.76,2.08 4.82,9.41 L4.91,12.35 L2.36,11.32 L.6,10.22 Q5.54,9.67 3.75,-2.84Z","222D53");
            Fill("M-3.69,-1 Q-2.67,-5.3 2.9,-3.08 L.87,-1.37 Q-1.92,-2.45 -3.69,-1 Z","506699");
            SeamLine("M-4.95,9.83 Q-3.03,8.91 -.43,9.59 M5.06,9.16 Q4.53,10.01 2.67,10.5","1D2347",.68);
        }
        void LowerTucks(){
            Fill("M-4.58,-1.44 Q-5.29,1.16 -3.13,3.12 L-4.97,2.62 Q-4.41,5.38 -1.91,6.45 L-2.16,9.25 L-5.59,9.03 Q-6.82,3.12 -4.58,-1.44Z","20294C");
            Fill("M4.16,-.66 Q4.94,2.15 1.49,3.52 L3.89,3.16 Q5.68,5.69 3.32,8.76 L5.75,8.44 Q6.67,5.77 5.27,2.49Z","222C52");
            Fill("M-3.77,.33 Q-1.54,-2.18 2.21,1.79 Q-.9,.26 -3.77,.33 Z","52699C");
            SeamLine("M-4.85,2.84 Q-3.58,2.83 -2.19,3.58 M1.72,3.99 Q3.06,3.05 5.41,3.03","1F2648",.64);
        }
        // The cloth on both sides of the elbow is always present, even on
        // the first frame of a reach. Draw the two outlines under the fill
        // so the round end of one piece cannot cut through the other.
        void FrontSleeve(PuppetPose p,int sign,bool behind=false){
            Point shoulder=Shoulder(p,sign),elbow=BendElbow(p,sign);
            Vector upper=elbow-shoulder,lower=p.Wrist(sign)-elbow;
            if(upperTucks==null)upperTucks=Cel(UpperTucks);
            if(lowerTucks==null)lowerTucks=Cel(LowerTucks);
            if(frontHand==null)frontHand=Cel(RestHandArt);
            if(frontCuff==null)frontCuff=Cel(RestCuffArt);
            var edge=Stroke(B(Seam),2.04);
            double width=sign*(1+.07*p.Walking);
            Pin(shoulder.X,shoulder.Y,width,upper.Length/16.15,ArmAngle(upper));
            g.DrawGeometry(null,edge,upperPanel);g.Pop();
            Pin(elbow.X,elbow.Y,width,ForearmScale(lower),ArmAngle(lower));
            g.DrawGeometry(null,edge,lowerPanel);g.Pop();
            Pin(shoulder.X,shoulder.Y,width,upper.Length/16.15,ArmAngle(upper));
            g.DrawGeometry(Grad("394B7A","2F3D69",.29,1),null,upperPanel);
            g.DrawDrawing(upperTucks);g.Pop();
            if(!behind)Strap(p,sign);
            if(!Reaching(p,sign))Forearm(p,sign,elbow,false);
        }
        static double ForearmScale(Vector lower){
            return Math.Max(.22,(lower.Length-6.1)/9.35);
        }
        void Forearm(PuppetPose p,int sign,Point elbow,bool handOnly){
            Point hand=p.Wrist(sign);
            Vector lower=hand-elbow;
            double a=ArmAngle(lower);
            Point cuff=hand-lower*(6.1/Math.Max(6.1,lower.Length));
            if(!handOnly){
                Pin(elbow.X,elbow.Y,sign*(1+.07*p.Walking),ForearmScale(lower),a);
                g.DrawGeometry(Grad("30416D","28345D",.15,1),null,lowerPanel);
                g.DrawDrawing(lowerTucks);g.Pop();
                double bend=Vector.AngleBetween(elbow-Shoulder(p,sign),lower)*sign;
                if(bend>50){
                    Pin(elbow.X,elbow.Y,sign,1,a);
                    g.PushOpacity(Ramp(bend,50,95));
                    Shape("M-5.68,-.52 Q-5.04,-4.84 -1.99,-5.48","202849",.8);
                    g.Pop();g.Pop();
                }
            }
            WristAndCuff(p,sign,hand,cuff,a);
        }

        static DrawingGroup frontTail,frontFluke,looseStrand;
        void TailFromFront(){
            Silk("M6,-41 Q25,-28 43,-42 L47,-33 C40,-21 22,-18 7,-28 Z","506FB8","2D427E",HairInk,1.23);
            Fill("M14,-33 Q29,-27 40,-35 Q34,-25 14,-28Z","4B79BF");
            Shape("M27,-24 Q35,-24.6 39,-28.7","7B94C8",.82);
        }
        void FlukeFromFront(){
            Silk("M-3,3 C-7,0 -9,-6 -6,-14 Q-1,-9 3,-10 C11,-17 17,-8 24,-16 C23,-4 13,5 1,5 Q-1,5 -3,3Z",
                 "4464AD","3D79C5",HairInk,1.15,.47);
            Fill("M1,4 Q9,1 13,-5 L7,2 Q18,-4 22,-13 Q19,-1 10,2Z","486DB7");
            Silk("M2,1 Q6,-9 19,-10 Q17,-5 13,-3 Q14,-6 14,-7 Q10,-1 2,1Z","516EB9","649FDF");
            Shape("M4,-1 Q10,-7 15,-8.6","70ABD9",.65);
        }
        void LooseHair(){
            InkShape("M34,12 C31,35 57,29 51,46 Q55,37 41,31 Q37,29 39,36 Q31,30 34,12Z",Tones.Wave,HairInk,.88);
            InkShape("M39,27 C34,39 59,42 54,56 Q53,58 50,59 C55,47 33,48 39,27Z",Tones.Curl,HairInk,.82);
            Shape("M43,38 Q51,45 52,49","718AD4",.59);
        }
        // The fin joins the tail behind the skirt. Its tip follows the
        // motion at the base, without moving the dress or the feet.
        void FrontTail(PuppetPose p){
            if(frontTail==null)frontTail=Cel(TailFromFront);
            if(frontFluke==null)frontFluke=Cel(FlukeFromFront);
            // The tip clears the trailing hair and travels behind the skirt
            // on the turn. Its heading lags the shoulders independently.
            double trail=Math.Abs(p.TailTurn);
            double side=p.Walking>0 || trail>0?1-2*Math.Max(0,p.TailTurn):
                Math.Cos(Math.PI*ClothClamp((p.Turn-.56)/.28));
            Pin(p.Hip.X,p.Hip.Y+58.35-22*p.Sit-.96*trail,
                side*(1+.254*trail),1-.05*trail);
            g.PushTransform(new RotateTransform(-16*p.Tail+6.7*trail,10,-34));
            g.DrawDrawing(frontTail);
            At(42,-35,1,20*(p.TailBend-.42)+13.8*trail);g.DrawDrawing(frontFluke);g.Pop();
            g.Pop();g.Pop();
        }
        void FrontStrands(PuppetPose p){
            if(looseStrand==null)looseStrand=Cel(LooseHair);
            for(int s=-1;s<=1;s+=2){
                // Draw the lock into the back hair as it turns away, keeping
                // the outer contour solid through the three-quarter view.
                Pin(HairTrail(p.FaceTurn,s),0,s,1,-.45*p.Sway+s*1.05);
                g.DrawDrawing(looseStrand);g.Pop();
            }
        }
    }
}
