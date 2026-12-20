using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        enum Distraction { None, Snack, Trophy, Rich, Doze }
        Distraction distraction,previousThought;
        double thoughtStart,nextThought;
        int dreamFish;
        const double ThoughtLength=4.6;
        internal bool Dreaming {get{return distraction!=Distraction.None;}}
        internal bool Nodding {get{return distraction==Distraction.Doze;}}
        public bool SmoothMotion {
            get{
                if(Switching)return true;
                if(Island && !InCabin)
                    return HoldingBowl || BowlReturning || Dreaming || Returning || DeckTouch || RiceFalling || Busy || cast==Cast.Bite ||
                        cast==Cast.Won || cast==Cast.Wait && elapsed<CastEnd || Now%4.83>4.48;
                return FurnitureMoving || MovingWindow || Carried || Landing || Entering || Crossing || InMotion && !Asleep || HomeTouch ||
                    blendSource!=null && Now<blendStart+blendLength ||
                    !Asleep && (FrontBlink(Now+.12)>0 || FrontBlink(Now)>0);
            }
        }
        void ResetThought(){
            distraction=Distraction.None;
            nextThought=Now+5+idleRandom.NextDouble()*4;
        }
        void WaitForBite(){
            if(!Island || InCabin || Returning || DeckTouch || cast!=Cast.Wait || !Fishing){
                distraction=Distraction.None;
                return;
            }
            if(Dreaming){
                if(Now-thoughtStart<ThoughtLength)return;
                distraction=Distraction.None;
                nextThought=Now+9+idleRandom.NextDouble()*9;
            }
            if(Now<nextThought || (book.Next-FishingUtc)<(ThoughtLength+2)*TimeSpan.TicksPerSecond)return;
            // Alternate quiet thoughts with short naps. Never schedule across a bite.
            if(previousThought!=Distraction.Doze && previousThought!=Distraction.None && idleRandom.Next(3)!=0)
                distraction=Distraction.Doze;
            else {
                do distraction=(Distraction)idleRandom.Next(1,4);
                while(distraction==previousThought);
            }
            previousThought=distraction;thoughtStart=Now;
            dreamFish=Fishery.Pools[4][idleRandom.Next(Fishery.Pools[4].Length)];
        }
        // The hand and the rod follow the same pivot as the body.
        double FishingLean(double t,out double lids,out double jolt){
            lids=0;jolt=0;
            if(cast!=Cast.Wait && cast!=Cast.Ready)return 0;
            double blink=Now%4.83;
            lids=Pulse((blink-4.61)/.19);
            if(DeckTouch)return headTap?-1.1*Gate(PatAge,0,.27,.64,1.56)*DeckPatWeight:0;
            if(!Dreaming)return 0;
            if(!Nodding)return -2.4*Ease(t/.62)*(1-Ease((t-3.8)/.7));
            double sleep=Ease((t-.32)/1.25)*(1-Ease((t-3.24)/.135));
            lids=Math.Max(sleep,Math.Max(lids,Pulse((t-3.88)/.16)));
            jolt=Pulse((t-3.30)/.45);
            return sleep*(3.6+1.8*Math.Sin(4.6*t)) - jolt*3.5 + Pulse((t-3.75)/.36)*.9;
        }
        void Daydream(double t){
            if(!Dreaming)return;
            if(Nodding){
                for(int i=0;i<3;i++){
                    double u=(t-1-i*.53)/1.38;
                    if(u<=0 || u>=1 || t>=3.32)continue;
                    g.PushOpacity(Pulse(u)*(1-Ease((t-3.15)/.17)));
                    At(202+26*u,111-48*u,.48+.65*u,-12+11*Math.Sin(5*u));
                    if(FishLeft)g.PushTransform(new ScaleTransform(-1,1));
                    Shape("M-5,-6 H5 L-5,6 H5","463455",4.5);
                    Shape("M-5,-6 H5 L-5,6 H5","E8FBFF",2.5);
                    if(FishLeft)g.Pop();
                    g.Pop();g.Pop();
                }
                if(t>3.27 && t<3.97){
                    double p=Pulse((t-3.27)/.7);
                    At(204,89-8*p,.65+.45*p,14);
                    g.PushOpacity(Math.Min(1,p*4));
                    Rule(0,-9,0,2,"4A3041",7);Rule(0,-9,0,2,"FFDA76",4);
                    Dot(0,9,3.7,"4A3041");Dot(0,9,2.2,"FFDA76");
                    g.Pop();g.Pop();
                }
                return;
            }
            g.PushOpacity(Ease(t/.24)*(1-Ease((t-3.9)/.58)));
            for(int i=0;i<2;i++){
                double p=Ease((t-i*.15)/.24);
                if(p>0)g.DrawEllipse(B("E8F4FBFF"),Stroke(B("BB405375"),1.15),
                    new Point(185+i*10,93-i*10+1.4*Math.Sin(3*t+i)),p*(3+i*2),p*(3+i*2));
            }
            double appear=Ease((t-.24)/.42);
            if(appear>0){
                At(225,55+Math.Sin(2.2*t)*2,appear+.055*Pulse((t-.66)/.38));
                Fill("M-28,15 C-48,12 -44,-12 -29,-13 C-27,-29 -7,-31 1,-23 C13,-35 32,-24 31,-13 C49,-7 46,15 30,17 C25,29 8,29 0,23 C-9,32 -26,28 -28,15 Z","EDF4FBFF","435578",1.7);
                Shape("M-33,-6 Q-28,-10 -25,-10 Q-23,-21 -12,-21","FFFFFF",2.8);
                double beat=Math.Sin(t*3);
                if(distraction==Distraction.Snack)RiceIcon(new Point(0,beat),32);
                else if(distraction==Distraction.Rich){
                    for(int i=0;i<3;i++)Coin(-12+i*12,i==1?-5+beat:5-beat,9);
                }else FishIcon(dreamFish,0,beat,48,beat*8);
                Star(22,9,4.4+beat);Star(-21,-10,3.5-beat);
                g.Pop();
            }
            g.Pop();
        }
    }
}
