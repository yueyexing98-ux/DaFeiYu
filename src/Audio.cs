using System;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;

namespace Pulse {
    // A single, shared-mode stereo output. Keep the WPF dispatcher free of
    // device calls. Only the real application attaches a player, so running
    // previews, rendering frames or exercising controls never makes sound.
    internal sealed partial class HarborAudio : IDisposable {
        const int Frames=512,QueueLimit=20;
        readonly AutoResetEvent wake=new AutoResetEvent(false);
        readonly Queue<KeyValuePair<Cue,int>> pending=new Queue<KeyValuePair<Cue,int>>();
        readonly Thread thread;
        volatile bool stopping,music,effects;
        internal HarborAudio(){
            thread=new Thread(Run){Name="Harbor audio",IsBackground=true};
            thread.Start();
        }
        internal void Set(bool bgm,bool fx){
            lock(pending){
                if(stopping || music==bgm && effects==fx)return;
                if(!fx)pending.Clear();
                music=bgm;effects=fx;wake.Set();
            }
        }
        internal void Play(Cue cue,int arg){
            lock(pending){
                if(stopping || !effects)return;
                if(pending.Count>=QueueLimit)pending.Dequeue();
                pending.Enqueue(new KeyValuePair<Cue,int>(cue,arg));wake.Set();
            }
        }
        public void Dispose(){
            lock(pending){
                if(stopping)return;
                stopping=true;pending.Clear();wake.Set();
            }
            if(thread.Join(700))wake.Dispose();
        }
        void Run(){
            try{
              using(var engine=new HarborMix()){
                engine.Prepare();
                while(!stopping){
                    bool idle;
                    lock(pending)idle=!music && pending.Count==0;
                    if(idle){wake.WaitOne();continue;}
                    try{
#if PORTABLE
                        if(!OperatingSystem.IsWindows())StreamUnix(engine);
                        else
#endif
                        Stream(engine);
                    }
                    catch(Exception e){
                        System.Diagnostics.Trace.WriteLine(e);
                        lock(pending)pending.Clear();
                        // Device missing, disabled or unplugged. Drop stale cues.
                        if(!stopping){wake.WaitOne(2500);lock(pending)pending.Clear();}
                    }
                }
              }
            }catch(Exception e){System.Diagnostics.Trace.WriteLine(e);}
        }
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Format {
            public ushort tag,channels;
            public uint rate,bytes;
            public ushort block,bits,extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Header {
            public IntPtr data;
            public int length,used;
            public IntPtr user;
            public int flags,loops;
            public IntPtr next,reserved;
        }
        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr handle,uint id,ref Format format,IntPtr ready,IntPtr instance,int flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr handle,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr handle,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr handle,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr handle);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr handle);
        static void Check(int rc){
            if(rc!=0)throw new InvalidOperationException("Windows audio device "+rc);
        }
        void Stream(HarborMix engine){
            var format=new Format{tag=1,channels=2,rate=HarborMix.Hz,bytes=HarborMix.Hz*4,block=4,bits=16};
            var pcm=new short[2*Frames];
            int size=Marshal.SizeOf(typeof(Header));
            int flags=Marshal.OffsetOf(typeof(Header),"flags").ToInt32();
            var buffers=new IntPtr[3];var busy=new bool[buffers.Length];
            int prepared=0;
            IntPtr handle;
            // CALLBACK_EVENT. Use a separate event for completion so a cue
            // arriving between buffers cannot prematurely recycle a WAVEHDR.
            using(var ready=new AutoResetEvent(false)){
                Check(waveOutOpen(out handle,0xffffffff,ref format,ready.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000));
                try{
                    for(int i=0;i<buffers.Length;i++){
                        var ptr=buffers[i]=Marshal.AllocHGlobal(size+Frames*4);
                        var header=new Header{data=IntPtr.Add(ptr,size),length=Frames*4};
                        Marshal.StructureToPtr(header,ptr,false);
                        Check(waveOutPrepareHeader(handle,ptr,size));prepared++;
                    }
                    int at=0;
                    while(!stopping){
                        var ptr=buffers[at];
                        if(busy[at] && (Marshal.ReadInt32(ptr,flags)&1)==0){
                            if(!ready.WaitOne(450))throw new TimeoutException("Windows audio did not release the buffer");
                            continue;
                        }
                        bool bg,fx;
                        lock(pending){
                            bg=music;fx=effects;
                            while(pending.Count>0){
                                var msg=pending.Dequeue();
                                if(fx)engine.Play(msg.Key,msg.Value);
                            }
                        }
                        if(!bg && engine.Quiet)break;
                        engine.Render(pcm,Frames,bg,fx);
                        Marshal.Copy(pcm,0,IntPtr.Add(ptr,size),pcm.Length);
                        Check(waveOutWrite(handle,ptr,size));
                        busy[at]=true;at=(at+1)%buffers.Length;
                    }
                }finally{
                    waveOutReset(handle);
                    for(int i=0;i<prepared;i++)waveOutUnprepareHeader(handle,buffers[i],size);
                    waveOutClose(handle);
                    foreach(var b in buffers)if(b!=IntPtr.Zero)Marshal.FreeHGlobal(b);
                }
            }
        }
    }
}
