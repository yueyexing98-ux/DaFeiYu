using System;
using System.Windows;
using System.Windows.Media;
#if !PORTABLE
using System.Windows.Interop;
#endif

namespace Pulse {
    partial class Face {
        DrawingGroup actorImage;
        DrawingVisual actorMask;
        PuppetPose visiblePose;
        double actorX,actorY,actorScale;
        bool deckTap,headTap,patBusy;
        int taps,patSide=1;
        const double DashTime=4.68,ShyTime=2.14,TickleTime=2.02,HuffTime=2.68;
        double retreatWindow=double.PositiveInfinity;
        bool ShortRetreat {get{return deckTap && taps>=3 && headTap && retreatWindow<DashTime+.05;}}
        double PatAge {get{return Now-lastTap;}}
        double PatLength {get{return taps>=3 && !ShortRetreat?(headTap?DashTime:HuffTime):(headTap?ShyTime:TickleTime);}}
        bool PatLive {get{return taps>0 && PatAge>=0 && PatAge<PatLength;}}
        bool DeckTouch {get{return deckTap && PatLive && (cast==Cast.Ready || cast==Cast.Wait);}}
        bool HomeTouch {get{return !deckTap && PatLive && !Napping && !Waking;}}
        bool Darting {get{return PatLive && headTap && taps>=3;}}
        PuppetPose patFrom;
        void ClearPat(){
            if(!deckTap && Darting && motion==Motion.Play)since-=Math.Max(0,DashTime-PatAge);
            lastTap=-10;taps=0;patFrom=null;
        }
        void RememberActor(DrawingGroup image,PuppetPose pose,double x,double y,double scale){
#if PORTABLE
            actorMask?.Dispose();
            actorImage?.Dispose();
#endif
            actorImage=image;actorMask=null;visiblePose=pose;actorX=x;actorY=y;actorScale=scale;
        }
        internal bool CanGrab(Point stage){
            if(Island || CurlGrip(stage))return true;
            if(HiddenPet)return false;
            Point local;
            return ActorPoint(stage,out local);
        }
        internal bool PetHit(Point raw){
            if(Island || (PanelOpen && Side.Contains(raw)))return true;
            if(!Stage.Contains(raw))return false;
            Point point=StagePoint(raw);
            if(!EdgeSheltered && MenuButton.Contains(point))return true;
            return CanGrab(point);
        }
        bool ActorPoint(Point p,out Point local){
            local=new Point();
            if(actorImage==null)return false;
            if(MirroredPet)p.X=2*PetAxis-p.X;
            local=new Point((p.X-actorX)/actorScale,(p.Y-actorY)/actorScale);
            // Query the last rendered silhouette, excluding shadow, bubbles,
            // music notes, rewards and gaps in the hair. Do not re-pose it.
            if(!actorImage.Bounds.Contains(local))return false;
            if(actorMask==null){
                actorMask=new DrawingVisual();
                using(var ctx=actorMask.RenderOpen())ctx.DrawDrawing(actorImage);
            }
            if(VisualTreeHelper.HitTest(actorMask,local)!=null)return true;
            if(!Island)return false;
            bool near=false;
            double radius=4/(actorScale*Scale*.01);
            VisualTreeHelper.HitTest(actorMask,null,delegate(HitTestResult result){
                near=true;return HitTestResultBehavior.Stop;
            },new GeometryHitTestParameters(new EllipseGeometry(local,radius,radius)));
            return near;
        }
        public void Tap(Point p){
            if(Travelling || PanelOpen || Waking || ClosingBook)return;
            if(AtLake || InCabin && SternOnly)p=Unmirror(p);
            Point local;
            if(!ActorPoint(p,out local))return;
            if(ChairActive){if(chairDown)ChangeSeat();return;}
            if(Napping || Reading){Wake();return;}
            if(PatAge<.065 || PatLive && taps>=3)return;
            if(AtLake){
                if(cast!=Cast.Ready && (cast!=Cast.Wait || elapsed<1.7))return;
                if(Nodding){
                    // Advance to the startled recoil without touching the fishing clock.
                    if(Now-thoughtStart<3.24)Sound(Cue.Wake);
                    thoughtStart=Math.Min(thoughtStart,Now-3.24);
                    return;
                }
                if(Dreaming)ResetThought();
            }
            // Test against the animated chin, including a nod or a turned head.
            // The hit mask has already rejected transparent areas and props.
            bool head=local.Y<MouthJoint(visiblePose).Y+7.4;
            taps=PatAge<1.48 && deckTap==AtLake && headTap==head?Math.Min(3,taps+1):1;
            deckTap=AtLake;headTap=head;lastTap=Now;
            patFrom=visiblePose;patBusy=InMotion;
            Sound(taps>=3?(head?Cue.Dash:Cue.Huff):(head?Cue.Shy:Cue.Laugh),taps);
            patSide=local.X<visiblePose.Head.X?-1:1;
            if(Darting){
                if(AtLake){
                    patSide=1; // Retreat inboard, even on a mirrored deck.
                    retreatWindow=TimeToBiteMotion;
                }
                else{
                    if(MusicRoom)patSide=1;
                    else if(Math.Abs(visiblePose.X)>12)patSide=Math.Sign(visiblePose.X);
                    if(motion==Motion.Play)since+=DashTime;
                }
            }
            if(!AtLake && !InMotion)nextIdle=Math.Max(nextIdle,Now+PatLength+6);
            if(MotionStarted!=null)MotionStarted();
            Invalidate();
        }
        void DrawTouch(bool deck){
            if(deck!=deckTap || !(deck?DeckTouch:HomeTouch))return;
            var pose=visiblePose;
            var skull=Skull(pose);
            double t=PatAge;
            if(deck)g.PushOpacity(DeckPatWeight);
            At(actorX+skull.X*actorScale,actorY+skull.Y*actorScale,actorScale);
            if(taps>=3 && !headTap){
                double steam=Gate(t,.18,.42,1.84,2.28);
                if(steam>.001){
                    At(36,-22-2*Beat(t,.57,.74,1.23),steam*(1+.08*Math.Sin(9*t)),14);
                    const string knot="M-2,-8 Q-2,-2 -8,-2 M2,-8 Q2,-2 8,-2 M2,8 Q2,2 8,2 M-2,8 Q-2,2 -8,2";
                    Shape(knot,"FFF2DA",4.9);Shape(knot,"CB594C",2.65);g.Pop();
                }
            }else if(headTap && taps<3){
                for(int i=0;i<(taps==2?2:1);i++){
                    double u=(t-i*.19)/1.21;
                    if(u<=0 || u>=1)continue;
                    double k=Gate(u,0,.23,.58,1);
                    double x=patSide*(36+i*10+3*Math.Sin(u*4));
                    double y=-15-32*u+8*i;
                    g.PushOpacity(Math.Min(1,k*2));
                    Heart(x,y,(i==0?8:5)*k,"F9869C");
                    g.Pop();
                }
            }else if(!headTap){
                // Alternating little laugh lines, anchored to the cheeks.
                for(int s=-1;s<=1;s+=2){
                    double breath=Gate(t,.14,.36,1.21,1.64)*(.67+.29*Math.Sin(t*15+s*.6));
                    if(breath<.001)continue;
                    Pin(s*43,9+3*Math.Cos(t*12),s*breath,breath);
                    const string tick="M1,-2 L6,-7 M4,3 L11,2";
                    Shape(tick,HairInk,4.1);Shape(tick,"FFE7A7",2.25);g.Pop();
                }
            }
            g.Pop();
            if(deck)g.Pop();
        }
    }
#if !PORTABLE
    partial class Widget {
        void InstallPetHitTest(){
            SourceInitialized+=(sender,args)=>{
                var source=PresentationSource.FromVisual(this) as HwndSource;
                if(source!=null)source.AddHook(PetWindowHit);
            };
        }
        IntPtr PetWindowHit(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam,ref bool handled){
            const int hitTest=0x84,passThrough=-1;
            if(msg!=hitTest || face.Island || !IsLoaded || IsMouseCaptured)return IntPtr.Zero;
            long xy=lParam.ToInt64();
            var screen=new Point((short)(xy&65535),(short)((xy>>16)&65535));
            if(face.PetHit(face.PointFromScreen(screen)))return IntPtr.Zero;
            handled=true;
            return new IntPtr(passThrough);
        }
    }
#endif
}
