using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        // Switch the clock/ledger once at the click. Only the scenery fades.
        // The live rig is drawn exactly once and remains the hit-test source.
        const double ShiftDuration=.58;
        double shiftStart=-10,shiftLength,shiftFrom,worldAmount=1;
        bool shiftDeck,shiftStern,shiftToPet,shiftMini,petMirror;
        PuppetPose shiftPose;
        DrawingGroup oldGear,oldTools;
        double shiftStand;
        bool paintShift;
        internal bool Switching {
            get{return shiftPose!=null && Now-shiftStart<shiftLength && !Travelling &&
                !Carried && !EdgeSheltered && (!Island || CompactStage) && Island!=shiftToPet;}
        }
        double WorldAt(double time){
            double u=Ease((time-shiftStart)/shiftLength);
            return shiftFrom+((shiftToPet?0:1)-shiftFrom)*u;
        }
        double RodVisibility {get{return paintShift?Ramp(worldAmount,.80,.99):1;}}
        double PetAxis {get{return Mini?87:163;}}
        bool MirroredPet {get{return !Island && petMirror;}}
        internal void RestorePetFacing(bool deck){petMirror=FishLeft && (deck || SternOnly);}
        void FreeShift(){
#if PORTABLE
            oldGear?.Dispose();oldTools?.Dispose();
#endif
            oldGear=oldTools=null;shiftPose=null;
        }
        internal void PrepareSwitch(bool deck){
            bool reverse=Switching && shiftDeck==deck;
            double start=reverse?WorldAt(Now):(Island?1:0);
            FreeShift();
            shiftFrom=start;shiftDeck=deck;shiftStern=!deck && SternOnly;
            shiftStand=!deck && ViewTier==4 && CabinIndex==1?92:0;
            shiftMini=Mini;shiftToPet=Island;
            if(Island){
                RestorePetFacing(deck);
                if(deck){
                    oldGear=Cel(()=>DrawLakeLayers(true));
                    oldTools=Cel(()=>DrawFishingClock());
                }
            }
            shiftPose=visiblePose!=null?visiblePose.Copy():EvaluatePose();
            shiftLength=ShiftDuration*Math.Max(.32,shiftToPet?start:1-start);
        }
        internal void BeginSwitch(){
            shiftStart=Now;
            if(AtLake)DelayCast(shiftLength);
            WakeUI();
            if(MotionStarted!=null)MotionStarted();
        }
        void LakeBackdrop(){
            if(paintShift)g.PushOpacity(worldAmount);
            g.PushTransform(new TranslateTransform(-DeckOffset,0));Hull();g.Pop();
            RiceBucket(0);
            if(paintShift)g.Pop();
        }
        void LakeForeground(bool success){
            if(paintShift)g.PushOpacity(worldAmount);
            DrawCreel(0,success);AutomaticRods(0);
            if(paintShift)g.Pop();
        }
        void DrawAngler(PuppetPose held){
            if(!paintShift){DrawRig(held,AnglerX,FootY,1,true);return;}
            var p=shiftToPet?EvaluatePose():shiftPose.Copy();
            double k=Ramp(worldAmount,.06,.81);
            if(held.RodHold>0)BlendRod(p,held,k);
            else p.Blend(held,1-k);
            // The soles lift just enough to cover the 17-unit displacement.
            DrawSwitchPose(p,163+(AnglerX-163)*worldAmount,true);
        }
        void DrawSwitchPose(PuppetPose p,double x,bool deck){
            double arch=Math.Sin(Math.PI*worldAmount);
            double small=shiftMini&&!shiftToPet?1-worldAmount:0;
            double scale=1-(1-120/SpriteSize)*small;
            double fromX=(deck || shiftStern) && FishLeft?RoomWidth-(RoomWidth-SmallW+87):RoomWidth-SmallW+87;
            x+=(fromX-x)*small;
            double y=FootY+(131-FootY)*small;
            if(deck || shiftStand!=0){
                y-=(deck?5.6:9)*arch;
                p.Tuft+=3.4*arch;p.TailBend+=.18*arch;
            }
            DrawRig(p,x,y,scale,true);
        }
        void SwitchWater(double age){
            // Short pairs of broken, cel-shaded ripples at the contact point.
            // Bubbles drift to either side, keeping the face and text clear.
            double pulse=Pulse(age);
            if(pulse<.001)return;
            double x=163+(shiftDeck?(FishLeft?17:-17):shiftStand)*worldAmount;
            At(x,FootY+1);
            g.PushOpacity(.84*pulse);
            for(int i=0;i<2;i++){
                double r=26+age*49-i*13;
                double a=i*.27+age*.39;
                WakeArc(0,0,r,.09+a,2.3,3.2-i,"AD529BAE");
                WakeArc(0,-.72,r,.13+a,2.06,1.65,"F4E5FFFA");
                WakeArc(0,0,r,3.31+a,2.17,1.8,"DDA3E2E6");
            }
            g.Pop();
            for(int i=0;i<10;i++){
                int sign=(i%2==0)?1:-1;
                double u=(age-.033*(i%5))/.84;
                if(u<=0 || u>=1)continue;
                double dx=sign*(35+7*(i%4)+u*(17+i%3*8)+3*Math.Sin(u*5+i));
                double dy=-6-(45+(i*43)%96)*u;
                double r=(1.8+(i*7)%4)*Pulse(u);
                Dot(dx,dy,r,"AE5BA1BB");Dot(dx,dy-.42,r*.84,"C3BEF2F3");
                Dot(dx-r*.27,dy-r*.43,r*.34,"F7FFFF");
                if(i==3 || i==6)Star(dx+sign*5,dy-8,4.3*Pulse(u));
            }
            g.Pop();
        }
        void DrawSwitch(){
            double now=Now,age=ClothClamp((now-shiftStart)/shiftLength);
            worldAmount=WorldAt(now);paintShift=true;
            bool seaView=shiftDeck || shiftStern;
            bool flip=seaView && FishLeft;
            bool tiny=Mini && !Island;
            try{
                if(tiny){
                    double z=120/SpriteSize;
                    At(87-163*z,131-FootY*z,z);
                }
                if(flip)g.PushTransform(new ScaleTransform(-1,1,163,0));
                if(seaView)PushBoatMotion(worldAmount);
                if(shiftDeck){
                    if(!shiftToPet)DrawLake();
                    else {
                        LakeBackdrop();DrawAngler(shiftPose);
                        g.PushOpacity(RodVisibility);g.DrawDrawing(oldGear);g.Pop();
                        LakeForeground(false);
                    }
                }else{
                    g.PushOpacity(worldAmount);
                    if(shiftStern){
                        g.PushTransform(new TranslateTransform(163-ThresholdX+SternShift,0));
                        Hull();RiceBucket(DeckOffset);g.Pop();
                    }else PaintInterior(RoomCamera(CabinIndex));
                    g.Pop();
                    var p=EvaluatePose();
                    DrawSwitchPose(p,163+shiftStand*worldAmount,false);
                    DrawTouch(false);
                }
                if(seaView)g.Pop();
                if(flip)g.Pop();
                SwitchWater(age);
                if(tiny)g.Pop();
                g.PushOpacity(Ramp(worldAmount,shiftToPet?.80:.57,1));
                if(shiftDeck){
                    if(shiftToPet)g.DrawDrawing(oldTools);
                    else DrawFishingClock();
                }
                if(!ToolsOpen){
                    SceneShortcut(shiftDeck);
                    if(!shiftDeck)RoomArrows();
                }
                g.Pop();
            }finally{paintShift=false;}
        }
    }
}
