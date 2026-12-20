using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Globalization;
using System.Security.Cryptography;

namespace Pulse {
    // A normalized reply contains only metering metadata. Text, tool inputs,
    // request headers and account data never enter the stored object.
    internal sealed class MeterEvent {
        public long At,Input,Read,Output,Unclassified;
        public long Total { get {return Input+Read+Output+Unclassified;} }
    }

    internal static class SourceLog {
        static JsonElement Field(JsonElement parent,string key){
            JsonElement value;
            return parent.ValueKind==JsonValueKind.Object && parent.TryGetProperty(key,out value)?value:default(JsonElement);
        }
        static string Token(JsonElement parent,string key){
            var v=Field(parent,key);
            if(v.ValueKind==JsonValueKind.Number)return v.GetRawText();
            if(v.ValueKind!=JsonValueKind.String)return "";
            var s=v.GetString();
            return s.Length<=384?s:"";
        }
        static long Quantity(JsonElement parent,string key){
            var v=Field(parent,key);
            long n;
            if(v.ValueKind==JsonValueKind.Undefined || v.ValueKind==JsonValueKind.Null)return 0;
            if(v.ValueKind!=JsonValueKind.Number || !v.TryGetInt64(out n) || n<0 || n>10000000000L)
                throw new InvalidDataException("Invalid usage counter");
            return n;
        }
        static long Stamp(JsonElement parent,string key){
            var s=Token(parent,key);
            long ms;
            if(long.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out ms))
                return ms<10000000000L?ms*1000:ms;
            DateTimeOffset dto;
            return DateTimeOffset.TryParse(s,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out dto)?
                dto.ToUnixTimeMilliseconds():0;
        }
        internal static string Digest(string s){
            using(var sha=SHA256.Create()){
                var bytes=sha.ComputeHash(Encoding.UTF8.GetBytes(s));
                return Convert.ToBase64String(bytes,0,18);
            }
        }
        static bool Has(JsonElement parent,string key){
            JsonElement v;
            return parent.ValueKind==JsonValueKind.Object && parent.TryGetProperty(key,out v) &&
                v.ValueKind!=JsonValueKind.Null;
        }
        static string First(string a,string b){return String.IsNullOrEmpty(a)?b:a;}
        static long Count(JsonElement usage,string a,string b){
            return Quantity(usage,Has(usage,a)?a:b);
        }
        static void Normalize(MeterEvent ev,JsonElement u){
            long total=Count(u,"totalTokens","total_tokens");
            if(Has(u,"prompt_tokens")){
                // OpenAI Chat Completions includes cached tokens in the prompt.
                ev.Read=Quantity(Field(u,"prompt_tokens_details"),"cached_tokens");
                ev.Input=Quantity(u,"prompt_tokens")-ev.Read;
                ev.Output=Quantity(u,"completion_tokens");
            }else if(Has(u,"input_tokens") || Has(u,"output_tokens")){
                var details=Field(u,"input_tokens_details");
                ev.Input=Quantity(u,"input_tokens");
                if(Has(details,"cached_tokens")){
                    ev.Read=Quantity(details,"cached_tokens");ev.Input-=ev.Read;
                }else{
                    // Anthropic accounts for cache creation and reads separately.
                    ev.Input+=Quantity(u,"cache_creation_input_tokens");
                    ev.Read=Quantity(u,"cache_read_input_tokens");
                }
                ev.Output=Quantity(u,"output_tokens");
            }else if(Has(u,"inputTokens") || Has(u,"outputTokens")){
                ev.Input=Quantity(u,"inputTokens")+Quantity(u,"cacheWriteTokens");
                ev.Read=Quantity(u,"cacheReadTokens");
                ev.Output=Quantity(u,"outputTokens");
            }else if(Has(u,"promptTokenCount") || Has(u,"totalTokenCount")){
                ev.Read=Quantity(u,"cachedContentTokenCount");
                ev.Input=Quantity(u,"promptTokenCount")+Quantity(u,"toolUsePromptTokenCount")-ev.Read;
                ev.Output=Quantity(u,"candidatesTokenCount")+Quantity(u,"thoughtsTokenCount");
                total=Quantity(u,"totalTokenCount");
            }else if(Has(u,"input") || Has(u,"output")){
                ev.Input=Quantity(u,"input")+Quantity(u,"cacheWrite");
                ev.Output=Quantity(u,"output");
                ev.Read=Quantity(u,"cacheRead");
                if(Has(u,"cached") || Has(u,"thoughts") || Has(u,"tool")){
                    ev.Read=Quantity(u,"cached");ev.Input+=Quantity(u,"tool")-ev.Read;
                    ev.Output+=Quantity(u,"thoughts");
                }
                if(!Has(u,"totalTokens"))total=Quantity(u,"total");
            }else if(Has(u,"gen_ai.usage.input_tokens")){
                ev.Read=Quantity(u,"gen_ai.usage.cache_read.input_tokens");
                ev.Input=Quantity(u,"gen_ai.usage.input_tokens")-ev.Read;
                ev.Output=Quantity(u,"gen_ai.usage.output_tokens");
            }else if(total>0){
                // A total-only record must not invent an input/output split.
                ev.Unclassified=total;
            }
            if(ev.Input<0 || (total>0 && total!=ev.Total))
                throw new InvalidDataException("Inconsistent token counters");
        }
        static JsonElement ObjectField(JsonElement a,JsonElement b,string name){
            var v=Field(a,name);
            return v.ValueKind==JsonValueKind.Object?v:Field(b,name);
        }
        static long Time(JsonElement obj){
            long t=Stamp(obj,"timestamp");
            if(t==0)t=Stamp(obj,"time");
            if(t==0)t=Stamp(obj,"created_at");
            if(t==0)t=Stamp(obj,"created");
            if(t==0)t=Stamp(obj,"ts");
            return t;
        }
        internal delegate void Receive(string agent,string label,string key,MeterEvent ev);
        static void Record(UsageFile file,JsonElement record,Receive emit){
            if(record.ValueKind!=JsonValueKind.Object)return;
            string agent=file.Agent,label=file.Label;
            var message=Field(record,"message");
            var ev=new MeterEvent();
            string id="",type=Token(record,"type");
            JsonElement usage;
            if(file.Layout==LogLayout.Claude){
                if(type!="assistant" || Token(message,"model")=="<synthetic>")return;
                id=Token(message,"id");ev.At=Stamp(record,"timestamp");usage=Field(message,"usage");
            }else if(file.Layout==LogLayout.Dsh){
                if(type!="assistant/message" && type!="compaction/summary")return;
                string seq=Token(record,"seq");
                if(seq=="")return;
                id=file.File.Directory.Name+"|"+seq;
                ev.At=Stamp(record,"time");usage=Field(Field(record,"data"),"usage");
            }else if(file.Layout==LogLayout.MiniMax){
                if(Token(message,"role")!="assistant")return;
                ev.At=Stamp(message,"timestamp");
                id=First(Token(record,"message_id"),Token(message,"responseId"));
                usage=Field(message,"usage");
            }else{
                // Never infer an agent from the chosen model or the API provider.
                // A MiniMax model called from Claude Code still belongs to Claude Code.
                if(file.Layout==LogLayout.Inbox){
                    string name=First(Token(record,"agent"),First(Token(record,"agent_name"),Token(record,"service.name")));
                    agent=UsageDiscovery.Identity(name,out label);
                    if(agent==null)return;
                }
                if(type=="user" || type=="system" || type=="tool" || type=="summary" ||
                   type=="session" || type=="stats" || type=="cumulative" || type=="result" ||
                   type=="session_summary" || type=="message_delta" || type=="progress")return;
                if(message.ValueKind!=JsonValueKind.Object)message=ObjectField(record,record,"response");
                if(message.ValueKind!=JsonValueKind.Object)message=Field(record,"data");
                string role=First(Token(message,"role"),Token(record,"role"));
                if(role!="" && role!="assistant" && role!="model" && role!="ai")return;
                if(Token(message,"model")=="<synthetic>")return;
                usage=ObjectField(message,record,"usage");
                if(usage.ValueKind!=JsonValueKind.Object)usage=ObjectField(message,record,"usageMetadata");
                if(usage.ValueKind!=JsonValueKind.Object)usage=ObjectField(message,record,"token_usage");
                if(usage.ValueKind!=JsonValueKind.Object && (type=="gemini" || type=="assistant" || type=="qwen"))
                    usage=Field(record,"tokens");
                if(usage.ValueKind!=JsonValueKind.Object && Has(record,"gen_ai.usage.input_tokens"))usage=record;
                if(usage.ValueKind!=JsonValueKind.Object && file.Layout==LogLayout.Inbox)usage=record;
                if(usage.ValueKind!=JsonValueKind.Object)return;
                id=First(Token(message,"id"),Token(record,"message_id"));
                if(id=="")id=First(Token(message,"responseId"),Token(record,"response_id"));
                if(id=="")id=First(Token(record,"responseId"),Token(record,"request_id"));
                if(id=="")id=First(Token(record,"id"),Token(record,"event_id"));
                if(id=="")id=First(Token(record,"requestId"),Token(record,"span_id"));
                ev.At=Time(record);if(ev.At==0)ev.At=Time(message);
            }
            string hash=file.Layout==LogLayout.Inbox?Token(record,"event_hash"):"";
            if(ev.At<=0 || usage.ValueKind!=JsonValueKind.Object)return;
            if(id!="")hash=Digest(id);
            else if(hash.Length!=24 || Array.Exists(hash.ToCharArray(),c=>!(c>='A' && c<='Z' || c>='a' && c<='z' ||
                c>='0' && c<='9' || c=='+' || c=='/')))return;
            Normalize(ev,usage);
            if(ev.Total>0)emit(agent,label,hash,ev);
        }
        // OpenTelemetry OTLP/JSON traces can be written directly to the local
        // inbox. Read only resource names, span IDs, timestamps and counters.
        static string Attribute(JsonElement container,string name){
            var list=Field(container,"attributes");
            if(list.ValueKind!=JsonValueKind.Array)return "";
            foreach(var pair in list.EnumerateArray()){
                if(Token(pair,"key")!=name)continue;
                var value=Field(pair,"value");
                return First(Token(value,"stringValue"),Token(value,"intValue"));
            }
            return "";
        }
        static long SpanCount(JsonElement span,string key){
            string value=Attribute(span,key);
            if(value=="")return 0;
            long count;
            if(!long.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out count) || count>10000000000L)
                throw new InvalidDataException("Invalid span usage");
            return count;
        }
        static void Traces(JsonElement resources,Receive emit){
            foreach(var batch in resources.EnumerateArray()){
                string app=Attribute(Field(batch,"resource"),"service.name");
                var scopes=Field(batch,"scopeSpans");
                if(scopes.ValueKind!=JsonValueKind.Array)continue;
                foreach(var scope in scopes.EnumerateArray()){
                    var spans=Field(scope,"spans");
                    if(spans.ValueKind!=JsonValueKind.Array)continue;
                    foreach(var span in spans.EnumerateArray()){
                        string label;
                        string owner=UsageDiscovery.Identity(First(Attribute(span,"gen_ai.agent.name"),app),out label);
                        string id=First(Attribute(span,"gen_ai.response.id"),Token(span,"spanId"));
                        long nanos;
                        if(owner==null || id=="" || !long.TryParse(Token(span,"endTimeUnixNano"),out nanos))continue;
                        var ev=new MeterEvent{At=nanos/1000000,Input=SpanCount(span,"gen_ai.usage.input_tokens"),
                            Read=SpanCount(span,"gen_ai.usage.cache_read.input_tokens"),Output=SpanCount(span,"gen_ai.usage.output_tokens")};
                        ev.Input-=ev.Read;
                        if(ev.At>0 && ev.Input>=0 && ev.Total>0)emit(owner,label,Digest(id),ev);
                    }
                }
            }
        }
        internal static void Decode(byte[] line,int length,UsageFile file,Receive emit){
            int offset=length>=3 && line[0]==239 && line[1]==187 && line[2]==191?3:0;
            using(var json=JsonDocument.Parse(new ReadOnlyMemory<byte>(line,offset,length-offset))){
                var root=json.RootElement;
                var spans=Field(root,"resourceSpans");
                var messages=Field(root,"messages");
                if(file.Layout==LogLayout.Inbox && spans.ValueKind==JsonValueKind.Array)Traces(spans,emit);
                else if(file.Layout==LogLayout.Gemini && messages.ValueKind==JsonValueKind.Array){
                    foreach(var item in messages.EnumerateArray())Record(file,item,emit);
                }else Record(file,root,emit);
            }
        }
        internal static Stream Frame(Stream source,bool compressed){
            return compressed?new ZstdSharp.DecompressionStream(source,0,true,true):source;
        }
        internal static bool PartialFrame(Exception error){
            return error is ZstdSharp.ZstdException || error is EndOfStreamException;
        }
        internal static bool IsRecordError(Exception error){
            return error is JsonException || error is InvalidDataException || error is FormatException;
        }
    }
}
