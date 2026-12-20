using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // Each stateroom remembers its own target. Reversing mid-travel starts
        // from the exact amount of window that is currently exposed.
        internal bool YachtOpen=true,SuiteOpen=true;
        int movingTier;
        double windowStart=-10,windowFrom,windowTime;
        bool Bedroom {get{return InCabin && ViewTier>=3 && CabinIndex==ViewTier-2;}}
        bool MovingWindow {get{return Bedroom && movingTier==ViewTier && Now-windowStart<windowTime;}}
        bool VisibleSeascape {get{return !SternOnly && (CabinIndex==0 || Bedroom && (MovingWindow || OpenTarget));}}
        bool OpenTarget {get{return ViewTier==3?YachtOpen:SuiteOpen;}}
        double ExposureAt(int bay){
            if(bay==0)return 1;
            if(bay!=ViewTier-2)return 0;
            double target=OpenTarget?1:0;
            if(movingTier!=ViewTier || Now>=windowStart+windowTime)return target;
            return windowFrom+(target-windowFrom)*Ramp(Now-windowStart,0,windowTime);
        }
        bool WindowHit(){
            if(!Bedroom || ToolsOpen || Corner.Contains(Hover) ||
                !interiors[ViewTier-2].Value.IsGlass(Hover))return false;
            Point local;
            return !ActorPoint(Hover,out local);
        }
        void ToggleWindow(){
            if(!Bedroom || Entering || Crossing)return;
            Sound(Cue.Shutter);windowFrom=ExposureAt(CabinIndex);
            if(ViewTier==3)YachtOpen=!YachtOpen;else SuiteOpen=!SuiteOpen;
            windowStart=Now;movingTier=ViewTier;
            windowTime=.19+(ViewTier==3?.76:.86)*Math.Abs((OpenTarget?1:0)-windowFrom);
            if(MotionStarted!=null)MotionStarted();
            Invalidate();
        }
        void DrawShutters(int bay,double open){
            if(bay==0)return;
            bool hot=bay==CabinIndex && !Entering && !Crossing && WindowHit();
            if(ViewTier==3){
                // A little of each painted slat remains visible in the stack.
                double step=9.69-8.97*open;
                for(int i=6;i>=0;i--){
                    double top=26.4+i*step;
                    Box(92,top,172,11.1,1.15,Grad("E8D6B7","C0A183"),"846655");
                    Box(92,top+.6,172,7.85,.8,Grad("F7EBD4","E7CFA9"));
                    Rule(93,top+1.19,263,top+1.19,"FFFFF3",.78);
                    Rule(93,top+8.68,263,top+8.68,"AF8565",.82);
                    for(int j=0;j<2;j++){
                        double x=115+110*j;
                        Box(x,top,3.4,9,0,B("CAB291"));
                        Rule(x+.5,top+.6,x+.5,top+8,"F3DFB0",.65);
                    }
                }
                double y=85-32*open+1.3*open*Math.Sin(Now*2.2);
                Rule(240,31,240,y,"694C43",1.8);
                Rule(239.8,31,239.8,y,"FDE3BA",.84);
                g.DrawEllipse(B(hot?"FFDC8F":"DDA864"),Stroke(B("59445A"),1),new Point(240,y),2.6,3.3);
                Dot(239.3,y-.8,.87,"FFE9B6");
                return;
            }
            // Recessed panels slide into wall pockets. A split brass sun
            // and matching handles travel with the panels, not with the camera.
            for(int s=-1;s<=1;s+=2){
                Pin(157+s*97*open,0,s,1);
                Box(-.3,10,117,83,1.2,Grad("615474","887389"),"493F57");
                Box(4,13,109,74,2,Grad("85728D","9C889E"),"57445D");
                Box(6.6,14.8,103.8,69,1.7,Grad("76627C","8E788B"),"BDA292");
                Rule(2,15,2,86,"DFBD8D",1.25);
                Rule(7.4,23,111,23,"B69A89",.9);
                Rule(7.4,66,111,66,"B69A89",.9);
                g.PushClip(new RectangleGeometry(new Rect(0,15,34,57)));
                g.DrawEllipse(B("A47768"),Stroke(B("524053"),.9),new Point(0,43),10.3,10.3);
                g.DrawEllipse(B("ECCD8F"),Stroke(B("FFE6AC"),1),new Point(0,43),8.4,8.4);
                for(int i=-3;i<=3;i++){
                    double theta=Math.PI*i/7;
                    At(0,43,1,theta*180/Math.PI);
                    Fill("M11.5,0 L13.3,-1.2 L18,0 13.3,1.2Z","F4D29B");
                    g.Pop();
                }
                Rule(.57,30,.57,56,"745454",.78);g.Pop();
                Box(8.4,53,4.2,10,2,B("624858"));
                Box(8.1,52.5,3.1,9.4,1.4,Grad(hot?"FFF1B5":"F3CF95","BE8D68"),"674B54");
                Rule(9,54,9,59,"FFF0C8",.68);
                g.Pop();
            }
        }
    }
}
