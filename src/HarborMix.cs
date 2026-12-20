using System;
using System.Collections.Generic;
using System.IO;
using NVorbis;

namespace Pulse {
    internal enum Cue { Piano, Lamp, Shutter, Sit, Rise, Page, Step, Door, Hum, Stretch, Wake,
        Shy, Laugh, Huff, Dash, Lift, Settle, Pick, Eat, Cast, Plip, Tug, Reel, Catch, Land, Sale }

    // The audio worker streams the stereo performances in small blocks.
    // Only short mono recordings are kept in the effects bank.
    internal sealed class HarborMix : IDisposable {
        internal const int Hz=32000;
        internal static int Cycle {get;private set;}
        internal int Position {get;private set;}
        internal int Voices {get{return count;}}
        internal bool Quiet {get{return count==0 && bg==0;}}
        readonly Dictionary<string,float[]> bank=new Dictionary<string,float[]>();
        readonly float[] buffer=new float[4096];
        readonly Random random=new Random();
        VorbisReader song;
        int read,available,duckHold,count,stepIndex,pageIndex;
        double bg,fx,duck=1;
        struct Voice {
            internal float[] sample;
            internal double pos,speed,left,right;
            internal int delay,hold,release;
        }
        readonly Voice[] playing=new Voice[48];
        static readonly string[] steps={"footstep00","footstep01","footstep04","footstep05"};
        static readonly string[] pages={"bookFlip1","bookFlip2","bookFlip3"};
        static readonly int[] melody={66,69,64,66,69,71,66,62};

