using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Pulse {
    public class Usage {
        public long input_tokens, cached_input_tokens, output_tokens, total_tokens;
        public void Add(Usage u) {
            input_tokens += u.input_tokens;
            cached_input_tokens += u.cached_input_tokens;
            output_tokens += u.output_tokens;
            total_tokens += u.total_tokens;
        }
        public Usage Since(Usage prev) {
            return new Usage {
                input_tokens = input_tokens - prev.input_tokens,
                cached_input_tokens = cached_input_tokens - prev.cached_input_tokens,
                output_tokens = output_tokens - prev.output_tokens,
                total_tokens = total_tokens - prev.total_tokens
            };
        }
    }

    public class WindowLimit {
        public double used_percent;
        public int? window_minutes;
        public long? resets_at;
        public DateTime? Reset() {
            if (!resets_at.HasValue || resets_at < 0 || resets_at > 253402300799L) return null;
            return DateTimeOffset.FromUnixTimeSeconds(resets_at.Value).LocalDateTime;
        }
        public double Remaining() { return Math.Max(0, Math.Min(100, 100 - used_percent)); }
        public string Title() {
            int n = window_minutes ?? 0;
            if(n == 10080) return "周";
            if(n <= 0) return "额度";
            if(n % 1440 == 0) return n / 1440 + "天";
            return n % 60 == 0 ? n / 60 + "小时" : n + "分";
        }
    }
    public class Limits {
        public string limit_id;
        public WindowLimit primary, secondary;
        public IEnumerable<WindowLimit> Available(DateTime now) {
            return new[] { primary, secondary }.Where(l => l != null && !(l.Reset() <= now));
        }
    }
    public class Info { public Usage total_token_usage, last_token_usage; }
    public class Payload { public string type; public Info info; public Limits rate_limits; }
    public class Entry { public string type, timestamp; public Payload payload; }
    public class LogState {
        public long Offset, Modified, Lifetime;
        public Usage Last = new Usage();
        public Dictionary<string, Usage> Bins = new Dictionary<string,Usage>();
        public Limits Quota;
        public DateTime QuotaAt;
        public int Bad;
    }
    public class Snapshot {
        public const long Capacity = 10000000L;
        public long Lifetime;
        public long Full { get { return Lifetime / Capacity; } }
        public long Charge { get { return Lifetime % Capacity; } }
        public double Level { get { return (double)Charge / Capacity; } }
        public DateTime Now, QuotaAt;
        public Limits Quota;
        public Dictionary<DateTime,Usage> Bins = new Dictionary<DateTime,Usage>();
        public int Errors, Files;
        // The scene always uses the aggregate snapshot. A filter changes
        // only the report, never the rice ledger or the renewal threshold.
        public SourceReport[] Sources;
        public Snapshot Report(string id) {
            if(Sources!=null && !String.IsNullOrEmpty(id))
                foreach(var source in Sources)if(source.Id==id)return source.Data;
            return this;
        }
        public Usage[] Series(int days) {
            var series = Enumerable.Range(0,days == 1 ? 48 : days).Select(i => new Usage()).ToArray();
            DateTime start = Now.Date.AddDays(1-days);
            foreach (var item in Bins) {
                if (item.Key < start || item.Key > Now) continue;
                int i = days == 1 ? item.Key.Hour * 2 + item.Key.Minute / 30 : (item.Key - start).Days;
                series[i].Add(item.Value);
            }
            return series;
        }
        public Usage Sum(int days) {
            Usage u = new Usage();
            foreach(var row in Series(days)) u.Add(row);
            return u;
        }
    }
    public sealed class SourceReport {
        public string Id,Name;
        public bool Enabled,Detected,Protected;
        public long Since,LastEvent;
        public Snapshot Data;
    }

    public class UsageReader {
        public static readonly string Home = Environment.GetEnvironmentVariable("CODEX_HOME") ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
        public static readonly string Local = GetDataFolder();
        static string GetDataFolder(){
            string root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#if PORTABLE
            if(AppContext.GetData("Pulse.CheckFolder") is string temp)return Path.Combine(temp,"data");
            if(OperatingSystem.IsMacOS())root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Library","Application Support");
            if(String.IsNullOrEmpty(root))root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".local","share");
#endif
            return Path.Combine(root,"CodexPulse");
        }
        readonly string root, cache, ledger;
        internal Func<long,bool> Excluded;
        // Keep a high-water mark per rollout, including logs later removed from disk.
        Dictionary<string,long> earned;
        bool unsaved;
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 33554432 };
        readonly byte[] chunk = new byte[256*1024], line = new byte[32768];
        Dictionary<string,LogState> states;
        const string Stamp = "yyyyMMddHHmm";
        public UsageReader(string home, string local) {
            root = home;
            cache = Path.Combine(local,"stats-v2.json");
            ledger = Path.Combine(local,"energy.json");
        }
        void Load() {
            earned = File.Exists(ledger) ? json.Deserialize<Dictionary<string,long>>(File.ReadAllText(ledger))
                                         : new Dictionary<string,long>();
            if(earned==null || earned.Values.Any(v=>v<0)) throw new InvalidDataException("Invalid energy ledger");
            try {
                if(File.Exists(cache)) {
                    states = json.Deserialize<Dictionary<string, LogState>>(File.ReadAllText(cache));
                    foreach(var pair in states.ToArray()) {
                        var s=pair.Value;
                        // This index is disposable. Re-read just the broken
                        // rollout while keeping the permanent credit ledger.
                        if(s==null || s.Offset<0 || s.Lifetime<0 || s.Last==null ||
                           s.Bins==null || s.Bins.Values.Any(v=>v==null)) {
                            states.Remove(pair.Key);
                            continue;
                        }
                        if(s.Quota != null) s.QuotaAt=s.QuotaAt.ToLocalTime();
                    }
                }
            } catch (Exception) { states = null; }
            if (states == null) states = new Dictionary<string,LogState>();
        }
        void Write(string file,object content) {
            File.WriteAllText(file+".new",json.Serialize(content));
            if(File.Exists(file)) File.Replace(file+".new",file,null);
            else File.Move(file+".new",file);
        }
        void Save() {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(cache));
                Write(ledger,earned);
                Write(cache,states);
                unsaved=false;
            } catch (Exception) { unsaved=true; }
        }
        void Parse(LogState state, int size, DateTime cutoff) {
            if (size < 40 || size > line.Length) return;
            string head = Encoding.UTF8.GetString(line, 0, Math.Min(192,size));
            if (!head.Contains("\"token_count\"") || !head.Contains("\"event_msg\"")) return;
            try {
                Entry e = json.Deserialize<Entry>(Encoding.UTF8.GetString(line,0,size));
                if (e == null || e.type != "event_msg" || e.payload == null || e.payload.type != "token_count") return;
                var stamp = DateTimeOffset.Parse(e.timestamp, CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal);
                var at = stamp.LocalDateTime;
                var quota = e.payload.rate_limits;
                if (quota != null && (quota.limit_id == null || quota.limit_id == "codex") &&
                    (quota.primary != null || quota.secondary != null) && at >= state.QuotaAt) {
                    state.Quota = quota;
                    state.QuotaAt = at;
                }
                var info = e.payload.info;
                if (info == null) return;
                var total = info.total_token_usage;
                Usage delta;
                // Repeated quota snapshots can carry the same last_token_usage.
                if (total != null) {
                    delta = total.total_tokens < state.Last.total_tokens ? info.last_token_usage ?? total : total.Since(state.Last);
                    state.Last = total;
                } else delta = info.last_token_usage;
                if (delta == null || delta.total_tokens <= 0) return;
                // Still advance the cumulative counter across disabled periods.
                // Otherwise the next active event would pay out the whole gap.
                if (Excluded != null && Excluded(stamp.ToUnixTimeMilliseconds())) return;
                state.Lifetime += delta.total_tokens;
                if(at < cutoff) return;
                var key = at.AddMinutes(-(at.Minute % 30)).ToString(Stamp,CultureInfo.InvariantCulture);
                Usage bin;
                if (!state.Bins.TryGetValue(key, out bin)) state.Bins[key] = bin = new Usage();
                bin.Add(delta);
            } catch (Exception) { state.Bad++; }
        }
        // Keep only a bounded prefix of each record. Commit the offset after the newline
        // so a partially written record can be retried during the next refresh.
        void Append(FileInfo file, LogState state, DateTime cutoff) {
            using(var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete, 4096,FileOptions.SequentialScan)) {
                if(state.Offset>0) {
                    stream.Position=state.Offset-1;
                    if(stream.ReadByte()!=10) {
                        // A replaced file may already be longer than the old one.
                        state.Offset=state.Lifetime=state.Bad=0;
                        state.Last=new Usage();
                        state.Bins.Clear();
                        state.Quota=null;
                        state.QuotaAt=DateTime.MinValue;
                    }
                }
                stream.Position = state.Offset;
                long end = stream.Length;
                int size = 0;
                while (stream.Position < end) {
                    long pos = stream.Position;
                    int n = stream.Read(chunk,0,(int)Math.Min(chunk.Length,end-pos));
                    if(n == 0) break;
                    int from = 0;
                    while (from < n) {
                        int lf = Array.IndexOf(chunk,(byte)10,from,n-from);
                        int length = (lf < 0 ? n : lf) - from;
                        if (size + length <= line.Length) Buffer.BlockCopy(chunk,from,line,size,length);
                        size = Math.Min(line.Length+1,size+length);
                        if(lf < 0) break;
                        Parse(state,size,cutoff);
                        from = lf+1;
                        state.Offset = pos+from;
                        size = 0;
                    }
                }
                state.Modified = file.LastWriteTimeUtc.Ticks;
            }
        }
        public Snapshot Read(DateTime now) {
            if (states == null) Load();
            var snap = new Snapshot { Now = now };
            DateTime cutoff = now.Date.AddDays(-29);
            var seen = new HashSet<string>();
            bool dirty = false;
            foreach(string folder in new[]{"sessions","archived_sessions"}) {
                var dir = new DirectoryInfo(Path.Combine(root,folder));
                if (!dir.Exists) continue;
                FileInfo[] files;
                try { files = dir.GetFiles("*.jsonl",SearchOption.AllDirectories); }
                catch (Exception) { snap.Errors++; continue; }
                foreach (var file in files) {
                    if(!seen.Add(file.Name)) continue;
                    LogState s;
                    if (!states.TryGetValue(file.Name,out s) || s == null || s.Offset > file.Length ||
                        (s.Offset == file.Length && s.Modified != file.LastWriteTimeUtc.Ticks)) {
                        states[file.Name] = s = new LogState{Modified=file.LastWriteTimeUtc.Ticks};
                        dirty = true;
                    }
                    if(file.Length > s.Offset) {
                        try {
                            long offset=s.Offset,stamp=s.Modified;
                            Append(file,s,cutoff);
                            // An unchanged, unfinished line must be retried without
                            // rewriting the entire cache once per second.
                            dirty |= offset!=s.Offset || stamp!=s.Modified;
                        }
                        catch(IOException) { snap.Errors++; }
                        catch(UnauthorizedAccessException) { snap.Errors++; }
                    }
                    long best;
                    if(!earned.TryGetValue(file.Name,out best) || s.Lifetime>best) {
                        earned[file.Name]=s.Lifetime;
                        dirty=true;
                    }
                    snap.Files++;
                    snap.Errors += s.Bad;
                    if (s.Quota != null && s.QuotaAt > snap.QuotaAt) {
                        snap.QuotaAt = s.QuotaAt; snap.Quota = s.Quota;
                    }
                    foreach (var b in s.Bins) {
                        DateTime at;
                        if(!DateTime.TryParseExact(b.Key,Stamp,CultureInfo.InvariantCulture,DateTimeStyles.None,out at) || at < cutoff) continue;
                        Usage aggregate;
                        if(!snap.Bins.TryGetValue(at,out aggregate)) snap.Bins[at] = aggregate = new Usage();
                        aggregate.Add(b.Value);
                    }
                }
            }
            if(snap.Errors == 0) foreach (string name in states.Keys.Where(k=>!seen.Contains(k)).ToArray()) {
                states.Remove(name); dirty=true;
            }
            snap.Lifetime=earned.Values.Sum();
            if(dirty || unsaved) Save();
            if(unsaved) snap.Errors++;
            return snap;
        }
    }
}
