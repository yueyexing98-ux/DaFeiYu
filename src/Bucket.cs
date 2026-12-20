using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        bool bucketMenu;
        static DrawingGroup bucketFrame,riceBed,riceCrown,glassMarks;
        static readonly Rect gaugeWindow=new Rect(-11.7,26.8,23.4,33.2);
        const double gaugeBase=59.5,bowlStep=6.15;
        Rect FeedButton;
        // A quick drag still moves the window. Only the original, captured
        // press can become a meal, and the debit happens on a valid release.
        const double BowlHold=.42;
        double bucketDown=-10,bowlReturn=-10,addedAt=-10;
        Point ricePointer,returnPoint,handOff;
        bool handOffPending;
        internal bool HoldingBowl {get{return bucketDown>=0;}}
        internal bool BowlReturning {get{return Now-bowlReturn>=0 && Now-bowlReturn<.26;}}
        bool BowlRaised {get{return HoldingBowl && Now-bucketDown>=BowlHold;}}
        Point BucketMouth {get{return new Point(FishLeft?RoomWidth-30:30,161);}}
        Point Unmirror(Point p){
            double x=(FishLeft?RoomWidth-p.X:p.X)-163,y=p.Y-FootY-boatLift;
            return new Point(163+x*boatCos+y*boatSin,FootY+y*boatCos-x*boatSin);
        }
        internal void HoldBucket(Point stage){
            if(!AtLake || Returning || ToolsOpen)return;
            bucketDown=Now;ricePointer=stage;bowlReturn=-10;
            WakeUI();
        }
        internal void CancelBucket(){
            bucketDown=-10;bowlReturn=-10;Invalidate();
        }
        internal bool MoveBowl(Point stage){
            if(!BowlRaised)return false;
            ricePointer=stage;Invalidate();return true;
        }
        bool BowlOnActor(Point stage){
            if(!AtLake || Returning || PanelOpen || visiblePose==null)return false;
            var p=Unmirror(stage);
            // Head and torso are generous targets. A rod, loose hair or
            // the tail behind the basket cannot accept a stray release.
            double x=(p.X-actorX)/actorScale,y=(p.Y-actorY)/actorScale;
            var center=Skull(visiblePose);
            if(Math.Pow((x-center.X)/43,2)+Math.Pow((y-center.Y-5)/49,2)<=1)return true;
            var chest=visiblePose.Chest;
            return Math.Pow((x-chest.X)/34,2)+Math.Pow((y-chest.Y-18)/37,2)<=1;
        }
        internal bool DropBowl(Point stage){
            if(!BowlRaised){CancelBucket();return false;}
            ricePointer=stage;bucketDown=-10;
            bool target=BowlOnActor(stage);
            if(sea.Damaged || !HasFood || Data==null){
                Notice(sea.Damaged?"存档异常，已暂停用饭":"还没有可用的米饭");return true;
            }
            if(target && FeedAndFish()){
                addedAt=Now;PanelDirty=true;
                // A paid bite or catch always finishes its animation first.
                // A deferred handoff has no power to spend another bowl.
                if(CanShowMeal){
                    handOff=Unmirror(stage);BeginDeckMeal(true);
                }else mealWaiting=true;
            }else{
                if(target)Notice("保存失败，米饭已退回");
                bowlReturn=Now;
                returnPoint=new Point(Math.Max(0,Math.Min(RoomWidth,stage.X)),Math.Max(0,Math.Min(RoomHeight,stage.Y)));
            }
            Invalidate();return true;
        }
        void DrawBucketDrag(){
            if(!HoldingBowl && !BowlReturning)return;
            Point home=BucketMouth;
            if(BowlReturning){
                double u=Ease((Now-bowlReturn)/.26);
                Point pos=returnPoint+(home-returnPoint)*u;
                pos.Y-=19*Pulse(u);
                HeldRice(pos,35*(1-u));return;
            }
            double age=Now-bucketDown;
            if(age<.085)return;
            if(!BowlRaised){
                Dot(home.X,home.Y-12,10.6,UiInk);
                BowlRing(home.X,home.Y-12,7.5,2.1,Math.Min(.999,age/BowlHold));
                return;
            }
            if(!HasFood || sea.Damaged){
                Bubble(sea.Damaged?"存档异常":"米饭不足",home.X,home.Y-41);return;
            }
            bool accepts=BowlOnActor(ricePointer);
            double lift=Ease((age-BowlHold)/.17);
            Point end=ricePointer;
            if(DeckTarget(end)=="bucket")end=new Point(home.X,home.Y-17);
            Point bowl=home+(end-home)*lift;
            bowl.Y-=7*Pulse(lift);
            double size=accepts?29:36;
            if(accepts){
                Glow(bowl.X,bowl.Y,24,20,"A4FFDE8C");
                for(int s=-1;s<=1;s+=2)Star(bowl.X+s*19,bowl.Y-5+s*6,3.3+.92*Math.Sin(Now*7+s));
            }
            HeldRice(bowl,size*(.64+.36*lift));
        }
        void DrawFishingClock(){
            if(!MealActive || actorImage==null || visiblePose==null || book.PausedAt>0)return;
            // Draw after undoing the world mirror. A rising tuft pushes the
            // clock up slightly, but resting breaths don't jiggle the digits.
            string time=FishingTime;
            double top=actorY+actorImage.Bounds.Top*actorScale;
            double k=Math.Max(.64,Math.Min(controlZoom,(top-6)/27.0));
            double width=time.Length>5?94:77;
            double x=FishLeft?RoomWidth-actorX:actorX;
            x=Math.Max(3+width*k/2,Math.Min(RoomWidth-46*controlZoom-width*k/2,x));
            double y=Math.Max(14*k+1,Math.Min(33,top-5-13.5*k));
            double sinceMeal=Now-addedAt;
            bool bonus=sinceMeal>=0 && sinceMeal<1.34;
            At(x,y,k);
            Plate(1,new Rect(-width*.5,-13.25,width,26.5),13);
            double cx=13-width*.5;
            Emblem(Symbol.Float,cx,-.5,19.5);
            FitLabel(bonus?"+30 分钟":time,9,-.93,bonus?12:14,width-31,bonus?UiSea:UiInk,bold,.5);
            g.Pop();
        }
        const double RiceHintWidth=191,RiceHintHeight=64;
        internal long TokensToNextBowl {get{return Data==null?0:Snapshot.Capacity-Data.Charge;}}
        void ShowFeedButton(){
            double w=RiceHintWidth*controlZoom,h=RiceHintHeight*controlZoom;
            FeedButton=new Rect(Math.Max(2,Math.Min(RoomWidth-w-2,Hover.X-w/2)),
                Math.Max(2,Math.Min(RoomHeight-h-2,Hover.Y-h/2)),w,h);
            quickSince=Now;WakeUI();
        }
        public bool OverFeedButton(Point p){return bucketMenu && FeedButton.Contains(p);}
        void BowlRing(double x,double y,double r,double width,double fraction){
            var center=new Point(x,y);
            g.DrawEllipse(null,Stroke(B("486DA8BA"),width),center,r,r);
            if(fraction<=0)return;
            if(fraction>=1){g.DrawEllipse(null,Stroke(B("9DF4DF"),width),center,r,r);return;}
            double angle=2*Math.PI*fraction;
            var arc=new StreamGeometry();
            using(var ctx=arc.Open()){
                ctx.BeginFigure(new Point(x,y-r),false,false);
                ctx.ArcTo(new Point(x+r*Math.Sin(angle),y-r*Math.Cos(angle)),
                    new Size(r,r),0,fraction>.5,SweepDirection.Clockwise,true,false);
            }
            g.DrawGeometry(null,Stroke(B("9DF4DF"),width),arc);
        }
        void DrawRicePanel(){
            g.PushOpacity(OpenProgress);
            At(FeedButton.X,FeedButton.Y,controlZoom);
            KeyCap(new Rect(0,0,RiceHintWidth,RiceHintHeight),true,false,16);
            RiceBowl.Draw(g,31,22.4,26*.96,0);
            if(Data!=null && !sea.Damaged)
                FitLabel(Exact(Stock)+" 碗",31,46,11.3,49,UiCream,bold,.5);
            At(19,0);
            if(sea.Damaged || Data==null){
                Text(sea.Damaged?"存档异常":Failed?"读取失败":"正在读取用量",99,31,13,UiCream,medium,.5);
            }else if(Stock>=Fishery.BowlLimit){
                Text("饭桶已满",99,21,14,UiSun,bold,.5);
                Text("长按拖拽投喂大肥鱼",99,42,10.8,"D3F2E8",medium,.5);
            }else{
                // The barrel always uses the combined balance, even with a single-agent report open.
                Text("还差",36,15,12,UiCream,medium);
                FitLabel(Exact(TokensToNextBowl),94.5,15,14.5,63,UiSun,bold,.5);
                Text("Token",129,15,11.6,UiCream,medium);
                Text("获取下一碗米饭",99,33.5,12.3,UiCream,medium,.5);
                Text("长按拖拽投喂大肥鱼",99,50,10.8,"D3F2E8",medium,.5);
            }
            g.Pop();g.Pop();
            g.Pop();
        }
        // The bucket is only a view of the existing ledger. Keep pending animation
        // separate from the actual balance so a meal can be spent mid-flight.
        // Independent showers may overlap. A fresh log line never rewinds a
        // grain already in the air. The token ledger is still updated instantly.
        static readonly double[] fallSeconds={1.01,.91,.80,.68,.565};
        static readonly double[] spread={1.19,1.40,1.61,1.86,2.04};
        static readonly int[] drops={7,15,29,53,88};
        struct Shower {
            public double Start,Amount;
            public int Tier,Phase;
            public double Finish {get{return Start+spread[Tier]+fallSeconds[Tier]*1.51;}}
            public double Pending(double now){
                return Amount*(1-Ease((now-Start-fallSeconds[Tier])/(spread[Tier]+.15)));
            }
        }
        readonly List<Shower> rain=new List<Shower>(4);
        double lastRead=double.NaN;
        int rainPhase;
        internal int RainTier {get;private set;}
        internal bool RiceFalling {
            get{
                double now=Now;
                for(int i=0;i<rain.Count;i++)if(rain[i].Start<=now && rain[i].Finish>now)return true;
                return false;
            }
        }
        double PendingRice {
            get{
                double now=Now,amount=0;
                for(int i=0;i<rain.Count;i++)amount+=rain[i].Pending(now);
                return amount;
            }
        }
        internal double BucketAmount {get{return Stock>=Fishery.BowlLimit?Fishery.BowlLimit:Math.Max(0,Stock+Level-PendingRice);}}
        internal static double Gauge(double amount){
            // Five physical graduations. The ring alone tracks fractional
            // progress after the visible rice reaches the lip.
            return Math.Min(5,Math.Max(0,amount));
        }
        void ReceiveRice(Snapshot next){
            double now=Now,seconds=now-lastRead;
            lastRead=now;
            for(int i=rain.Count-1;i>=0;i--)
                if(now>=rain[i].Finish || now<rain[i].Start)rain.RemoveAt(i);
            if(!Island || InCabin || Data==null || next.Lifetime<Data.Lifetime){
                rain.Clear();return;
            }
            long delta=next.Lifetime-Data.Lifetime;
            if(delta<=0)return;
            double rate=delta/(double.IsNaN(seconds) || seconds<=0?1:seconds);
            RainTier=rate<1000?0:rate<5000?1:rate<20000?2:rate<60000?3:4;
            double amount=delta/(double)Snapshot.Capacity;
            // Bound the work even if someone repeatedly presses F5.
            if(rain.Count>=8){
                var last=rain[rain.Count-1];last.Amount+=amount;rain[rain.Count-1]=last;
            }else{
                rainPhase=(rainPhase+97)%2003;
                rain.Add(new Shower{Start=now,Amount=amount,Tier=RainTier,Phase=rainPhase});
            }
            if(MotionStarted!=null)MotionStarted();
        }
        static DrawingGroup grainArt;
        void GrainArt(){
            Fill("M-1.9,1.5 C-2.7,-1 -.8,-4.6 .8,-3.7 C2.9,-2.8 2.3,2.9 .4,3.7 Q-1.3,4 -1.9,1.5Z",ShipWood,"BA283550",.87);
            Oval(-.22,-.54,1.64,3.01,ShipCream);
            Oval(-.64,-1.48,.67,1.39,"FFFDF5");
        }
        void Grain(double x,double y,double degrees,double scale){
            if(grainArt==null)grainArt=Cel(GrainArt);
            At(x,y,scale,degrees);
            g.DrawDrawing(grainArt);
            g.Pop();
        }
        void RiceShower(double nearRim,double top){
            double now=Now;
            for(int j=0;j<rain.Count;j++){
                var shower=rain[j];
                if(now<shower.Start || now>=shower.Finish)continue;
                int tier=shower.Tier,n=drops[tier];
                double t=now-shower.Start,step=spread[tier]/(n-1);
                // Visit only the part of each batch still in the viewport.
                int first=Math.Max(0,(int)((t-fallSeconds[tier]*1.51)/step)-1);
                int last=Math.Min(n-1,(int)(t/step)+1);
                for(int i=first;i<=last;i++){
                    int id=shower.Phase+i;
                    double jitter=i==0 || i==n-1?0:((id*83)%29-14)*.025;
                    double u=(t-step*(i+jitter))/(fallSeconds[tier]*(1+((id*43)%11-5)*.009));
                    if(u<0 || u>=1.42)continue;
                    double dx=(id*19+4)%31-15;
                    double spin=(id%2==0?1:-1)*(128+id%4*48);
                    double size=.78+.09*((id*17)%5);
                    double angle=spin*u+(id*137)%360;
                    if(u<1){
                        double source=(id*29+7)%47-23;
                        double x=dx+(source-dx)*(1-Ease(u))+3*Math.Sin(id+u*3)*(1-u);
                        double y=-163+174*(.21*u+.79*u*u);
                        // On the left-facing deck the option button is above the rice.
                        if(FishLeft && y< -107)continue;
                        bool underMenu=FishLeft && y< -91;
                        if(underMenu)g.PushOpacity(Ease((y+107)/16));
                        Grain(x,y,angle,size);
                        if(underMenu)g.Pop();
                    }else{
                        double k=(u-1)/.42;
                        // Drop behind the front lip, then into the gauge window.
                        double y=11+(top-11)*k;
                        if(y<22){
                            g.PushClip(new EllipseGeometry(new Point(0,11.3),20.2,5.7));
                            Grain(dx*(1-.36*k),y-9*nearRim*Pulse(k),angle,size);
                            g.Pop();
                        }else if(y>24 && top>29){
                            g.PushClip(new RectangleGeometry(gaugeWindow,3.4,3.4));
                            g.PushOpacity(1-Ease((k-.74)/.26));
                            Grain(dx*.64,y,angle,size*.7);
                            g.Pop();g.Pop();
                        }
                    }
                }
            }
        }
        void BarrelArt(){
            // The near lip, hoops and foot all turn around the same axis.
            Fill("M-22.7,12 H22.7 L20,69 C19,79 -19,79 -20,69 Z",ShipWood,ShipInk,1.75);
            Fill("M8,16 L22,14 L19,69 Q16,73 9,74 L14,54 15,26Z","B88766");
            Fill("M-21.6,16 Q-2,28.5 21.5,16 L21,21 Q5,30 -21.3,21Z","AC7B5D");
            Fill("M-19.7,21 L-16,22.5 -15,63 -18,62Z","F5D8AC");
            Shape("M-16,23 L-14.8,61 M16,23 L14.6,62",ShipOak,1);
            Fill("M-20.8,60 C-15,66 15,66 20.8,60 L20.5,68 C19.5,78 -19.5,78 -20.5,68 Z",ShipNavy,ShipInk,1.55);
            Shape("M-19.8,63 Q-9,69.5 19.8,64",DustBlue,1.1);
            // Enamel lifting eyes, with a recessed brass pivot on each side.
            for(int i=-1;i<=1;i+=2){
                At(i*22,21);
                Box(-4,-4.8,8,10.4,3.4,B(ShipNavy),ShipInk);
                Dot(0,0,2.45,ShipBrass);Dot(-.53,-.7,.98,ShipCream);
                g.Pop();
            }
            Fill("M-24,11.2 H24 V15 C24,25 -24,25 -24,15 Z",ShipSea,ShipInk,1.7);
            Fill("M13,18 Q20,16 23,13 L23,15 Q22,18 13,20.2Z","557C7E");
            g.DrawEllipse(B("F3D8AC"),Stroke(B(ShipInk),1.8),new Point(0,11.3),24,8.1);
            g.DrawEllipse(B(ShipOak),Stroke(B("614644"),1.05),new Point(0,11.3),20.2,5.7);
            Fill("M-19.9,11.7 C-20,4 20,4 20,11.6 Q18,13.7 14.4,14.8 Q5,8 -19.9,11.7Z","644947");
            Shape("M-21.3,8.6 Q-16,4.6 -5,4.6 M-18,15 Q-10,18 3,17.9",ShipCream,1.1);
            // The aperture looks into a shaded wooden interior, with no
            // transparent hole through the desktop below the graduations.
            Box(-13.45,25.1,26.9,36.6,5.4,B(ShipBrass),ShipInk);
            g.DrawRoundedRectangle(B("735447"),Stroke(B("57403C"),1.08),gaugeWindow,3.4,3.4);
            Fill("M-11,30 Q-11,27 -8,27 H8 Q11,27 11,30 V58 L8,55 V32 Q-4,30 -11,32 Z","5B4645");
        }
        void RiceBedArt(){
            // A single soft mass with a scalloped surface reads as rice
            // even at the smallest size. Leave the middle free of stipple.
            Fill("M-13,1.9 Q-9.6,-.7 -7,1 Q-4,-.8 -1,.6 Q2,-.9 5,.7 Q9,-.6 13,1.7 V37 H-13Z",ShipCream);
            Fill("M7.8,.7 Q10,.2 13,1.9 V37 H5 Q8.8,30 8.8,24 L7.1,17 Q10.5,9 7.8,.7Z","EBD5B5");
            Shape("M-6.8,3.8 l2.2,-1 M1.6,5 l2.6,.8 M-2.6,11 l2.5,-.85 M4.2,17.5 l2.6,-1 M-2,22.7 l2.3,.75 M2,27.5 l2.1,-1",
                "DFC6A1",1.08);
        }
        void RiceCrownArt(){
            Fill("M-21,6 Q-18,3 -14,3 Q-11,.5 -8,1.3 Q-6,-1 -2,.2 Q2,-1 5,.7 Q9,-.3 12,2 Q17,1.9 21,5 V17 H-21Z",ShipCream);
            Fill("M-19,4 Q-16,4 -12,5 Q5,9 17,3 L21,6 V16 H-20Z","ECD6B7");
            Shape("M-10,3.5 l2,-.9 M-3,2.1 l2.3,.7 M5,4 l2.6,-1",ShipWood,1);
        }
        void GraduationArt(){
            for(int i=1;i<=5;i++){
                double y=gaugeBase-i*bowlStep;
                Rule(-11.5,y,-5.6,y,ShipNavy,2.25);
                Rule(-11.4,y-.3,-5.8,y-.3,ShipCream,.94);
            }
            Rule(9.6,31,9.6,54,"50FFF6E5",1.15);
            Fill("M-11.7,42 L2.6,26.8 H8 L-11.7,48Z","21FFF6E5");
        }
        internal static string BowlCount(long bowls){return bowls>99?"99+":bowls.ToString(System.Globalization.CultureInfo.InvariantCulture);}
        void RiceBucket(double offset){
            At(offset+30,155);
            if(AtLake && !PanelOpen && DeckTarget(Hover)=="bucket")Glow(0,40,42,57,"90FFF1C3");
            Oval(1,76,23.5,4.2,"59283550");
            if(bucketFrame==null)bucketFrame=Cel(BarrelArt);
            g.DrawDrawing(bucketFrame);
            double amount=BucketAmount;
            double marks=Gauge(amount);
            double top=gaugeBase-bowlStep*marks;
            if(marks>0){
                if(riceBed==null)riceBed=Cel(RiceBedArt);
                g.PushClip(new RectangleGeometry(gaugeWindow,3.4,3.4));
                At(0,top);g.DrawDrawing(riceBed);g.Pop();g.Pop();
            }
            double nearRim=Ease((marks-4.9)/.1);
            if(nearRim>0){
                if(riceCrown==null)riceCrown=Cel(RiceCrownArt);
                g.PushClip(new EllipseGeometry(new Point(0,11.3),20.2,5.7));
                At(0,20.5-12*nearRim);g.DrawDrawing(riceCrown);g.Pop();g.Pop();
            }
            if(RiceFalling)RiceShower(nearRim,top);
            if(glassMarks==null)glassMarks=Cel(GraduationArt);
            g.PushClip(new RectangleGeometry(gaugeWindow,3.4,3.4));
            g.DrawDrawing(glassMarks);g.Pop();
            // The engraved count stays legible even if the whole deck is mirrored.
            if(FishLeft)g.PushTransform(new ScaleTransform(-1,1));
            string count=BowlCount((long)amount);
            double k=controlZoom*.48+.52;
            At(0,72,k);
            Plate(15,new Rect(-13.4,-13.4,26.8,26.8));
            BowlRing(0,0,9.32,1.72,amount>=Fishery.BowlLimit?1:amount-Math.Floor(amount));
            Text(count,0,0,Math.Min(12,29.0/count.Length),White,bold,.5);
            g.Pop();
            if(FishLeft)g.Pop();
            g.Pop();
        }
    }
}