        internal void Prepare(){
            if(song!=null)return;
            var assembly=typeof(HarborMix).Assembly;
            foreach(string file in assembly.GetManifestResourceNames()){
                if(!file.StartsWith("foley.") || !file.EndsWith(".wav"))continue;
                // prepare-audio.py writes canonical 16-bit mono PCM WAVs.
                using(var stream=assembly.GetManifestResourceStream(file))
                using(var r=new BinaryReader(stream)){
                    stream.Position=20;
                    if(r.ReadInt16()!=1 || r.ReadInt16()!=1 || r.ReadInt32()!=Hz)
                        throw new InvalidDataException(file);
                    stream.Position=34;
                    if(r.ReadInt16()!=16 || r.ReadInt32()!=0x61746164)throw new InvalidDataException(file);
                    int length=r.ReadInt32();
                    if(length!=stream.Length-44 || length%2!=0)throw new InvalidDataException(file);
                    var samples=new float[length/2+1];
                    for(int i=0;i<samples.Length-1;i++)samples[i]=r.ReadInt16()/32768f;
                    bank[file.Substring(6,file.Length-10)]=samples;
                }
            }
            song=new VorbisReader(assembly.GetManifestResourceStream("harbor.ogg"),true);
            if(song.Channels!=2 || song.SampleRate!=Hz)throw new InvalidDataException("harbor.ogg");
            Cycle=checked((int)song.TotalSamples);
        }
        public void Dispose(){if(song!=null)song.Dispose();song=null;}
        void Refill(){
            read=0;
            available=song.ReadSamples(buffer,0,buffer.Length);
            if(available>0)return;
            song.SamplePosition=0;
            available=song.ReadSamples(buffer,0,buffer.Length);
            if(available==0)throw new InvalidDataException("Empty score");
        }
        void Fx(string name,double volume,double speed=1,double delay=0,double pan=0,double hold=4,double tail=.09){
            if(count==playing.Length){
                int oldest=0;
                for(int i=1;i<count;i++)if(playing[i].hold<playing[oldest].hold)oldest=i;
                playing[oldest]=playing[--count];
            }
            playing[count++]=new Voice{
                sample=bank[name],speed=speed,delay=(int)(Hz*delay),
                left=volume*Math.Sqrt(1-pan),right=volume*Math.Sqrt(1+pan),
                hold=(int)(Hz*hold),release=(int)(Hz*tail)
            };
        }
        void Key(int note,double volume,double delay=0,double hold=1.9){
            note=Math.Max(48,Math.Min(96,note));
            int root=(note+3)/6*6;
            Fx("key"+root,volume,Math.Pow(2,(note-root)/12.0),delay,(note-72)*.011,hold,.38);
        }
        internal void Play(Cue cue,int n=0){
            double speed=.96+.08*random.NextDouble();
            switch(cue){
                case Cue.Piano:
                    duckHold=(int)(Hz*1.57);Key(n,.245);break;
                case Cue.Lamp: Fx(n==0?"switch_01":"switch_02",.096);break;
                case Cue.Shutter: Fx("wooden_02",.07);Fx("cloth1",.06,.85);Fx("switch_01",.068,.87,.64);break;
                case Cue.Sit: Fx("cloth2",.09);Fx("dropLeather",.065,.83,.11);break;
                case Cue.Rise: Fx("cloth3",.077);break;
                case Cue.Page:
                    pageIndex=(pageIndex+1+random.Next(2))%pages.Length;
                    Fx(pages[pageIndex],.088,speed);break;
                case Cue.Step:
                    stepIndex=(stepIndex+1+random.Next(3))%steps.Length;
                    Fx(steps[stepIndex],.048,speed,0,n%2==0?-.16:.16);break;
                case Cue.Door: Fx("doorOpen_1",.074,speed);Fx("doorClose_2",.055,.92,.75);break;
                case Cue.Hum:
                    duckHold=(int)(Hz*1.42);
                    Key(melody[(n&3)*2],.094,0,.44);Key(melody[(n&3)*2+1],.082,.44,.68);break;
                case Cue.Stretch: Fx("cloth1",.066,.76);break;
                case Cue.Wake: Fx("cloth4",.079);Fx("bell_01",.054,1.15,.07);break;
                case Cue.Shy: Fx("cloth3",.056,speed);Key(n==2?76:74,.071,.10,.36);break;
                case Cue.Laugh: Key(74,.076,0,.17);Key(78,.068,.16,.23);Fx("cloth2",.05);break;
                case Cue.Huff: Fx("cloth1",.093,.95);Fx("footstep01",.093,.86,.23);break;
                case Cue.Dash: Fx("cloth4",.086,1.24);Fx("footstep04",.061,1.1,.12);break;
                case Cue.Lift: Fx("cloth1",.095,1.18);Fx("beltHandle1",.05,.91,.05);break;
                case Cue.Settle: Fx("dropLeather",.087);break;
                case Cue.Pick: Fx("dishes_04",.08,speed);break;
                case Cue.Eat: Fx(n==0?"handleSmallLeather":"cloth4",.063,1.32);Fx("plop_01",.05,speed,.10);break;
                case Cue.Cast: Fx("cloth2",.08,1.08*speed,0,.18);Fx("beltHandle1",.04,1.2,.05);break;
                case Cue.Plip: Fx("waterReentry",.096,speed,0,.16);Fx("splash_01",.057,1.12,.04,.17);break;
                case Cue.Tug: Fx(n==0?"plop_02":"water",n==0?.067:.087,speed,0,.19);break;
                case Cue.Reel: Fx("reel",.073,speed);Fx("splash_02",.105,.96,.12,.15);break;
                case Cue.Catch:
                    Fx("splash_01",.107,.86*speed,0,.09);
                    if(n>=3)Fx("bell_01",.068,1.16,.18);
                    break;
                case Cue.Land: Fx("wooden_01",.085,.88*speed);Fx("water",.059,.87,.04);break;
                case Cue.Sale: Fx("handleCoins2",.117,speed);break;
            }
        }
        static double Glide(double v,double target,double rate){
            return v<target?Math.Min(target,v+rate):Math.Max(target,v-rate);
        }
        static short Limit(double v){
            if(v>.32)v=.32+.28*Math.Tanh((v-.32)/.28);
            else if(v<-.32)v=-.32+.28*Math.Tanh((v+.32)/.28);
            return (short)(32767*v);
        }
        internal void Render(short[] pcm,int frames,bool music,bool effects){
            for(int j=0;j<frames;j++){
                bg=Glide(bg,music?1:0,music?1.0/(.78*Hz):1.0/(.18*Hz));
                fx=Glide(fx,effects?1:0,1.0/(.014*Hz));
                if(duckHold>0)duckHold--;
                duck=Glide(duck,effects && duckHold>0?.34:1,1.0/(Hz*(duckHold>0?.047:.39)));
                double left=0,right=0;
                if(bg>0){
                    if(read>=available)Refill();
                    double gain=.158*bg*duck;
                    left=buffer[read++]*gain;right=buffer[read++]*gain;
                    if(++Position==Cycle)Position=0;
                }
                for(int i=count-1;i>=0;i--){
                    int at=(int)playing[i].pos;
                    var samples=playing[i].sample;
                    if((!effects && fx==0) || at+1>=samples.Length || playing[i].hold<=-playing[i].release){
                        playing[i]=playing[--count];continue;
                    }
                    if(playing[i].delay>0){playing[i].delay--;continue;}
                    double level=fx;
                    if(playing[i].hold<0)level*=1+(double)playing[i].hold/playing[i].release;
                    playing[i].hold--;
                    double value=level*(samples[at]+(samples[at+1]-samples[at])*(playing[i].pos-at));
                    playing[i].pos+=playing[i].speed;
                    left+=value*playing[i].left;right+=value*playing[i].right;
                }
                pcm[j*2]=Limit(left);pcm[j*2+1]=Limit(right);
            }
        }
    }
}
