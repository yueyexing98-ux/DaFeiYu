using System;
using System.IO;
using System.Linq;
using System.Text;
using Pulse;

static class SourceCheck {
    static void Need(bool ok,string message){
        if(!ok)throw new InvalidDataException("Meter test: "+message);
    }
    static byte[] Frame(string record){
        using(var data=new MemoryStream()){
            using(var writer=new ZstdSharp.CompressionStream(data,3,0,true)){
                var bytes=Encoding.UTF8.GetBytes(record);
                writer.Write(bytes,0,bytes.Length);
            }
            return data.ToArray();
        }
    }
    static string Claude(DateTime time,string id,int n){
        return "{\"type\":\"assistant\",\"timestamp\":\""+time.ToUniversalTime().ToString("o")+
            "\",\"message\":{\"id\":\""+id+"\",\"content\":[{\"text\":\"NEVER_STORE_THIS\"}],"+
            "\"usage\":{\"input_tokens\":10,\"cache_creation_input_tokens\":4,\"cache_read_input_tokens\":30,\"output_tokens\":"+n+"}}}\n";
    }
    static string Dsh(DateTime time,int seq,int n){
        return "{\"type\":\"assistant/message\",\"seq\":"+seq+",\"time\":"+new DateTimeOffset(time).ToUnixTimeMilliseconds()+
            ",\"data\":{\"message\":{\"text\":\"NEVER_STORE_THIS\"},\"usage\":{\"inputTokens\":17,\"cacheReadTokens\":10,\"cacheWriteTokens\":3,\"outputTokens\":"+n+",\"totalTokens\":"+(n+30)+"}}}\n";
    }
    public static Snapshot Run(string dir){
        var t=DateTime.Now.AddMinutes(-6);
        CheckSwitch(Path.Combine(dir,"toggle"),t);
        var paths=new[]{"",Path.Combine(dir,".claude","projects"),Path.Combine(dir,".dsh","sessions")};
        var claude=Path.Combine(Directory.CreateDirectory(Path.Combine(paths[1],"sample-project")).FullName,"demo.jsonl");
        var dsh=Path.Combine(Directory.CreateDirectory(Path.Combine(paths[2],"sample-project","session-1")).FullName,"session.v4.jsonl.zstd");
        var old=Path.Combine(dir,"energy.json");
        File.WriteAllText(old,"{\"old-codex.jsonl\":9999900}");
        File.WriteAllText(claude,Claude(t.AddSeconds(-4),"old-id",550));
        var reader=new AgentUsage(dir,dir,dir);
        File.WriteAllBytes(dsh,Frame(Dsh(t.AddSeconds(-18),1,500000)));
        Need(reader.Read(t).Lifetime==9999900,"automatic baseline excludes history");
        Need(!reader.SetEnabled("codex",true,t) && !reader.SetEnabled("unknown",true,t),"unknown sources rejected");
        var empty=reader.Read(t);
        Need(empty.Sources.Length==1 && empty.Sources[0].Id=="codex" && empty.Errors==0 && empty.Sum(30).total_tokens==0 && empty.Full==0,"no history or text estimates "+empty.Errors);
        var one=t.AddSeconds(1);
        File.AppendAllText(claude,Claude(t.AddHours(-3),"imported-old",1000)+Claude(one,"reply-id",6)+Claude(one,"reply-id",6));
        var two=t.AddSeconds(2);
        var second=Claude(two,"reply-2",6);
        File.AppendAllText(claude,second.Substring(0,second.Length-10));
        var data=reader.Read(two);
        Need(data.Errors==0 && data.Report("claude").Sum(30).total_tokens==50 && data.Charge==9999950,"split block and partial line");
        File.AppendAllText(claude,second.Substring(second.Length-10));
        File.AppendAllText(claude,Claude(two,"reply-id",8));
        data=reader.Read(two);
        Need(data.Full==1 && data.Charge==2 && data.Sum(30).cached_input_tokens==60,"stream replacement and one shared bowl");
        var frame=Frame(Dsh(two,2,20)+Dsh(two,2,20)+Dsh(two,3,6).Replace("assistant/message","compaction/summary"));
        using(var f=new FileStream(dsh,FileMode.Append))f.Write(frame,0,frame.Length/2);
        reader.Read(two);
        using(var f=new FileStream(dsh,FileMode.Append))f.Write(frame,frame.Length/2,frame.Length-frame.Length/2);
        data=reader.Read(two);
        Need(data.Errors==0 && data.Report("dsh").Sum(30).total_tokens==86,"concatenated frames and resume");
        data=reader.Read(two);
        var u=data.Sum(30);
        Need(data.Errors==0 && data.Lifetime==10000088 && u.total_tokens==188 &&
             u.total_tokens==u.input_tokens+u.output_tokens && u.cached_input_tokens==80,"aggregate and breakdown");
        reader=new AgentUsage(dir,dir,dir);
        Need(reader.Read(two).Lifetime==data.Lifetime,"restart");
        File.AppendAllText(claude,Claude(two.AddMilliseconds(200),"late",5));
        Need(reader.SetEnabled("claude",false,two.AddSeconds(1)),"pause");
        File.AppendAllText(claude,Claude(two.AddSeconds(2),"disabled",50000));
        Need(reader.Read(two.AddSeconds(3)).Lifetime==data.Lifetime+49,"pause keeps totals");
        Need(reader.SetEnabled("claude",true,two.AddSeconds(4)),"resume");
        File.AppendAllText(claude,Claude(two.AddSeconds(5),"three",2));
        data=reader.Read(two.AddSeconds(6));
        Need(data.Lifetime==10000183 && data.Sum(30).total_tokens==283,"skip gap");
        // An append during the polling pass may be newer than its start.
        // No second write is required to make that record visible.
        File.AppendAllText(claude,Claude(two.AddSeconds(8),"concurrent",10));
        Need(reader.Read(two.AddSeconds(7)).Lifetime==data.Lifetime,"future event not counted early");
        Need(reader.Read(two.AddSeconds(9)).Lifetime==data.Lifetime+54,"event replayed without another write");
        File.WriteAllText(claude,Claude(two.AddSeconds(8),"concurrent",10));
        Need(reader.Read(two.AddSeconds(11)).Lifetime==data.Lifetime+54,"rotated log dedupe");
        File.Delete(claude);
        reader=new AgentUsage(dir,dir,dir);
        Need(reader.Read(two.AddSeconds(12)).Lifetime==data.Lifetime+54,"deleted file keeps lifetime");
        string path=Path.Combine(dir,"sources-v1.json");
        var stored=File.ReadAllText(path);
        Need(!stored.Contains("NEVER_STORE_THIS") && !stored.Contains("reply-id") &&
            !stored.Contains("sample-project") && File.ReadAllText(old).Contains("9999900"),"privacy and codex ledger");
        File.WriteAllText(path,"bad");
        reader=new AgentUsage(dir,dir,dir);
        Need(reader.Read(t).Errors>0 && !reader.SetEnabled("dsh",true,t) && File.ReadAllText(path)=="bad","corrupt ledger protected");
        return Dynamic(Path.Combine(dir,"automatic"),t);
    }
    static void CheckSwitch(string root,DateTime t){
        var file=PathFor(root,"profiles/desktop/package.json");
        var dir=Path.GetDirectoryName(file);
        var state=DshSwitch.FromArgs(new[]{"--dsh-profile",dir});
        Need(state!=null && !state.ShouldClose() && !state.ShouldClose(),"missing DSH file");
        Need(DshSwitch.FromArgs(new string[0])==null && DshSwitch.FromArgs(new[]{"--dsh-profile",root})==null &&
            DshSwitch.FromArgs(new[]{"--dsh-profile","desktop"})==null,"standalone widget");
        const string off="{\"dsh\":{\"profile\":{\"bundles\":[\"other\"]}}}";
        const string on="{\"dsh\":{\"profile\":{\"bundles\":[\"other\",\"dsh-plugin-dafeiyu\"]}}}";
        File.WriteAllText(file,on);
        Need(!state.ShouldClose() && !state.ShouldClose(),"DSH enabled");
        File.WriteAllText(file,off);
        Need(!state.ShouldClose(),"DSH debounce");
        File.WriteAllText(file,on);
        Need(!state.ShouldClose(),"rapid re-enable");
        foreach(var text in new[]{"{","{}","null",off.Replace("\"other\"","null")}){
            File.WriteAllText(file,text);
            Need(!state.ShouldClose() && !state.ShouldClose(),"incomplete DSH profile");
        }
        File.WriteAllText(file,off);
        Need(!state.ShouldClose() && state.ShouldClose(),"disabled twice");
        var codex=PathFor(root,"sessions/test.jsonl");
        var claude=PathFor(root,".claude/projects/test/chat.jsonl");
        Func<int,int,string> row=(s,n)=>"{\"type\":\"event_msg\",\"timestamp\":\""+t.AddSeconds(s).ToUniversalTime().ToString("o")+
            "\",\"payload\":{\"type\":\"token_count\",\"info\":{\"total_token_usage\":{\"total_tokens\":"+n+"}}}}\n";
        var reader=new AgentUsage(root,root,root);
        File.WriteAllText(codex,row(0,100));
        Need(reader.Read(t).Lifetime==100 && reader.PauseForDsh(t.AddSeconds(1)),"save on switch off");
        File.AppendAllText(codex,row(1,500)+row(2,950));
        File.WriteAllText(claude,Claude(t.AddSeconds(2),"gap",3000));
        reader=new AgentUsage(root,root,root);
        Need(reader.Read(t.AddSeconds(3)).Lifetime==100,"no offline credit");
        File.AppendAllText(codex,row(3,975));
        File.AppendAllText(claude,Claude(t.AddSeconds(4),"after",6));
        Need(reader.Read(t.AddSeconds(5)).Lifetime==175,"new activity after resume");
        Need(reader.PauseForDsh(t.AddSeconds(6)),"second switch off");
        File.AppendAllText(codex,row(7,1975));
        File.Delete(Path.Combine(root,"stats-v2.json"));
        reader=new AgentUsage(root,root,root);
        var data=reader.Read(t.AddSeconds(8));
        Need(data.Lifetime==175 && data.Sum(30).total_tokens==175,"reindex keeps both exclusions");
    }
    static string PathFor(string root,string relative){
        var name=Path.Combine(root,relative.Replace('/',Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(name));
        return name;
    }
    static Snapshot Dynamic(string root,DateTime time){
        var mini=PathFor(root,".minimax/v2/sessions/2026/12/20/a/messages.jsonl");
        var bridge=PathFor(root,".dafeiyu/usage/metrics.jsonl");
        var codex=PathFor(root,"sessions/current.jsonl");
        var claude=PathFor(root,".claude/projects/chat/one.jsonl");
        var reader=new AgentUsage(root,root,root);
        long ms=new DateTimeOffset(time).ToUnixTimeMilliseconds();
        string when=time.AddSeconds(1).ToUniversalTime().ToString("o");
        string sample="{\"message_id\":\"reply-private\",\"turn_id\":\"turn-a\",\"message\":{\"role\":\"assistant\","+
            "\"timestamp\":"+(ms+1000)+",\"content\":[\"PRIVATE_TEXT\"],\"usage\":{\"input\":5900,\"output\":400,\"cacheRead\":2100,\"cacheWrite\":0,\"totalTokens\":8400}}}\n";
        File.WriteAllText(mini,sample.Replace((ms+1000).ToString(),(ms-4000).ToString()).Replace("reply-private","old"));
        File.WriteAllText(bridge,"{\"agent\":\"Old Reply\",\"id\":\"pre\",\"timestamp\":"+(ms-500)+",\"input_tokens\":400}\n");
        Need(reader.Read(time).Sources.Length==0,"no placeholder sources or old MiniMax usage");
        File.AppendAllText(mini,sample+sample+sample.Replace("assistant","user").Replace("reply-private","other"));
        File.WriteAllText(PathFor(root,".minimax/v2/sessions/2026/12/20/a/snapshots/messages.jsonl"),sample.Replace("reply-private","copy"));
        File.WriteAllText(PathFor(root,".minimax/v2/sessions/2026/12/20/a/reports/tool-outputs/messages.jsonl"),sample.Replace("reply-private","result"));
        File.WriteAllText(claude,Claude(time.AddSeconds(1),"anthropic",22580).Replace("\"content\"","\"model\":\"MiniMax-M2.7\",\"content\""));
        File.WriteAllText(codex,"{\"type\":\"event_msg\",\"timestamp\":\""+when+"\",\"payload\":{\"type\":\"token_count\",\"info\":{\"total_token_usage\":{\"total_tokens\":93217,\"input_tokens\":71217,\"output_tokens\":22000}}}}\n");
        var openai="{\"agent\":\"Harbor AI\",\"timestamp\":"+(ms+1000)+",\"id\":\"unique\",\"usage\":{\"prompt_tokens\":1024,\"completion_tokens\":256,\"prompt_tokens_details\":{\"cached_tokens\":512},\"total_tokens\":1280}}\n";
        File.AppendAllText(bridge,openai+openai+openai.Replace("Harbor AI","../untrusted")+openai.Replace("Harbor AI","Codex"));
        var result=reader.Read(time.AddSeconds(2));
        Need(result.Sources.Length==4 && result.Lifetime==125521 && result.Sum(1).total_tokens==125521,"4 agents, one shared total "+result.Lifetime);
        Need(result.Report("minimax").Lifetime==8400 && result.Report("minimax").Sum(1).cached_input_tokens==2100,"native MiniMax counts only final assistant messages");
        Need(result.Report("claude").Lifetime==22624 && result.Report("harbor-ai").Lifetime==1280,"agent identity is not model name");
        Need(result.Report("harbor-ai").Sum(1).input_tokens==1024 && result.Report("harbor-ai").Sum(1).cached_input_tokens==512,"cached input included once");
        var extra=PathFor(root,".novarunner/sessions/one/log.jsonl");
        var standard="{\"type\":\"message\",\"id\":\"opaque\",\"timestamp\":\""+when+"\",\"message\":{\"role\":\"assistant\",\"usage\":{\"input\":10,\"cacheRead\":2,\"output\":5,\"totalTokens\":17}}}\n";
        File.WriteAllText(extra,standard+standard);
        File.WriteAllText(PathFor(root,".novarunner/sessions/one/workspace/copied.jsonl"),standard.Replace("opaque","ignored"));
        File.WriteAllText(PathFor(root,".gemini/tmp/h/chats/session-1.json"),
            "{\n\"messages\":[{\"type\":\"gemini\",\"id\":\"gm-1\",\"timestamp\":\""+when+"\",\"tokens\":{\"input\":17,\"output\":3,\"cached\":5,\"thoughts\":6,\"tool\":0,\"total\":26}}]}");
        string span="{\"resourceSpans\":[{\"resource\":{\"attributes\":[{\"key\":\"service.name\",\"value\":{\"stringValue\":\"Night Agent\"}}]},\"scopeSpans\":[{\"spans\":[{\"spanId\":\"span-01\",\"endTimeUnixNano\":\""+(ms+1000)+"000000\",\"attributes\":[{\"key\":\"gen_ai.usage.input_tokens\",\"value\":{\"intValue\":\"400\"}},{\"key\":\"gen_ai.usage.output_tokens\",\"value\":{\"intValue\":\"5\"}}]}]}]}]}\n";
        File.AppendAllText(bridge,span+span);
        var all=reader.Read(time.AddSeconds(5));
        Need(all.Sources.Length==7 && all.Lifetime==125969 && all.Report("novarunner").Lifetime==17 &&
            all.Report("gemini").Lifetime==26 && all.Report("night-agent").Lifetime==405,"automatic discovery and OTLP usage "+all.Lifetime);
        Need(reader.SetEnabled("harbor-ai",false,time.AddSeconds(6)),"pause shared inbox source");
        File.AppendAllText(bridge,openai.Replace((ms+1000).ToString(),(ms+7100).ToString()).Replace("unique","inactive"));
        Need(reader.Read(time.AddSeconds(8)).Lifetime==all.Lifetime,"suppressed while paused");
        reader=new AgentUsage(root,root,root);
        Need(reader.Read(time.AddSeconds(9)).Lifetime==all.Lifetime && reader.SetEnabled("harbor-ai",true,time.AddSeconds(10)),"restart retains pause");
        File.AppendAllText(bridge,openai.Replace((ms+1000).ToString(),(ms+11000).ToString()).Replace("unique","active"));
        Need(reader.Read(time.AddSeconds(12)).Lifetime==all.Lifetime+1280,"resume without historical backfill");
        var saved=File.ReadAllText(Path.Combine(root,"sources-v1.json"));
        Need(!saved.Contains("PRIVATE_TEXT") && !saved.Contains("reply-private") && !saved.Contains("untrusted") && !saved.Contains("span-01"),"no transcript, path or identifier stored");
        return all;
    }
}
