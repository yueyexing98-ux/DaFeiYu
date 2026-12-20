using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using Pulse;

static class AudioProof {
    static void Must(bool ok,string what){if(!ok)throw new Exception(what);}
    static void Save(string path,int frames,Action<HarborMix,int> schedule,bool music){
        var mix=new HarborMix();mix.Prepare();
        short[] pcm=new short[640];double peak=0,power=0;int max=0;
        using(var w=new BinaryWriter(File.Create(path))){
            w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(frames*4+36);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(HarborMix.Hz);w.Write(HarborMix.Hz*4);
            w.Write((short)4);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(frames*4);
            for(int t=0;t<frames;t+=320){
                int count=Math.Min(frames-t,320);
                schedule(mix,t/320);mix.Render(pcm,count,music,true);max=Math.Max(max,mix.Voices);
                for(int i=0;i<count*2;i++){
                    w.Write(pcm[i]);double v=pcm[i]/32768.0;peak=Math.Max(peak,Math.Abs(v));power+=v*v;
                }
            }
        }
        double rms=Math.Sqrt(power/(2*frames));
        Console.WriteLine("{0}   {1:F1}s   peak {2:F2} dBFS   RMS {3:F2} dBFS   voices {4}",path,(double)frames/HarborMix.Hz,20*Math.Log10(peak),20*Math.Log10(rms),max);
        Must(rms>.002 && peak<.55 && max<42,"mix range");
        if(music)Must(mix.Position==frames%HarborMix.Cycle,"loop timing");
        mix.Dispose();
    }
    static void Demo(HarborMix m,int t){
        switch(t){
            case 123:m.Play(Cue.Cast);break;
            case 201:m.Play(Cue.Plip);break;
            case 412:m.Play(Cue.Tug);break;
            case 461:m.Play(Cue.Tug,1);break;
            case 548:m.Play(Cue.Reel);break;
            case 633:m.Play(Cue.Catch,3);break;
            case 844:m.Play(Cue.Land);break;
            case 1021:m.Play(Cue.Shy,1);break;
            case 1218:m.Play(Cue.Laugh);break;
            case 1412:m.Play(Cue.Pick);break;
            case 1502:m.Play(Cue.Eat);break;
            case 1571:m.Play(Cue.Eat,1);break;
            case 1840:m.Play(Cue.Door);break;
            case 1913:m.Play(Cue.Step);break;
            case 1953:m.Play(Cue.Step,1);break;
            case 2092:m.Play(Cue.Lamp);break;
            case 2210:m.Play(Cue.Piano,62);break;
            case 2250:m.Play(Cue.Piano,66);break;
            case 2290:m.Play(Cue.Piano,69);break;
            case 2360:m.Play(Cue.Piano,76);break;
            case 2480:m.Play(Cue.Piano,74);break;
        }
    }
    internal static void Run(string dir){
        Directory.CreateDirectory(dir);
        var sw=Stopwatch.StartNew();
        var a=new HarborMix();a.Prepare();Console.WriteLine("Warm bank {0} ms",sw.ElapsedMilliseconds);
        var block=new short[2*512];
        foreach(Cue id in Enum.GetValues(typeof(Cue))){
            a.Play(id,1);
            double power=0;
            for(int i=0;i<255;i++){
                a.Render(block,512,false,true);
                foreach(int v in block)power+=(double)v*v;
            }
            Must(power>1200000 && a.Quiet && a.Position==0,"cue "+id);
        }
        for(int i=0;i<90;i++)a.Render(block,512,true,true);
        for(int i=0;i<80;i++)a.Render(block,512,false,true);
        int pos=a.Position;Must(a.Quiet && pos>0,"fade on pet");
        for(int i=0;i<9;i++){
            a.Render(block,512,false,true);
            foreach(int v in block)Must(v==0,"no music in pet");
        }
        Must(a.Position==pos,"holds place");
        a.Play(Cue.Piano,77);a.Render(block,512,false,true);
        for(int i=0;i<70;i++)a.Render(block,512,false,false);
        foreach(int v in block)Must(v==0,"mute");
        a.Render(block,512,true,true);Must(a.Position==pos+512,"resume");
        a.Dispose();
        var stress=new HarborMix();stress.Prepare();
        for(int i=0;i<150;i++){stress.Play(Cue.Piano,43+i%47);stress.Render(block,512,true,true);}
        Must(stress.Voices<=48,"voice cap");
        stress.Dispose();
        Console.WriteLine("All cues, mute, resume and key clusters OK. Elapsed {0}ms",sw.ElapsedMilliseconds);
        sw.Restart();
        Save(Path.Combine(dir,"after-sail.wav"),HarborMix.Cycle+3*HarborMix.Hz,(m,t)=>{},true);
        Console.WriteLine("Render time incl warm bank and writing {0}ms",sw.ElapsedMilliseconds);
        Save(Path.Combine(dir,"listening.wav"),HarborMix.Hz*28,Demo,true);
        Save(Path.Combine(dir,"effects.wav"),HarborMix.Hz*28,Demo,false);
    }
}
