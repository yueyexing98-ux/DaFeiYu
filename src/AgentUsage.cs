using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Pulse {
    // The WPF build carries the decoder assemblies inside the executable.
    // The desktop port uses the runtime's normal dependency resolver.
    internal static class MeterDependencies {
#if !PORTABLE
        static readonly Dictionary<string,Assembly> cache=new Dictionary<string,Assembly>();
        static Assembly Resolve(object sender,ResolveEventArgs args){
            var name=new AssemblyName(args.Name).Name;
            lock(cache){
                Assembly result;
                if(cache.TryGetValue(name,out result))return result;
                using(var stream=typeof(MeterDependencies).Assembly.GetManifestResourceStream("meter."+name+".dll")){
                    if(stream==null)return null;
                    using(var bytes=new MemoryStream()){
                        stream.CopyTo(bytes);
                        result=Assembly.Load(bytes.ToArray());
                    }
                }
                cache[name]=result;
                return result;
            }
        }
        static MeterDependencies(){AppDomain.CurrentDomain.AssemblyResolve+=Resolve;}
#endif
        internal static void Ready(){}
    }

    internal sealed class AgentUsage {
        // This file never contains prompts, responses or a project path.
        internal sealed class Provider {
            public long Since,Total,Last,Before;
            public string Name;
            public Dictionary<string,MeterEvent> Recent=new Dictionary<string,MeterEvent>();
        }
        sealed class Book {
            public int Version=1;
            public long AutomaticSince;
            // UTC millisecond pairs [disabled, resumed). An unpaired start
            // is completed by the next launch, before reading any logs.
            public List<long> DshPauses=new List<long>();
            public Dictionary<string,Provider> Accounts=new Dictionary<string,Provider>();
        }
        sealed class Cursor {
            internal long Offset,Stamp,Size=-1,RetryAt;
            internal int Errors;
            internal readonly HashSet<string> Owners=new HashSet<string>();
        }
        sealed class Count {internal int Files,Errors;}
        readonly Dictionary<string,Count> status=new Dictionary<string,Count>();
        readonly UsageReader codex;
        readonly string path;
        readonly UsageDiscovery discovery;
        readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=128*1024*1024};
        readonly Dictionary<string,Cursor> checkpoints=new Dictionary<string,Cursor>();
        readonly object gate=new object();
        Book book;
        bool dirty,damaged;
        readonly byte[] chunk=new byte[65536];
        byte[] line=new byte[65536];
        internal AgentUsage(string home,string local,string sandbox=null){
            MeterDependencies.Ready();
            codex=new UsageReader(home,local){Excluded=Excluded};
            discovery=new UsageDiscovery(sandbox??AppDomain.CurrentDomain.GetData("Pulse.AgentSandbox") as string);
            path=Path.Combine(local,"sources-v1.json");
        }
        void Load(long now){
            if(book!=null)return;
            try{
                book=File.Exists(path)?json.Deserialize<Book>(File.ReadAllText(path)):new Book();
                if(book==null || book.Version!=1 || book.Accounts==null || book.AutomaticSince<0)throw new InvalidDataException();
                foreach(var pair in book.Accounts.ToArray()){
                    var entry=pair.Value;
                    string label;
                    if(entry==null || entry.Recent==null || entry.Since<0 || entry.Total<0 || entry.Last<0 ||
                        UsageDiscovery.Identity(entry.Name??pair.Key,out label)!=pair.Key ||
                        entry.Recent.Values.Any(v=>v==null || v.At<=0 || v.At>253402300799999L || v.Read<0 ||
                            v.Input<0 || v.Output<0 || v.Unclassified<0 || v.Total<=0) ||
                        entry.Recent.Values.Sum(v=>v.Total)>entry.Total)throw new InvalidDataException();
                    entry.Name=label;
                    // Retire unused default slots from v14. A source already
                    // paused by its owner retains its balance and pause.
                    if(entry.Total==0 && entry.Since==0)book.Accounts.Remove(pair.Key);
                }
                if(book.AutomaticSince==0){book.AutomaticSince=now;dirty=true;}
                var spans=book.DshPauses;
                if(spans==null)throw new InvalidDataException();
                for(int i=0;i<spans.Count;i++)
                    if(spans[i]<0 || spans[i]>253402300799999L || i>0 && spans[i]<=spans[i-1])
                        throw new InvalidDataException();
                if(spans.Count%2!=0){
                    if(now>spans.Last())spans.Add(now);
                    else spans.RemoveAt(spans.Count-1);
                    dirty=true;
                }
            }catch(Exception){
                book=new Book{AutomaticSince=now};damaged=true;
            }
        }
        bool Excluded(long ms){
            var spans=book.DshPauses;
            if(spans.Count==0 || ms<spans[0])return false;
            int pos=spans.BinarySearch(ms);
            return ((pos<0?~pos:pos+1)&1)!=0;
        }
        internal bool PauseForDsh(DateTime now){
            lock(gate){
                long ms=new DateTimeOffset(now).ToUnixTimeMilliseconds();
                Load(ms);
                if(damaged)return false;
                var spans=book.DshPauses;
                if(spans.Count%2==0){
                    if(spans.Count>0 && ms<=spans.Last())spans.RemoveAt(spans.Count-1);
                    else spans.Add(ms);
                    dirty=true;
                }
                return Save();
            }
        }
        bool Save(){
            if(damaged)return false;
            if(!dirty)return true;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path+".new",json.Serialize(book));
                if(File.Exists(path))File.Replace(path+".new",path,path+".bak");
                else File.Move(path+".new",path);
                dirty=false;return true;
            }catch(Exception){return false;}
        }
        internal bool SetEnabled(string id,bool enabled,DateTime now){
            lock(gate){
                long time=new DateTimeOffset(now).ToUnixTimeMilliseconds();
                Load(time);
                Provider source;
                if(damaged || id==null || !book.Accounts.TryGetValue(id,out source))return false;
                if((source.Since>0)==enabled)return true;
                // Drain complete events up to the click, including the fraction
                // of a second since the last visible refresh.
                if(!enabled)ReadEvents(time);
                long old=source.Since;
                source.Since=enabled?time:0;
                dirty=true;
                if(!Save()){source.Since=old;return false;}
                if(enabled)checkpoints.Clear();
                return true;
            }
        }

        void Accept(string agent,string label,string id,MeterEvent ev,long now,Cursor pos){
            Provider account;
            bool known=book.Accounts.TryGetValue(agent,out account);
            long since=known?account.Since:book.AutomaticSince;
            if(since==0 || ev.At<since || known && ev.At<account.Before || Excluded(ev.At))return;
            if(ev.At>now){
                if(pos.RetryAt==0 || ev.At<pos.RetryAt)pos.RetryAt=ev.At;
                return;
            }
            if(!known){
                account=new Provider{Since=since,Name=label};
                book.Accounts.Add(agent,account);
            }
            pos.Owners.Add(agent);
            MeterEvent previous;
            long old=account.Recent.TryGetValue(id,out previous)?previous.Total:0;
            if(ev.Total<=old)return;
            if(previous!=null)ev.At=previous.At;
            account.Total=checked(account.Total+(ev.Total-old));
            account.Recent[id]=ev;account.Last=Math.Max(account.Last,ev.At);
            dirty=true;
        }
        void Decode(UsageFile file,int bytes,Cursor pos,SourceLog.Receive emit){
            if(bytes<=1)return;
            if(bytes>16*1024*1024){pos.Errors++;return;}
            try{SourceLog.Decode(line,bytes,file,emit);}
            catch(Exception e){
                if(!SourceLog.IsRecordError(e))throw;
                pos.Errors++;
            }
        }
        void Scan(UsageFile log,long now,Cursor pos){
            var file=log.File;
            bool document=file.Extension.Equals(".json",StringComparison.OrdinalIgnoreCase);
            SourceLog.Receive emit=(agent,label,key,ev)=>Accept(agent,label,key,ev,now,pos);
            bool compressed=file.Name.EndsWith(".zstd",StringComparison.OrdinalIgnoreCase) ||
                file.Name.EndsWith(".zst",StringComparison.OrdinalIgnoreCase);
            using(var input=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,
                FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan)){
                long size=input.Length,stamp=file.LastWriteTimeUtc.Ticks;
                bool revisit=pos.RetryAt>0 && pos.RetryAt<=now;
                if(!revisit && size==pos.Size && stamp==pos.Stamp)return;
                if(document || revisit || size<=pos.Size){pos.Offset=0;pos.Errors=0;pos.RetryAt=0;}
                if(pos.Offset>0){
                    if(!compressed){
                        input.Position=pos.Offset-1;
                        if(input.ReadByte()!=10)pos.Offset=0;
                    }else if(size>=pos.Offset+4){
                        input.Position=pos.Offset;
                        if(input.ReadByte()!=0x28 || input.ReadByte()!=0xb5 ||
                           input.ReadByte()!=0x2f || input.ReadByte()!=0xfd)pos.Offset=0;
                    }
                }
                input.Position=pos.Offset;
                int used=0;
                using(var content=SourceLog.Frame(input,compressed)){
                    int n;
                    while((n=content.Read(chunk,0,chunk.Length))>0){
                        for(int start=0;start<n;){
                            int lf=document?-1:Array.IndexOf(chunk,(byte)10,start,n-start);
                            int length=(lf<0?n:lf)-start;
                            if(used+length<=16*1024*1024){
                                if(used+length>line.Length)Array.Resize(ref line,Math.Max(used+length,line.Length*2));
                                Buffer.BlockCopy(chunk,start,line,used,length);
                            }
                            used=Math.Min(16*1024*1024+1,used+length);
                            if(lf<0)break;
                            Decode(log,used,pos,emit);
                            used=0;start=lf+1;
                            if(!compressed)pos.Offset=input.Position-n+start;
                        }
                    }
                }
                // Only resume compressed data at a complete frame and line.
                // An incomplete tail will be replayed with event-id deduplication.
                if(document)Decode(log,used,pos,emit);
                if(compressed && used==0)pos.Offset=input.Position;
                pos.Size=size;pos.Stamp=stamp;
            }
        }
        void ReadEvents(long now){
            status.Clear();
            if(damaged)return;
            long earliest=book.AutomaticSince;
            foreach(var provider in book.Accounts.Values)
                if(provider.Since>0)earliest=Math.Min(earliest,provider.Since);
            var seen=new HashSet<string>();
            try{
                foreach(var item in discovery.Find(now)){
                    var file=item.File;
                    if(!seen.Add(file.FullName))continue;
                    Provider current;
                    long since=item.Agent==null?earliest:book.Accounts.TryGetValue(item.Agent,out current)?current.Since:book.AutomaticSince;
                    if(since==0)continue;
                    Cursor pos;
                    if(!checkpoints.TryGetValue(file.FullName,out pos))checkpoints[file.FullName]=pos=new Cursor();
                    bool readFailed=false;
                    try{
                        long size=file.Length,stamp=file.LastWriteTimeUtc.Ticks;
                        bool revisit=pos.RetryAt>0 && pos.RetryAt<=now;
                        if(pos.Size<0 && new DateTimeOffset(file.LastWriteTimeUtc).ToUnixTimeMilliseconds()<since-2000){
                            // Do not open pre-existing archives for discovery. An
                            // append still works with an unchanged NTFS timestamp.
                            pos.Size=size;pos.Stamp=stamp;pos.Offset=size;
                        }else if(revisit || size!=pos.Size || stamp!=pos.Stamp)Scan(item,now,pos);
                    }catch(Exception e){
                        if(SourceLog.PartialFrame(e) || e is InvalidDataException)pos.Offset=0;
                        readFailed=true;
                    }
                    if(item.Agent!=null)pos.Owners.Add(item.Agent);
                    foreach(string owner in pos.Owners){
                        Count count;
                        if(!status.TryGetValue(owner,out count))status[owner]=count=new Count();
                        count.Files++;count.Errors+=pos.Errors+(readFailed?1:0);
                    }
                }
                if(checkpoints.Count>seen.Count+64)
                    foreach(string key in checkpoints.Keys.Where(k=>!seen.Contains(k)).ToArray())checkpoints.Remove(key);
            }finally{
                Array.Clear(chunk,0,chunk.Length);
                if(line.Length>262144)line=new byte[65536];else Array.Clear(line,0,line.Length);
            }
        }
        SourceReport ReadSource(string id,DateTime now){
            var provider=book.Accounts[id];
            Count info;status.TryGetValue(id,out info);
            var data=new Snapshot{Now=now,Files=info==null?0:info.Files,Errors=info==null?0:info.Errors};
            var report=new SourceReport{Id=id,Name=provider.Name,Data=data,Detected=info!=null,
                Enabled=provider.Since>0,Since=provider.Since,Protected=damaged};
            DateTime cutoff=now.Date.AddDays(-29);
            long earliest=new DateTimeOffset(cutoff.AddDays(-2)).ToUnixTimeMilliseconds();
            foreach(var key in provider.Recent.Where(pair=>pair.Value.At<earliest).Select(pair=>pair.Key).ToArray()){
                provider.Before=earliest;provider.Recent.Remove(key);dirty=true;
            }
            foreach(var ev in provider.Recent.Values){
                var t=DateTimeOffset.FromUnixTimeMilliseconds(ev.At).LocalDateTime;
                if(t<cutoff)continue;
                var bin=t.Date.AddMinutes(60*t.Hour+30*(t.Minute/30));
                Usage u;
                if(!data.Bins.TryGetValue(bin,out u))data.Bins[bin]=u=new Usage();
                u.input_tokens+=ev.Input+ev.Read;
                u.cached_input_tokens+=ev.Read;
                u.output_tokens+=ev.Output;
                u.total_tokens+=ev.Total;
            }
            data.Lifetime=provider.Total;report.LastEvent=provider.Last;
            return report;
        }
        internal Snapshot Read(DateTime now){
            lock(gate){
                long tick=new DateTimeOffset(now).ToUnixTimeMilliseconds();
                Load(tick);
                var original=codex.Read(now);
                ReadEvents(tick);
                var sources=new List<SourceReport>();
                if(original.Lifetime>0 || original.Bins.Count>0)
                    sources.Add(new SourceReport{Id="codex",Name="Codex",Enabled=true,Detected=original.Files>0,Data=original});
                foreach(var pair in book.Accounts){
                    if(pair.Value.Total>0)sources.Add(ReadSource(pair.Key,now));
                }
                var all=new Snapshot{Now=now,Quota=original.Quota,QuotaAt=original.QuotaAt,Sources=sources.ToArray()};
                if(!Save())all.Errors++;
                if(original.Lifetime==0 && original.Bins.Count==0)all.Errors+=original.Errors;
                if(sources.Any(p=>p.Id!="codex" && p.Data.Bins.Count>0))all.Quota=null;
                foreach(var source in all.Sources){
                    all.Lifetime=checked(all.Lifetime+source.Data.Lifetime);
                    all.Files+=source.Data.Files;all.Errors+=source.Data.Errors;
                    foreach(var bin in source.Data.Bins){
                        Usage u;
                        if(!all.Bins.TryGetValue(bin.Key,out u))all.Bins[bin.Key]=u=new Usage();
                        u.Add(bin.Value);
                    }
                }
                return all;
            }
        }
    }
}
