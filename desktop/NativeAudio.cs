using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Pulse {
    internal sealed partial class HarborAudio {
        // The mixer, cue envelopes and clock are identical to the Windows
        // build. Only the final 16-bit stereo buffer changes destination.
        bool NextBlock(HarborMix engine,short[] block){
            bool bg,fx;
            lock(pending){
                bg=music;fx=effects;
                while(pending.Count>0){
                    var item=pending.Dequeue();
                    if(fx)engine.Play(item.Key,item.Value);
                }
            }
            if(stopping || (!bg && engine.Quiet))return false;
            engine.Render(block,Frames,bg,fx);return true;
        }
        void StreamUnix(HarborMix engine){
            if(OperatingSystem.IsMacOS())PlayMac(engine);
            else PlayLinux(engine);
        }

        const string PulseSimple="libpulse-simple.so.0";
        [StructLayout(LayoutKind.Sequential)]
        struct Spec {internal int format;internal uint rate;internal byte channels;}
        [StructLayout(LayoutKind.Sequential)]
        struct BufferAttr {internal uint maxLength,target,prebuffer,minRequest,fragment;}
        [DllImport(PulseSimple)]static extern IntPtr pa_simple_new(IntPtr server,string name,int direction,IntPtr device,
            string stream,ref Spec spec,IntPtr channelMap,ref BufferAttr attr,out int error);
        [DllImport(PulseSimple)]static extern int pa_simple_write(IntPtr context,[In]short[] data,nuint bytes,out int error);
        [DllImport(PulseSimple)]static extern int pa_simple_drain(IntPtr context,out int error);
        [DllImport(PulseSimple)]static extern void pa_simple_free(IntPtr context);
        void PlayLinux(HarborMix engine){
            var spec=new Spec{format=3,rate=HarborMix.Hz,channels=2}; // PA_SAMPLE_S16LE
            var attr=new BufferAttr{maxLength=uint.MaxValue,target=Frames*4*3,prebuffer=uint.MaxValue,minRequest=Frames*4,fragment=uint.MaxValue};
            var output=pa_simple_new(IntPtr.Zero,"DaFeiYu",1,IntPtr.Zero,"Harbor",ref spec,IntPtr.Zero,ref attr,out int error);
            if(output==IntPtr.Zero)throw new IOException("PulseAudio "+error);
            try{
                var pcm=new short[Frames*2];
                while(NextBlock(engine,pcm)){
                    if(pa_simple_write(output,pcm,Frames*4,out error)<0)throw new IOException("PulseAudio write "+error);
                }
                if(!stopping)pa_simple_drain(output,out _);
            }finally{pa_simple_free(output);}
        }

        const string AudioToolbox="/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";
        [StructLayout(LayoutKind.Sequential)]
        struct StreamFormat {
            public double rate;
            public uint codec,flags,packetBytes,packetFrames,frameBytes,channels,bits,reserved;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct AudioBuffer {public uint capacity;public IntPtr data;public uint bytes;}
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate void OutputCallback(IntPtr state,IntPtr queue,IntPtr buffer);
        [DllImport(AudioToolbox)]static extern int AudioQueueNewOutput(ref StreamFormat description,OutputCallback callback,
            IntPtr state,IntPtr loop,IntPtr mode,uint flags,out IntPtr queue);
        [DllImport(AudioToolbox)]static extern int AudioQueueAllocateBuffer(IntPtr q,uint bytes,out IntPtr buffer);
        [DllImport(AudioToolbox)]static extern int AudioQueueEnqueueBuffer(IntPtr q,IntPtr buffer,uint descriptions,IntPtr packets);
        [DllImport(AudioToolbox)]static extern int AudioQueueStart(IntPtr q,IntPtr time);
        [DllImport(AudioToolbox)]static extern int AudioQueueDispose(IntPtr q,byte immediately);
        void PlayMac(HarborMix engine){
            var desc=new StreamFormat{rate=HarborMix.Hz,codec=0x6c70636d,flags=12,packetBytes=4,packetFrames=1,frameBytes=4,channels=2,bits=16};
            var free=new System.Collections.Concurrent.ConcurrentQueue<IntPtr>();
            using var ready=new AutoResetEvent(false);
            OutputCallback callback=(_,_,buffer)=>{free.Enqueue(buffer);ready.Set();};
            void Verify(int rc){if(rc!=0)throw new IOException("AudioQueue "+rc);}
            Verify(AudioQueueNewOutput(ref desc,callback,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,0,out var queue));
            try{
                var pcm=new short[Frames*2];
                int sizeOffset=Marshal.OffsetOf<AudioBuffer>(nameof(AudioBuffer.bytes)).ToInt32();
                int count=0;
                for(int i=0;i<3;i++){
                    Verify(AudioQueueAllocateBuffer(queue,Frames*4,out var b));free.Enqueue(b);
                }
                while(!stopping){
                    if(!free.TryDequeue(out var buffer)){
                        if(!ready.WaitOne(450))throw new TimeoutException("AudioQueue");
                        continue;
                    }
                    if(!NextBlock(engine,pcm))break;
                    var output=Marshal.PtrToStructure<AudioBuffer>(buffer);
                    Marshal.Copy(pcm,0,output.data,pcm.Length);
                    Marshal.WriteInt32(buffer,sizeOffset,Frames*4);
                    Verify(AudioQueueEnqueueBuffer(queue,buffer,0,IntPtr.Zero));
                    if(++count==2)Verify(AudioQueueStart(queue,IntPtr.Zero));
                }
            }finally{
                AudioQueueDispose(queue,1);GC.KeepAlive(callback);
            }
        }
    }
}
