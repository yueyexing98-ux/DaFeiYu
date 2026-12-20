using System;

namespace Pulse {
    partial class Face {
        internal bool MusicOn=true,EffectsOn=true;
        internal Action<Cue,int> SoundOutput;
        internal bool PlayMusic {get{return Island && MusicOn;}}
        internal void Sound(Cue id,int value=0){
            if(EffectsOn && SoundOutput!=null)SoundOutput(id,value);
        }
        internal bool SetSound(string key){
            if(key=="music" && Island)MusicOn=!MusicOn;
            else if(key=="effects"){EffectsOn=!EffectsOn;Sound(Cue.Lamp,1);}
            else return false;
            PanelDirty=true;WakeUI();return true;
        }

        // Cross a time marker once, independently of the number of repaints.
        // A long sleep, restored save or hidden window must not play a backlog.
        double soundFrame=double.NaN;
        void Mark(double t,double prev,double at,Cue cue,int value=0){
            if(t>=at && t-prev<at)Sound(cue,value);
        }
        void Footsteps(double t,double dt,double start,double span,int count){
            int index=(int)Math.Floor((t-start)/span*count);
            if(index<1 || index>count)return;
            Mark(t,dt,start+index*span/count,Cue.Step,index);
        }
        void SoundFrame(){
            double now=Now,dt=now-soundFrame;soundFrame=now;
            if(SoundOutput==null || !EffectsOn || !(dt>0 && dt<.20))return;
            if(ChairActive){if(chairDown)Mark(now-sitStart,dt,.62,Cue.Sit);return;}
            if(Crossing){Footsteps(RouteTime(passageStart),dt,.24,RoomWalk-.49,10);return;}
            if(Entering || Returning){
                double t=RouteTime(Entering?doorway:returnStart);
                Footsteps(t,dt,SternOnly?.34:Entering?.345:1.51,LateralTime,SternOnly?SternSteps(SternDistance):DeckSteps);
                if(!SternOnly)Mark(t,dt,Entering?1.82:1.13,Cue.Door);
                return;
            }
            if(Island && !InCabin){
                if(BowlRaised && HasFood && !sea.Damaged)Mark(now-bucketDown,dt,BowlHold,Cue.Pick);
                if(cast==Cast.Wait){
                    Mark(elapsed,dt,CastRelease,Cue.Cast);Mark(elapsed,dt,CastSplash,Cue.Plip);
                }else if(cast==Cast.Bite){
                    double tug=BiteLead-(book.Next-FishingUtc)/(double)TimeSpan.TicksPerSecond;
                    Mark(tug,dt,.13,Cue.Tug);Mark(tug,dt,.62,Cue.Tug,1);
                }else if(cast==Cast.Won && landed>=0){
                    Mark(elapsed,dt,.028,Cue.Reel);
                    Mark(elapsed,dt,.85,Cue.Catch,Fishery.Rank[landed]);
                    if(LandingInStock)Mark(elapsed,dt,DropEnd-.05,Cue.Land);
                }
                if(cast!=Cast.Eating)return;
            }
            if(Island && !InCabin && cast==Cast.Eating){
                double meal=elapsed;
                Mark(meal,dt,.68,Cue.Eat);Mark(meal,dt,1.35,Cue.Eat,1);
                return;
            }
            if(motion!=Motion.Play || HomeTouch || Carried || EdgeSheltered)return;
            double age=GestureAge;
            switch(act){
                case "dictionary":
                    Mark(age,dt,1.01,Cue.Page);
                    foreach(double at in pageTurns)Mark(age,dt,at+.11,Cue.Page);
                    Mark(age,dt,24.75,Cue.Page);
                    break;
                case "hum":
                    Mark(age,dt,.89,Cue.Hum);Mark(age,dt,2.60,Cue.Hum,1);
                    Mark(age,dt,4.43,Cue.Hum,2);Mark(age,dt,6.32,Cue.Hum,3);
                    break;
                case "walk":
                    double k=Whale.Duration("walk")/3.22;
                    for(int i=1;i<OutSteps.Length;i++){
                        Mark(age,dt,OutSteps[i]*k,Cue.Step,i);
                        Mark(age,dt,HomeSteps[i]*k,Cue.Step,i);
                    }
                    break;
                case "stretch": Mark(age,dt,.59,Cue.Stretch);break;
            }
        }
    }
    partial class Widget {
        HarborAudio audio;
        internal void EnableAudio(){
            audio=new HarborAudio();
            face.SoundOutput=audio.Play;
            SyncAudio();
        }
        void SyncAudio(){
            if(audio!=null)audio.Set(IsVisible && face.PlayMusic,IsVisible && face.EffectsOn);
        }
    }
}
