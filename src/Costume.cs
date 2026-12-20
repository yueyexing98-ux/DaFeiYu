using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // Original vector model, in units relative to the actor's soles. Each
        // rigid piece has one frozen drawing; the joints and projections move.
        enum Cloth { Tail, Flukes, Thigh, Sock, Shoe, Toe, Skirt, Apron, Bodice, Collar, Bib, Frill,
                     PuffedSleeve, Forearm, Cuff, Palm, Thumb, Finger, ClosedHand, FrontBib }
        static readonly Dictionary<Cloth,DrawingGroup> sewing=new Dictionary<Cloth,DrawingGroup>();
        const string Seam="181D40", Thread="464166", SkinLine="814852";
        void Fabric(Cloth part,Action make){
            DrawingGroup drawing;
            if(!sewing.TryGetValue(part,out drawing)){
                drawing=new DrawingGroup();
                var saved=g;
                try {using(g=drawing.Open()){make();}}
                finally {g=saved;}
                drawing.Freeze();sewing.Add(part,drawing);
            }
            g.DrawDrawing(drawing);
        }
        // Static artwork only. No animated paths or changing palette entries.
        void Silk(string path,string top,string bottom,string edge=null,double width=1,double tilt=0){
            g.DrawGeometry(Grad(top,bottom,tilt,1),edge==null?null:Stroke(B(edge),width),Geometry.Parse(path));
        }
        void Pin(double x,double y,double width,double height,double angle=0){
            var m=Matrix.Identity;m.Scale(width,height);m.Rotate(angle);m.Translate(x,y);
            g.PushTransform(new MatrixTransform(m));
        }
        void SeamLine(string path,string line,double thickness=.65){Shape(path,line,thickness);}
        static double ClothClamp(double value){return Math.Max(0,Math.Min(1,value));}
        static double ArmAngle(Vector direction){return Math.Atan2(-direction.X,direction.Y)*(180/Math.PI);}
        static Point LerpJoint(Point a,Point b,double t){return a+(b-a)*t;}

        void TailArt(){
            Silk("M3,3 C18,8 28,19 43,5 Q48,3 50,8 C43,27 22,31 4,20 Z",
                "527BC5","243466",Seam,1.25,.3);
            Fill("M8,14 Q28,30 46,13 Q31,31 8,19Z","233264");
            Silk("M17,14 C25,14 31,17 43,8 C38,17 29,22 17,14Z","78BEE4","4A77BD");
            SeamLine("M20,23 Q30,27 41,18","8DB8DB",.65);
            Fill("M31,16 Q37,14 40,12 Q36,16 31,16Z","B1E5F7");
        }
        void FlukeArt(){
            // Caudal peduncle at (0,0), with a separate trailing edge.
            Silk("M-1,2 C-11,-1 -13,-12 -8,-21 C-7,-15 0,-16 2,-8 L3,-5 C9,-14 16,-11 20,-19 C20,-7 16,3 2,4 Q-2,4 -1,2 Z",
                "3C4C93","356BB8",Seam,1.2,.6);
            Fill("M-1,0 Q-9,-8 -8,-17 Q-7,-13 -4,-12 C0,-9 -2,-5 2,-3Z","567FCA");
            Silk("M-2,2 C5,-10 11,-8 18,-15 C14,-4 11,0 1,3 Z","5784D2","74C2E2",null,1,-.2);
            Fill("M3,3 C12,1 15,-5 18,-10 Q16,0 3,3Z","293F78");
            SeamLine("M1,.6 Q7,-5 12,-7 M3,1 Q11,-2 14,-6","7EA7DF",.75);
            Fill("M6,-5 Q10,-9 15,-10 Q11,-7 6,-5Z M-7,-14 L-4,-11 -4,-8Z","A0C9F1");
            Dot(4,-2,.63,"E8F4FF");Dot(6,-3.4,.45,"B0DFFF");
        }
        void WhaleTail(PuppetPose p){
            // Positive yaw carries the tail round the back of the skirt.
            double swing=ClothClamp(p.Walking*3);
            double side=Math.Cos(Math.PI*ClothClamp((p.Turn-.56+.51*swing)/(.28+.48*swing)));
            if(Math.Abs(side)<.08)return;
            double sit=ClothClamp(p.Sit);
            double profile=Math.Abs(p.Profile);
            Pin(p.Hip.X,Math.Min(-28,p.Hip.Y+16-22*sit-5.5*profile),
                side*(1+.125*p.Tail*p.Tail+.185*profile),1-.18*profile);
            g.PushTransform(new RotateTransform(-19*p.Tail-sit*15,12,12));
            Fabric(Cloth.Tail,TailArt);
            At(46,8+5.6*profile,1+.096*profile,23*p.TailBend+5*p.Tail+34*profile);
            Fabric(Cloth.Flukes,FlukeArt);
            g.Pop();g.Pop();g.Pop();
        }

        void ThighArt(){
            Silk("M-6,-3 Q-1,-6 6,-3 C7,2 7,10 6,17 C5,24 -5,24 -6,17 Q-7,8 -6,-3Z",
                "C97F80","FFE3D4",SkinLine,.88);
            Fill("M-6,7 Q-4,17 0,20 Q-7,21 -6,7Z","E8A4A0");
        }
        void SockArt(){
            Silk("M-6.8,-10 Q0,-12 6.9,-10 L6.45,-.5 Q3,5 -5.8,.5Z","D8CDDE","FFF8ED",Thread,.94);
            Fill("M-6,-8 L-4,-5 -4,0 -6,0Z","C2BBD4");
            Fill("M-2,-6 Q1,-5 4,-7 L3,-2 -2,-1Z","FFFFFA");
            Silk("M-7,-12 Q-5,-13 -3,-11.8 Q0,-11 3,-11.8 Q5,-13 7,-12 L7.5,-9 Q6,-7 4,-8 Q2,-6 0,-7 Q-2,-6 -4,-8 Q-7,-7 -7.5,-9Z",
                "FFFBF3","E7DCE5",Thread,.74);
            SeamLine("M-5,-11 L-4,-8 M-1,-10 L0,-7 M4,-11 L4,-8","B4A5B9",.62);
        }
        void ShoeArt(){
            Silk("M-7,-10 Q-7.3,-6 -6, -3 Q-5,-.3 -.4,-.1 C5,0 8,-.6 8,-4 Q8,-8 6.6,-10 Q0,-6.8 -7,-10Z","39416A","181E43",Seam,1);
            Fill("M-6.5,-12 L-5.3,-12 -3.7,-6H-6Z M5.4,-12 L6.5,-12 7,-6 4,-7Z","202849");
            Silk("M-5,-10 C-4,-14 4,-14 5.5,-10 C2,-8 -2,-8 -5,-10Z","E5DDED","FFF9EF",Seam,1.15);
            SeamLine("M-5,-10 C-4,-13 4,-13 5,-10","44395B",.92);
        }
        void ToeArt(){
            Silk("M-7,-4 Q-7,-8 -1,-8.2 C4,-8.4 7.6,-7.5 7.5,-4 Q7.7,0 1,.1 Q-6,.3 -7,-4Z",
                "465287","242951",Seam,.88,.14);
            Fill("M-6,-5 Q-3,-8 2,-7 Q-4,-6 -5,-2Z","27335C");
            Fill("M1,-7 Q5,-7 6,-5 Q2,-6 1,-7Z","778FC9");
            Oval(-2.8,-5.7,1.8,.82,"ACCCE8");Dot(-.33,-6,.44,"F4F9FF");
            SeamLine("M-5,-2 Q1,.1 6,-2.4","171A39",1.05);
            Dot(6,-7.3,1.04,"703D3F");Dot(6,-7.4,.8,"FFD270");Dot(5.8,-7.65,.38,"FFFBD3");
        }
        void Stockings(PuppetPose p){
            int far=p.Turn<0?-1:1;
            Leg(p,far);Leg(p,-far);
        }
        void Leg(PuppetPose p,int sign){
            Point sole=p.Foot(sign);
            double shoe=p.Shoe(sign);
            double r=shoe*Math.PI/180,turn=p.Turn;
            var ankle=new Point(sole.X+9*Math.Sin(r),sole.Y-9*Math.Cos(r));
            var hip=p.Hip+new Vector(sign*(9-4*turn*turn),0);
            var stride=ankle-hip;
            double bend=Math.Sqrt(Math.Max(0,26*26-.25*stride.LengthSquared));
            var knee=LerpJoint(hip,ankle,.54);
            knee.X+=(.24*sign+turn*.65)*bend;
            knee.Y-=3*p.Sit;
            var thigh=knee-hip;
            double fore=Math.Max(7,(ankle-knee).Length),yaw=sign*turn;
            double width=1-.065*yaw+.19*Math.Abs(p.Profile)+.092*p.FrontWeight;
            Pin(hip.X,hip.Y,width,Math.Max(1,thigh.Length/17),ArmAngle(thigh));
            Fabric(Cloth.Thigh,ThighArt);g.Pop();
            // Bare shin meets the folded sock; its silhouette follows the knee.
            double a=ArmAngle(ankle-knee);
            Pin(knee.X,knee.Y,width,Math.Max(.5,(fore-6)/17),a);
            Fabric(Cloth.Thigh,ThighArt);g.Pop();
            Pin(ankle.X,ankle.Y,sign*width,1+.35*Math.Abs(p.Profile)-.025*p.FrontWeight,a);
            Fabric(Cloth.Sock,SockArt);g.Pop();
            WalkingShoe(p,sign,sole,shoe,1-.065*yaw+.025*p.FrontWeight);
        }

        void SkirtArt(){
            // Underskirt with alternating lit and occluded folds.
            Silk("M-38,22 L-42,25 Q-42,28 -38,29 Q-38,32 -34,32 Q-33,36 -29,35 Q-28,39 -23,38 Q-21,41 -17,40 Q-14,43 -9,41 Q-6,44 0,42 Q5,44 9,41 Q14,43 17,40 Q21,41 23,38 Q28,39 29,35 Q33,36 34,32 Q38,32 38,29 Q42,28 42,25 L37,22Z",
                "9F91AE","FFF3E9",Seam,1.2);
            for(int side=-1;side<=1;side+=2){
                Pin(0,0,side,1);
                Fill("M3,34 Q3,39 1,41 Q5,43 8,41 Q6,38 7,34Z M10,34 L10,41 Q14,42 16,40 L13,33Z M17,33 L18,39 Q21,40 22,38 L20,32Z M22,31 L24,37 Q28,38 28,35 L25,30Z M27,29 L30,34 Q33,35 33,32 L30,28Z M32,27 L35,31 Q38,30 37,28 L35,25Z M36,25 L39,28 Q41,27 41,25 L39,24Z","FFF8EF");
                Fill("M8,35 Q9,40 11,41 L8.3,41Z M14,34 L17,40 L15,39Z M21,32 L23,38 L21.5,36Z M25,30 L29,35 L26.5,34Z M30,28 L34,32 L31.5,31Z M35,26 L38,29 L36,28Z","B8A9BE");
                g.Pop();
            }
            Silk("M-12,-1 C-24,5 -26,15 -39,23 C-33,32 -14,35 0,35 C15,35 34,31 39,23 C28,15 23,4 12,-1 Q0,1 -12,-1Z",
                "384878","1D254F",Seam,1.4,.36);
            for(int side=-1;side<=1;side+=2){
                Pin(0,0,side,1);
                Fill("M10,0 Q17,12 11,32 L19,31 Q17,11 14,1Z M16,4 C18,12 26,18 21,28 Q24,23 28,30 Q29,27 32,27 C23,22 24,12 16,4Z M24,10 C28,18 36,24 37,24 L32,25Z","1A2145");
                Silk("M16,4 Q19,18 25,23 Q20,21 17,23Z M23,11 Q30,19 35,22 Q32,21 30,23Z","415584","546698");
                Fill("M13,13 Q17,27 17,31 L13,34Z M26,28 L28,29 L26,32Z M30,25 L35,25 L33,28Z","304371");
                SeamLine("M0,32.8 C16,33 29,29 37.5,23","C38B56",.75);
                SeamLine("M0,31 C14,31 27,28 35,22","EFC784",.45);
                // Tiny ribbon with ochre piping and two tails.
                Pin(20.7,26.3,1,1,-16);
                Fill("M-1,0 L-3,5 -1.1,4 0,5 0,1 1,5 2.2,3.6 4,4.2 1,0Z","C48352",Seam,.55);
                Silk("M0,0 Q4,-5 4.7,-2 Q6,2 1,.8 Q-6,3 -4.8,-2 Q-4.3,-5 0,0Z",
                    "FFE0A0","CD8F4E",Seam,.6);
                Fill("M1,0 Q4,-3 4,-.7 Q4,.5 1,0Z M-1,0 Q-4,-3 -4,-.7 Q-4,.5 -1,0Z","654451");
                Dot(0,0,1.45,"674351");Dot(0,-.25,1.06,"FFCE72");Dot(-.2,-.56,.47,"FFFBE1");
                g.Pop();
                for(int j=0;j<3;j++){
                    At(26.5+j*3.25,24.4-j*1.45,.86,-22);
                    Fill("M0,-1.4 Q.3,-.3 1.4,0 Q.3,.2 0,1.4 Q-.2,.2 -1.4,0 Q-.3,-.2 0,-1.4Z","FFDB8C");
                    g.Pop();
                }
                Dot(12,30,.9,"FFD788");Dot(8,31,.66,"FFD788");
                g.Pop();
            }
            Fill("M0,28 L2.5,31 0,34 -2.5,31Z","E9B875",Seam,.62);
            Fill("M0,29 L.8,31 0,32 -.8,31Z","FFEFBA");
        }
        void ApronArt(){
            Silk("M-10,0 Q-14,-2 -14,3 Q-18,4 -16,8 Q-20,11 -17,14 Q-20,19 -16,20 Q-16,24 -11.5,24 Q-10,28 -6,27 Q-4,30 0,28.8 Q4,30 6,27 Q10,28 11.5,24 Q16,24 16,20 Q20,19 17,14 Q20,11 16,8 Q18,4 14,3 Q14,-2 10,0Z",
                "E4D7DE","FFF5EC",Thread,.86);
            for(int s=-1;s<=1;s+=2){
                Pin(0,0,s,1);
                Fill("M0,23 L1,28 Q5,28 5,26 L4,24Z M5,23 L7,26 Q10,26 11,24 L9,22Z M10,21 L12,23 Q15,23 15,20 L13,18Z M14,18 L16,19 Q18,18 16,15 L14,15Z M15,12 L17,13 Q19,10 16,9 L14,9Z M13,8 L15,7 Q16,4 13,4Z","FFFFF9");
                SeamLine("M3,24 L6,27 M8,21 L11,24 M12,18 L16,20 M14,13 L17,14 M13,9 L16,8 M11,5 L14,3","C2B1C7",.6);
                g.Pop();
            }
            Silk("M-10,0 Q-15,5 -14.3,13 C-14,23 -4,25 0,25 C5,25 14,22 14.3,13 Q15,5 10,0Z",
                "FFF9EE","F3E6E6","AD94AC",.68,.18);
            Fill("M-10,.6 Q-14,6 -13,13 C-9,19 -11,20 -6,22 Q-15,20 -14,11 Q-14,5 -10,.6Z M9,1 Q14,6 14,16 Q10,10 9,1Z","DFD2E0");
            Fill("M-9,1 L-9,8 -6,2 -3,6 -5,1Z M6,1 L4,7 8,2 9,8 10,1Z","E3D6E0");
            Fill("M-7,10 Q-5,7 0,6 Q6,6 7,10 L-6,13Z","FFFBF6");
            // A small embroidered whale with a forked tail and spout.
            Silk("M-7,15 C-8,10 -1,8 2,12 Q4,13 4,16 Q6,12 9,13 Q8,16 6,16 Q7,18 8,18 Q6,19 4,18 C2,22 -6,20 -7,15Z",
                "739EDC","30549E","445A9B",.42);
            Fill("M-7,15 Q-1,20 4,17 Q3,20 -.6,20 Q-6,20 -7,15Z","8CC9E4");
            Dot(-4.5,14.45,.7,"222957");Dot(-4.73,14.2,.25,"FFFFF6");
            Fill("M-2,10 Q-6,8 -4,7 Q-2,7 -2,10Z M-1.6,9 Q-2,5 .2,6 Q1,7 -1.6,9Z M-.8,9.5 Q2,7 2,9 L-.8,9.5Z","567FCA");
            SeamLine("M-8,21 Q-.1,26 8,21","FDFBFA",.8);
            Silk("M-12,-2 Q0,-1.5 12,-2 L12,1 Q0,3 -12,1Z","D2C3D8","FFFDF7",Thread,.69);
        }
        void BodiceArt(){
            Silk("M-12,0 C-10,-8 -18,-14 -12,-18 Q-6,-21 0,-20 Q6,-21 12,-18 C18,-14 10,-8 12,0 Q0,1 -12,0Z",
                "2D3F70","1C2246",Seam,1.2,.45);
            Fill("M-13,-15 Q-13,-9 -10,-8 L-11,-1 -7,-1 -7,-16Z M10,-14 L7,-2 11,0 11,-8 13,-12Z","161B3D");
            SeamLine("M-11,-4 Q0,-7 11,-4","414F82",.65);
        }
        void CollarArt(){
            // A short shaded neck broadens into a turned-down sailor collar.
            Silk("M-5.2,-32 Q-4.7,-25 -5.4,-22 Q-6.4,-20 -10,-19 L0,-15 10,-19 Q5,-20 5,-23 L5.2,-32Z",
                "B76565","FFE4D3","613946",.91);
            Fill("M-5,-27 H5 V-22 Q0,-19 -5,-22Z","5CA35659");
            Fill("M-4.6,-22 Q.5,-20 4.8,-22 L5,-20 Q0,-17 -5,-20Z","FFD9C3");
            for(int s=-1;s<=1;s+=2){
                Pin(0,0,s,1);
                Silk("M0,-17.8 Q5,-19.4 5.8,-21.3 Q9,-21.5 12,-18.5 L8.2,-14.1 Q3,-14.8 0,-17.8 Z",
                    "DFD5E3","FFFAF1",Thread,.77);
                SeamLine("M2.6,-17.6 Q6,-18.8 6.7,-20","FFFCE9",.68);
                g.Pop();
            }
        }
        void BibArt(){BibArt(false);}
        void FrontBibArt(){BibArt(true);}
        void BibArt(bool front){
            Fill("M-6,-19 L5,-19 4,-7 0,-5 -5,-7Z","FFF3DE","A792AD",.68);
            for(int s=-1;s<=1;s+=2){
                Pin(0,0,s,1);
                if(!front){
                    Silk("M7,-1 C7,-7 7,-11 9,-19 Q11,-21 13,-19 Q16,-17 13,-14 Q16,-11 12,-9 Q14,-7 11,-5 L11,-1Z",
                        "FFFBF4","E4D3DF",Thread,.76);
                    Fill("M8,-2 L9,-12 Q14,-14 11,-18 L8,-14Z","FFF9F0");
                    SeamLine("M11,-18 L10,-14 13,-14 M10,-13 L10,-10 12,-9 M9,-10 L9,-7 11,-5","C5B2CA",.6);
                }
                Dot(3,-4,.82,"FBD498");Dot(3,-7,.76,"FFEBBB");
                Fill("M0,-16 L7,-20 5,-12 7,-9 3,-10 1,-6 0,-12Z","24305F",Seam,.78);
                Fill("M0,-15 Q9,-22 8,-17 Q7,-11 0,-13Z","33487C",Seam,.74);
                SeamLine("M2,-15 L6,-17 M3,-12 L5,-10","7181A6",.64);
                g.Pop();
            }
            if(front){
                Fill("M-1.8,-17 Q0,-19.2 1.8,-17 L1.45,-14.2 L0,-12.8 L-1.5,-14.2Z","C6A478",Seam,.72);
                Oval(0,-16,.91,1.3,"5D8DC8");Dot(-.23,-16.53,.38,"DBEDFF");
                return;
            }
            Fill("M0,-19 Q5,-18 1,-12 L0,-11 -1,-12 Q-5,-18 0,-19Z","FFC66B",Seam,.73);
            Oval(0,-15.7,1.4,1.8,"2D6D96");Dot(-.4,-16.4,.62,"D2FCFF");
        }
        // Front trim travels round the chest, while the waist stays over
        // the planted leg. The far strap and bib use the same projection.
        void BodiceFrame(PuppetPose p,Point waist){
            Vector axis=waist-p.Chest;
            double side=Math.Abs(p.Profile);
            Pin(waist.X+5.5*p.Profile,waist.Y-1.2*side,
                1-.2*p.Turn*p.Turn+.48*side,Math.Max(.74,axis.Length/14),ArmAngle(axis));
        }
        void BibFrame(PuppetPose p,int sign){
            Pin(p.Turn*6.7+1.1*p.Profile,0,sign*(1-.43*p.Turn*p.Turn-.13*Math.Abs(p.Profile)+.085*p.FrontWeight),1);
        }
        static bool Sheltered(PuppetPose p,int sign){
            if(!p.FrontRest)return false;
            // Keep the butt hand in front until it reaches the skirt.
            // The support hand travels behind the bib until the wrist
            // swings clear of it on the way to the rice ball or catch.
            if(p.RodHold>0)return sign>0 && (p.Turn>.18 || ArmLift(p,sign)<=0);
            return sign*p.Turn>-.32 && ArmLift(p,sign)<=0;
        }
        void MaidDress(PuppetPose p){
            double turn=p.Turn,side=Math.Abs(turn),sit=ClothClamp(p.Sit),flare=ClothClamp(p.Flare);
            double profile=Math.Abs(p.Profile);
            Point waist=LerpJoint(p.Hip,p.Chest,5.0/19);
            double a=ArmAngle(waist-p.Chest);
            // The skirt pivots independently; its weight follows the hips.
            double width=1+.145*flare+.086*sit-.075*side*side-.113*profile;
            // The hem fans out around the seated legs and rests on the floor.
            double height=(1-.25*flare)*(1-(p.FrontRest?.347:.47)*sit)*(1-.16*profile);
            width*=1-.01*p.FrontWeight;height*=1-.034*p.FrontWeight;
            var drape=new Matrix(width,0,p.Skirt/35,height,0,0);
            drape.Rotate(.13*a);
            drape.Translate(waist.X+5.5*p.Profile,waist.Y-1.2*profile);
            var skirtFrame=new MatrixTransform(drape);
            g.PushTransform(skirtFrame);
            Fabric(Cloth.Skirt,SkirtArt);g.Pop();
            // The far arm hangs alongside the skirt. The bodice, bib and
            // apron are its actual occluders, even at a three-quarter turn.
            if(p.FrontRest)for(int s=-1;s<=1;s+=2){
                if(!Sheltered(p,s))continue;
                FrontSleeve(p,s,true);GestureSleeve(p,s,false);
            }
            BodiceFrame(p,waist);
            Fabric(Cloth.Bodice,BodiceArt);
            Pin(turn*5.7,0,1-.17*side*side,1);
            Fabric(Cloth.Collar,CollarArt);g.Pop();
            BibFrame(p,1);
            if(p.FrontRest)Fabric(Cloth.FrontBib,FrontBibArt);
            else Fabric(Cloth.Bib,BibArt);
            g.Pop();g.Pop();
            g.PushTransform(skirtFrame);
            g.PushTransform(new MatrixTransform(new Matrix(.855-.235*side*side+.21*profile,
                -.10*turn,.30*turn+.305*p.Profile,1-.06*side-.03*profile,turn*6.2+3.2*p.Profile,0)));
            Fabric(Cloth.Apron,ApronArt);
            g.Pop();g.Pop();
        }

        static Point Shoulder(PuppetPose p,int sign){
            return p.Chest+new Vector(sign*(13.8+(ShoulderOffset-13.8)*p.FrontWeight)*(1-.48*p.Turn*p.Turn)-1.2*p.Turn+3.6*p.Profile,
                -1.6*sign*p.Turn-2.6*Math.Abs(p.Profile)+1.1*sign*p.Profile);
        }
        internal static Point BendElbow(PuppetPose p,int sign){
            Point root=Shoulder(p,sign),hand=p.Wrist(sign);
            Vector reach=hand-root;
            double d=reach.Length;
            // Two 17.5-unit links. The outer/downward pole is projected onto
            // the plane normal to the reach. Foreshortening lets the elbow
            // pass through that plane continuously during a wave or embrace.
            Vector upper=sign<0?p.LUpper:p.RUpper;
            double free=ClothClamp(p.Walking+p.Free(sign)),tilt;
            if(free>=1 || p.RodHold>0)return root+upper;
            if(p.FrontRest){
                // Keep the elbow on its chosen side of the wrist as the
                // palm moves through shoulder height. Blend on interruption.
                double x=sign*reach.X,y=reach.Y;
                double inward=Math.Max(-.45,Math.Min(1.52,.32-.06*x-.04*y));
                double outward=2.78-.057*x+.012*y;
                double open=ClothClamp((sign<0?p.LOut:p.ROut)/Math.Max(.001,1-free));
                // A palm on its way to the chin folds over a low elbow.
                // Do not flare the elbow up to shoulder height halfway
                // through the yawn, then drive it back down on contact.
                double fold=Ramp(y,-4,11)*(1-Ramp(d,11,25))*(1-Ramp(open,.01,.18));
                inward+=(.59-inward)*fold;
                tilt=inward+(outward-inward)*open;
                // The upper arm starts to fold before the hand has reached
                // its target. The free vector is already weighted once.
                upper*=free*free*free;
                free*=free*free*free;
            }else{
                tilt=.05+1.15*p.Palm(sign)+.77/(1+Math.Exp(.34*(sign*reach.X-6)));
            }
            var pole=new Vector(Math.Cos(tilt)*sign,Math.Sin(tilt));
            double flex=Math.Sqrt(Math.Max(0,17.5*17.5-.25*d*d));
            var normal=new Vector(-reach.Y,reach.X)/Math.Max(.01,d);
            double projection=Vector.Multiply(normal,pole);
            Vector tangent=normal*Math.Tanh(1.3*projection);
            double blend=ClothClamp((d-12)/15);
            blend*=blend*(3-2*blend);
            Vector bend=pole+(tangent-pole)*blend;
            var solved=root+(reach*.495+bend*flex)*(1-free)+upper;
            // Shorten the projected upper arm on a deep fold rather than
            // stretching the lower sleeve as the fingers approach the chin.
            Vector fore=hand-solved;
            if(p.FrontRest && fore.Length>16.4){
                double projected=16.4+1.25*Math.Tanh((fore.Length-16.4)/1.25);
                solved=hand-fore*(projected/fore.Length);
            }
            return solved;
        }
        void FrillArt(){
            Silk("M7,-15 C7,-21 10,-21 12,-18 Q15,-16 12,-14 Q14,-11 11,-10 Q13,-7 10,-6 L10,-2 H8Z",
                "FFF8EF","E5D8DF",Thread,.74);
            Fill("M8,-17 Q8,-19 10,-19 Q13,-17 11,-15 L9,-14 10,-12 9,-6Z","FFFFF7");
            SeamLine("M9,-18 L10,-15 12,-14 M9,-13 L10,-11 11,-10 M9,-8 L10,-6","CFBAC8",.57);
        }
        void PuffArt(){
            Silk("M-5,0 Q-4,-5.9 1,-5.7 Q6,-5.6 6.6,1 Q8,6 6,8 Q5,14 5.5,17 Q0,21 -5,18 Q-7,15 -5,11 C-8,7 -7,3 -5,0Z",
                "324775","20274F",Seam,1.1,.53);
            Fill("M-5,0 Q-3,5 -1,7 L-4,6 Q-6,8 -2,12 L-5,11 Q-7,6 -5,0Z","22294D");
            Fill("M4,-3 Q8,3 5,7 L3,11 Q7,10 5,17 L2,18 Q4,7 1,7 Q5,7 4,-3Z","1B2243");
            Fill("M-3,-2 Q.5,-5 3,-2 L2,0 Q-1,-1 -4,1Z","465B94");
            SeamLine("M-4,10 Q-1,12 1,12 M2,10 Q4,9 5.6,7","435987",.65);
        }
        void SleeveArt(){
            Silk("M-5,0 Q-2,-3 3,-2 Q6,-2 6,4 L7.1,11 C3,13 -4,13 -7,10Z",
                "334372","24294F",Seam,.86,.26);
            Fill("M-4,-1 Q-3,-4 3,-3 L4,-1 Q2,0 0,.5 Q-2,.8 -4,2Z","2D3A63");
            Fill("M3,0 C3,6 -.5,6 -1,10 Q3,10 6,9 L5,2Z","1E2345");
            Fill("M-4,3 Q-1,2 1,3 L-4,4 L-5,8Z","485787");
        }
        void CuffArt(){
            Silk("M-5,-2 Q0,.5 5,-2 L6.6,1 Q8,3 4,4.3 Q2,5.6 0,4.5 Q-2,6 -4,4 Q-8,4 -6.5,1Z",
                "E5D7E1","FFF9F1",Thread,.95);
            Fill("M-5,0 L-3,3 -2,1 -.2,4 1,1 3,4 4,0Z","FFFDF6");
            SeamLine("M-3,1 L-3,3 M0,2 V4 M3,1 L4,3","B998AE",.57);
            Silk("M-7,-4 Q0,-1 7,-4 L7,0 Q0,3 -7,0Z","273865","252C56",Seam,.93);
            SeamLine("M-6,-2 Q-.8,.8 6,-2","F1BD72",.82);
            Dot(4.8,-1.5,1.12,"CA8B44");Dot(4.8,-1.6,.62,"FFE4AD");
        }
        void Strap(PuppetPose p,int sign){
            Point waist=LerpJoint(p.Hip,p.Chest,5.0/19);
            BodiceFrame(p,waist);
            BibFrame(p,sign);
            Fabric(Cloth.Frill,FrillArt);g.Pop();g.Pop();
        }
        void Sleeve(PuppetPose p,int sign,bool behind=false){
            Point shoulder=Shoulder(p,sign),elbow=BendElbow(p,sign),hand=p.Wrist(sign);
            var upper=elbow-shoulder;
            var lower=hand-elbow;
            double side=Math.Abs(p.Profile);
            double width=sign*(1-.09*sign*p.Turn+.113*side);
            Pin(shoulder.X,shoulder.Y,width,Math.Max(.39,upper.Length/17),ArmAngle(upper));
            Fabric(Cloth.PuffedSleeve,PuffArt);g.Pop();
            if(!behind)Strap(p,sign);
            double length=lower.Length;
            double cuff=Math.Max(1,length-6-1.1*side);
            Pin(elbow.X,elbow.Y,width,Math.Max(.17,cuff/11),ArmAngle(lower));
            Fabric(Cloth.Forearm,SleeveArt);g.Pop();
            Pin(elbow.X,elbow.Y,width,1,ArmAngle(lower));
            At(0,cuff);Fabric(Cloth.Cuff,CuffArt);g.Pop();g.Pop();
        }
        void ClosedHandArt(){
            // A relaxed rounded fist seen from the little-finger side.
            Silk("M-5.8,-4.7 C-4.1,-7.2 3.6,-7.8 5.5,-4.9 C8.6,-1.4 7.9,4.1 4.6,6.5 C1.2,9.1 -4.7,8.3 -6.7,4.2 Q-9,-.1 -5.8,-4.7Z",
                "FFEEDF","FFD8C7","512B3A",1.15,.32);
            Fill("M-6.4,1.2 Q-5.5,6.2 .5,6.5 Q5.3,6.5 6.7,2.5 C5.5,9.9 -6.7,8.3 -6.4,1.2Z","F8BAA8");
            Fill("M-4.7,-4 Q-1.2,-7.1 3.9,-4.5 C-1.2,-5.5 -3.7,-3.1 -5.5,.3Z","FFF9EE");
            SeamLine("M-6,3.6 Q-4.9,4.8 -3.4,4.1","99C28780",.55);
        }
        void PalmArt(){
            Silk("M-3.8,-1 Q-3,-3 -3,-4 Q0,-4.7 3,-4 Q3,-2.7 4,-1 Q5,1 3.1,3 Q-3,5 -4,1Z",
                "F2AB9D","FFE5D2",SkinLine,.83);
            Fill("M-3,-.2 Q-2,-2 2,-2 Q3,-1 3,1 Q0,4 -3,1Z","FFE6D6");
        }
        void FingerArt(){
            Silk("M-1.32,-.7 Q-.75,-1.7 1.05,-.9 Q1.5,.4 1.16,2.9 Q0,4.4 -1.14,3Z",
                "FFE5D5","FFC6B5",SkinLine,.62);
            Fill("M-.85,-1 L.95,-1 .8,1.7 Q.2,2.8 -.8,2Z","FFE9DA");
        }
        void ThumbArt(){
            Silk("M0,0 Q-1.3,-1 -1.7,1 L-1.6,3.5 Q-.4,5 1,3.4 L1.2,1Z",
                "FFE9D5","FFC8B1",SkinLine,.63);
            Oval(-.2,1,1.1,1.22,"FFE7D5");
        }
        void Fingers(PuppetPose p,int sign){
            Point hand=p.Wrist(sign);
            Vector axis=hand-BendElbow(p,sign);
            double angle=ArmAngle(axis),open=ClothClamp(p.Palm(sign)),grip=ClothClamp(p.Grip(sign));
            // Rotate toward an upright open palm without crossing the -180 seam.
            double target=-sign*180;
            double diff=(target-angle)*Math.PI/180;
            angle+=open*.64*Math.Atan2(Math.Sin(diff),Math.Cos(diff))*180/Math.PI;
            double scale=1-.055*sign*p.Turn;
            if(Math.Abs(p.Profile)>.24 && p.Walking>.35){
                double size=(.62+.38*Math.Abs(p.Profile))*scale;
                Pin(hand.X,hand.Y,sign*size,size,.86*angle);
                Fabric(Cloth.ClosedHand,ClosedHandArt);g.Pop();
                return;
            }
            Pin(hand.X,hand.Y,sign*scale,scale,angle);
            Fabric(Cloth.Palm,PalmArt);
            for(int j=3;j>=0;j--){
                double dist=j-1.5;
                double length=(j==3?.63:j==1?1:.84)*(1-.53*grip+.24*open);
                Pin(dist*2.03,1.42-.24*Math.Abs(dist)+grip*.28,1,length,
                    -dist*(3+11*open)+grip*8);
                Fabric(Cloth.Finger,FingerArt);g.Pop();
            }
            // Palm first, knuckles next, then the thumb wraps the held object.
            Fill("M-3,-.8 Q0,-2 3.9,-.5 L3.8,1.5 Q0,2.4 -3.7,1.5Z","FFE4D2");
            At(-3,-1.3,1,25+34*open-70*grip);
            Fabric(Cloth.Thumb,ThumbArt);g.Pop();
            g.Pop();
        }
    }
}
