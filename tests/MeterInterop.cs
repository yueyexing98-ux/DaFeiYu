using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Collections.Generic;
using Pulse;

static class MeterInterop {
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);
    }
    static void CheckInstalled(){
        // Opt-in parser validation only. Do not print identifiers, messages,
        // names of projects, balances or paths. Never write an event.
        var d=new UsageDiscovery(null);
        int n=0,errors=0,replies=0;
        var elapsed=new List<double>();
        var events=new HashSet<string>();
        for(int i=0;i<8;i++){
            var watch=Stopwatch.StartNew();
            var files=d.Find(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+1000L*i);
            elapsed.Add(watch.Elapsed.TotalMilliseconds);
            if(i!=0)continue;
            foreach(var source in files.Where(s=>s.Layout==LogLayout.MiniMax)){
                n++;
                using(var stream=new FileStream(source.File.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using(var input=new StreamReader(stream)){
                    string line;
                    while((line=input.ReadLine())!=null){
                        var bytes=Encoding.UTF8.GetBytes(line);
                        try{
                            SourceLog.Decode(bytes,bytes.Length,source,delegate(string key,string name,string hash,MeterEvent v){
                                Check(key=="minimax" && v.At>0 && v.Total>0,"MiniMax record");
                                replies++;events.Add(hash);
                            });
                        }catch(Exception e){if(!SourceLog.IsRecordError(e))throw;errors++;}
                    }
                }
            }
        }
        Console.WriteLine("MiniMax: {0} logs, {1} metered assistant records, {2} distinct IDs, {3} malformed counters.",n,replies,events.Count,errors);
        Console.WriteLine("Local directory refreshes in ms: "+String.Join(", ",elapsed.Select(x=>x.ToString("0.0"))));
        Check(errors==0 && replies>0,"MiniMax validation");
    }
    static int Main(string[] args){
        MeterDependencies.Ready();
        if(args.Length==1 && args[0]=="--check-installed-minimax"){CheckInstalled();return 0;}
        if(args.Length!=1)throw new ArgumentException("Pass an empty temporary home");
        var root=args[0];
        var data=Path.Combine(root,"meter-data");
        var reader=new AgentUsage(root,data,root);
        var now=DateTime.Now;
        reader.Read(now.AddMinutes(-5));
        var snap=reader.Read(now);
        Check(snap.Sources.Length==2 && snap.Errors==0 && snap.Lifetime==337,"combined test modules");
        Check(snap.Report("ocean").Lifetime==325 && snap.Report("ocean").Sum(7).cached_input_tokens==40,"cache included only once");
        Check(snap.Report("pet-lab").Lifetime==12,"named app");
        var second=new AgentUsage(root,data,root).Read(now);
        Check(second.Lifetime==337 && second.Sources.Length==2,"restart after dual writers");
        Console.WriteLine("PASS Python and Node writers, duplicate response across SDKs, cache, restart and UTF-8 logs.");
        return 0;
    }
}
