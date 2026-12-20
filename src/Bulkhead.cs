using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // The portal, recessed corridor and moving leaf are independent cels.
        // Only the corridor is visible through the opening; the room appears
        // after the camera has followed the last step across the threshold.
        static readonly DrawingGroup[] walls=new DrawingGroup[5],doors=new DrawingGroup[5];
        static readonly Geometry doorFrame=Geometry.Parse("M143,222 V61 Q143,35 171,35 H267 Q293,35 293,61 V222 Z");
        void ShipDoor(double open){
            int tier=ViewTier;
            if(walls[tier]==null){
                walls[tier]=Cel(()=>Companionway(tier));
                doors[tier]=Cel(()=>DoorPanel(tier));
            }
            g.DrawDrawing(walls[tier]);
            if(open<1){
                g.PushClip(doorFrame);
                At(-153*open,0);
                g.DrawDrawing(doors[tier]);
                g.Pop();g.Pop();
            }
            Rule(143,222,293,222,"312E36",3.7);
            Rule(144,221,292,221,tier==3?"DCE3DE":"C5AE87",1.45);
        }
        void Companionway(int tier){
            bool oak=tier==2,light=tier==3;
            const string dark=ShipInk;
            string trim=oak?ShipOak:light?"64847D":ShipNavy;
            string metal=light?"BDCBC9":ShipBrass;
            string bevel=oak?"DEC6A5":light?"FAFAEE":"F0DABA";
            var wall=Geometry.Parse("M1,224 V29 Q1,6 25,6 H300 Q325,6 325,30 V224Z");
            g.DrawGeometry(oak?Grad("C7AA8C","AA8369"):light?Grad("EFEFE5","BDCDC9"):Grad("60637A","36425A"),Stroke(B(dark),2),wall);
            g.PushClip(wall);
            if(oak){
                for(int i=0;i<7;i++){
                    double y=28+i*29;
                    Rule(0,y,325,y,"785F51",1.4);
                    Rule(0,y+1,325,y+1,"82DDC5A6",1);
                }
                // A coil of spare line on a cast-iron double hook.
                At(96,141,1,6);
                for(int i=0;i<4;i++){
                    var centre=new Point(-2+i*1.8,11-i);
                    g.DrawEllipse(null,Stroke(B("68534A"),4),centre,14-i*2,23-i*.9);
                    g.DrawEllipse(null,Stroke(B("CFB58D"),2.3),centre,14-i*2,23-i*.9);
                }
                Shape("M-5,-13 Q14,4 12,25 Q11,39 17,40","5D4A40",4.4);
                Shape("M-5,-13 Q14,4 12,25 Q11,39 17,40","D1B994",2.5);
                Box(-10,-17,20,5,2,B("52494A"),dark);
                Rule(-8,-16,8,-16,metal);g.Pop();
            }else if(light){
                Fill("M1,155 Q59,154 128,126 V151 Q62,170 1,174Z M299,57 L326,43 V91 L299,99Z","91AEA6");
                Shape("M1,180 Q70,176 132,157","547573",1.65);
                Box(79,113,34,81,13,Grad("DFE6DF","B9C6BE"),"708884");
                for(int i=0;i<6;i++){
                    Rule(87,128+6*i,105,128+6*i,"FFFFFF",2.4);
                    Rule(87,127+6*i,105,127+6*i,"667C79",2.2);
                }
                Dot(96,182,2.2,"68857A");
            }else{
                // The brass fan follows the moulding of the liner's piano room.
                for(int x=17;x<326;x+=17)Rule(x,13,x,222,"49252835",1);
                Box(0,125,325,96,0,Grad("644852","45363E"));
                Box(0,120,325,6,0,B(dark));Rule(1,121,323,121,metal,1.7);
                Shape("M71,201 V144 L83,132 H109 L121,144 V201 Z M77,196 V147 L86,138 H106 L115,147 V196Z",metal,1);
                Shape("M96,185 V150 M96,179 L84,157 M96,179 L108,157 M96,179 L84,167 M96,179 L108,167",metal,1.55);
            }
            Box(0,210,325,14,1,B(trim),dark);
            Rule(0,212,324,212,metal,1.35);
            Box(309,15,12,207,4,Grad(metal,trim,1,0),dark);
            Box(0,5,325,12,2,B(trim),dark);
            Rule(7,9,316,9,metal,2.6);
            Fill("M0,17 H325 V24 L33,23 0,42Z","37333441");
            g.Pop();

            // Sheltered deck lamp: a wire cage, a flush luminaire or a fluted sconce.
            Oval(98,77,17,27,"29302731");
            if(oak){
                Box(84,55,24,34,9,Grad("EEE3C9","C9B088"),dark);
                Fill("M81,58 Q85,47 92,47 V43 H100 V47 Q108,48 111,58Z",trim,dark,1.5);
                Shape("M82,58 H110 M90,58 Q86,70 91,88 M102,58 Q106,70 101,88 M84,71 H108 M88,87 H104",dark,1.85);
                Rule(89,51,95,49,bevel,1.1);
            }else if(light){
                Box(87,43,18,48,9,B(trim),dark);
                Box(90,46,12,39,6,Grad("FFFBE6","E5DFCE"));
            }else{
                Fill("M80,45 H112 L105,89 H87Z","E3D3B3",dark,1.6);
                Shape("M80,45 H112 M86,89 H106 M88,45 L92,87 M104,45 L100,87 M96,90 V99",metal,2.3);
                Fill("M91,94 L96,104 L101,94Z",metal);
            }
            g.PushClip(new RectangleGeometry(new Rect(130,22,176,202)));
            Box(131,23,174,217,33,B(trim),dark);
            Box(134,26,168,215,31,B(metal),dark);
            Box(138,30,160,219,29,B(dark),trim);
            // Square off the foot of the rounded jamb, above the deck.
            g.PushClip(new RectangleGeometry(new Rect(130,190,176,34)));
            Box(131,190,174,46,0,B(trim));Box(134,190,168,46,0,B(metal));
            Box(138,190,160,46,0,B(dark));g.Pop();
            g.PushClip(doorFrame);
            Box(140,32,156,192,0,Grad(light?"475859":"262732",oak?"70594D":light?"94A39C":"574351"));
            Fill("M161,56 H276 V192 H161Z",oak?"413738":light?"4F6468":"292939");
            Fill("M143,35 L161,56 V192 L143,222Z M293,35 L276,56 V192 L293,222Z","66302E36");
            for(int i=0;i<5;i++){
                double x=170+23.5*i;
                Rule(x,57,x,191,"43302B37",1.7);
                Rule(x,192,x+(x-218)*.54,222,"6542363D",1);
            }
            Fill("M142,221 L161,192 H276 L294,221Z","3BD1B482");
            Rule(162,192,275,192,"494039",2);
            Rule(152,207,283,207,"5943373A",1.15);
            Rule(152,208,283,208,"55EEE2CE",1);
            g.Pop();
            g.Pop();
        }
        void DoorPanel(int tier){
            bool oak=tier==2,light=tier==3;
            const string rim=ShipInk;
            string metal=light?"A0B7B3":ShipBrass;
            string highlight=light?"F3F7EF":"E5D0AA";
            Box(140,32,154,193,0,oak?Grad("BB906D","87624F"):light?Grad("9DB8B3","4E746F"):Grad("76515A","462F39"),rim);
            if(oak){
                for(int i=0;i<7;i++){
                    double x=145+i*21;
                    Rule(x,34,x,219,"81634839",1.4);Rule(x+1,39,x+1,216,"47EFD0A4");
                    Rule(x+8,60+12*(i%3),x+8,174-4*(i%4),"39765C4D",1.2);
                }
                for(int i=0;i<2;i++){
                    double y=45+152*i;
                    Box(143,y,152,13,0,Grad("B09575","896F58"),rim);
                    Rule(145,y+1,291,y+1,highlight,1);
                    for(int x=156;x<292;x+=41)Dot(x,y+6.5,1.75,rim);
                }
                Dot(217,105,36,rim);
                Dot(217,104,34,metal);
                Dot(217,104,28,rim);
                g.DrawEllipse(Grad("6F7772","BAB6A2"),null,new Point(217,104),26,26);
                for(int i=0;i<10;i++){
                    double a=i*Math.PI/5;Dot(217+31*Math.Cos(a),104+31*Math.Sin(a),1.35,rim);
                }
                Fill("M196,99 Q200,85 216,82 L223,82 L196,110Z","54F2F2DE");
            }else if(light){
                Box(154,45,129,164,18,B("2054706F"),"D1DDD3");
                Box(164,56,108,65,18,Grad("486269","96ABA7"),rim);
                Box(167,59,102,59,15,Grad("536B70","A0B9B5"),"BACEC8");
                Fill("M169,76 Q169,60 187,60 H215 L179,117 Q169,115 169,104Z M225,60 H235 L199,117 H189Z","45D8E6DA");
                for(int i=0;i<3;i++)Rule(168,184+i*4,210,184+i*4,rim,1.65);
            }else{
                Shape("M154,207 V66 L175,45 H261 L282,66 V207Z M161,200 V69 L178,52 H258 L275,69 V200Z",metal,1.1);
                Fill("M218,61 L253,99 218,137 183,99Z","333845",metal,2.2);
                Fill("M218,71 L224,93 242,99 224,105 218,127 212,105 194,99 212,93Z",metal,rim);
                Shape("M218,71 V127 M194,99 H242",highlight,1.25);
                Rule(218,141,218,189,metal,1);
            }
            Box(263,135,16,41,7,B(rim),metal);
            Dot(271,145,4,metal);Dot(271,166,4,metal);
            Rule(271,145,271,166,metal,5);Rule(270,145,270,166,highlight,1.1);
            Rule(292,36,292,221,rim,2.5);
        }
    }
}
