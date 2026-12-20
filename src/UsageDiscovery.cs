using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace Pulse {
    internal enum LogLayout { Standard, Claude, Dsh, MiniMax, Inbox, Gemini }
    internal sealed class UsageFile {
        internal FileInfo File;
        internal string Agent,Label;
        internal LogLayout Layout;
    }

    // Discover application-owned session stores, never projects in Documents or
    // arbitrary log trees. A tool need not be known at build time.
    internal sealed class UsageDiscovery {
        sealed class Store {
            internal string Folder,Agent,Label;
            internal int Depth;
            internal LogLayout Layout;
            internal bool Root;
        }
        readonly string user;
        readonly bool sandbox;
        readonly string[] containers;
        readonly List<Store> stores=new List<Store>();
        sealed class KnownApp {
            internal long Stamp;
            internal Store[] Folders;
        }
        sealed class KnownDirectory {
            internal long Stamp;
            internal DirectoryInfo[] Children;
            internal FileInfo[] Files;
        }
        readonly Dictionary<string,KnownApp> applications=new Dictionary<string,KnownApp>();
        readonly Dictionary<string,KnownDirectory> listings=new Dictionary<string,KnownDirectory>();
        readonly HashSet<string> visited=new HashSet<string>(Path.DirectorySeparatorChar=='\\'?StringComparer.OrdinalIgnoreCase:StringComparer.Ordinal);
        static readonly HashSet<string> skipped=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
            "node_modules","cache","__pycache__","vendor","assets","snapshots","reports","tool-outputs","tool-results",
            "auth","identity","keys","credentials","settings","config","logs","sessions-backup","workspace","workspaces",
            "plugins","extensions","backups","archives","media","images","attachments","artifacts","downloads","tmp"
        };
        static readonly HashSet<string> excluded=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
            "codex","codexpulse","dafeiyu","doubao","doubaoapp","豆包","ssh","gnupg","aws","git","azure",
            "cache","local","config","npm","docker","nuget","android","kube","vscode","microsoft","google","mozilla",
            "packages","apple","bravesoftware","opera software","electron","chromium","temp","programs","pip"
        };
        long refreshAt,rescanAt;
        static readonly string[] usageNames={"usage.jsonl","tokens.jsonl","usage.ndjson","token-usage.jsonl"};
        internal UsageDiscovery(string testHome){
            sandbox=!String.IsNullOrEmpty(testHome);
            user=sandbox?testHome:Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var places=new List<string>{Path.Combine(user,".config"),Path.Combine(user,".local","share")};
            if(!sandbox){
                places.Add(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
                places.Add(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
                places.Add(Environment.GetEnvironmentVariable("XDG_DATA_HOME"));
                places.Add(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"));
                places.Add(Path.Combine(user,"Library","Application Support"));
            }
            containers=places.Where(p=>!String.IsNullOrWhiteSpace(p)).Distinct().ToArray();
        }
        string Place(string key,string fallback){
            string env=sandbox?null:Environment.GetEnvironmentVariable(key);
            return String.IsNullOrWhiteSpace(env)?Path.Combine(user,fallback):env;
        }
        static bool Accessible(FileSystemInfo item){
            try{return (item.Attributes&FileAttributes.ReparsePoint)==0;}
            catch(Exception){return false;}
        }
        static DirectoryInfo[] Children(string path){
            try{
                var d=new DirectoryInfo(path);
                if(d.Exists && Accessible(d))return d.GetDirectories();
            }catch(Exception){}
            return new DirectoryInfo[0];
        }
        // Labels are application names only. Reject paths, URLs, identifiers
        // resembling keys, and control characters before reaching a ledger.
        internal static string Identity(string name,out string label){
            label="";
            if(String.IsNullOrWhiteSpace(name))return null;
            name=name.Trim().TrimStart('.');
            if(name.Length==0 || name.Length>48 || !name.Any(Char.IsLetter) ||
               name.Any(c=>!Char.IsLetterOrDigit(c) && " ._+-".IndexOf(c)<0))return null;
            string raw=name.ToLowerInvariant();
            if(excluded.Contains(raw) || raw.StartsWith("sk-") || raw.StartsWith("key-") ||
               raw.StartsWith("token-") || raw.StartsWith("doubao") || raw.StartsWith("豆包") ||
               (raw.Length>=24 && raw.All(c=>Uri.IsHexDigit(c)||c=='-')))return null;
            string key=raw.Replace(" ","-").Replace("_","-");
            switch(key){
                case "claude":case "claude-code":label="Claude Code";return "claude";
                case "dsh":case "deepseek-dsh":label="DeepSeek DSH";return "dsh";
                case "minimax":case "minimax-code":case "minimax-agent":label="MiniMax Code";return "minimax";
                case "gemini":case "gemini-cli":label="Gemini CLI";return "gemini";
                case "qwen":case "qwen-code":label="Qwen Code";return "qwen";
                case "openclaw":label="OpenClaw";return key;
                case "opencode":label="OpenCode";return key;
                case "copilot":case "github-copilot":label="GitHub Copilot";return "copilot";
                case "pi":label="Pi";return key;
                case "kimi":case "kimi-cli":label="Kimi CLI";return "kimi";
            }
            if(key=="all" || key=="unknown" || key=="default")return null;
            label=Char.ToUpperInvariant(name[0])+name.Substring(1);
            return key;
        }
        void Add(string folder,string name,LogLayout layout,int depth,bool root=false){
            string label;
            var id=Identity(name,out label);
            if(id==null && layout!=LogLayout.Inbox)return;
            try{
                folder=Path.GetFullPath(folder);
                if(!visited.Add(folder))return;
                stores.Add(new Store{Folder=folder,Agent=id,Label=label,Layout=layout,Depth=depth,Root=root});
            }catch(Exception){}
        }
        void Probe(DirectoryInfo directory,bool hidden){
            if(hidden && !directory.Name.StartsWith(".",StringComparison.Ordinal))return;
            var name=directory.Name.TrimStart('.');
            string label;
            string key=Identity(name,out label);
            if(key==null || !Accessible(directory))return;
            // Respect explicit overrides for native roots and avoid backups.
            if(key=="minimax" || key=="claude" || key=="dsh"){
                if(hidden)return;
            }
            string path=directory.FullName;
            KnownApp cached;
            if(applications.TryGetValue(path,out cached) && cached.Stamp==directory.LastWriteTimeUtc.Ticks){
                foreach(var item in cached.Folders)if(visited.Add(item.Folder))stores.Add(item);
                return;
            }
            int start=stores.Count;
            foreach(string child in new[]{"usage","sessions","session-state","conversations","chats","projects"}){
                string dir=Path.Combine(path,child);
                if(Directory.Exists(dir))Add(dir,name,LogLayout.Standard,6);
            }
            foreach(string file in usageNames){
                if(File.Exists(Path.Combine(path,file))){Add(path,name,LogLayout.Standard,0,true);break;}
            }
            var logs=Path.Combine(path,"logs");
            if(Directory.Exists(logs))Add(logs,name,LogLayout.Standard,0,true);
            applications[path]=new KnownApp{Stamp=directory.LastWriteTimeUtc.Ticks,Folders=stores.Skip(start).ToArray()};
        }
        void Discover(long now){
            stores.Clear();visited.Clear();
            // Directory timestamps can be coarse on shared and removable volumes.
            if(now>=rescanAt || now+30000<rescanAt){
                applications.Clear();listings.Clear();rescanAt=now+30000;
            }
            if(applications.Count>4096)applications.Clear();
            if(listings.Count>8192)listings.Clear();
            Add(Path.Combine(Place("CLAUDE_CONFIG_DIR",".claude"),"projects"),"claude",LogLayout.Claude,8);
            Add(Path.Combine(Place("DSH_HOME",".dsh"),"sessions"),"dsh",LogLayout.Dsh,8);
            Add(Path.Combine(Place("MINIMAX_HOME",".minimax"),"v2","sessions"),"minimax",LogLayout.MiniMax,7);
            Add(Path.Combine(Place("MINIMAX_HOME",".minimax"),"sessions"),"minimax",LogLayout.MiniMax,3);
            Add(Path.Combine(user,".pi","agent","sessions"),"pi",LogLayout.Standard,4);
            Add(Path.Combine(user,".openclaw","agents"),"openclaw",LogLayout.Standard,3);
            Add(Path.Combine(user,".gemini","tmp"),"gemini",LogLayout.Gemini,3);
            Add(Place("DAFEIYU_USAGE_DIR",Path.Combine(".dafeiyu","usage")),null,LogLayout.Inbox,2);
            foreach(var dir in Children(user))Probe(dir,true);
            foreach(var parent in containers)foreach(var dir in Children(parent))Probe(dir,false);
            // Recheck application names once per poll. A new tool can become
            // visible immediately without repeating probes of unrelated apps.
            refreshAt=now+900;
        }
        static bool Allowed(Store store,FileInfo file){
            string n=file.Name.ToLowerInvariant();
            if(n.StartsWith(".") || n.Contains("backup") || n.Contains("credential") || n.Contains("secret") ||
               n=="auth.jsonl" || n=="settings.jsonl" || n=="config.jsonl")return false;
            if(store.Root)return n=="usage.jsonl" || n=="usage.ndjson" || n=="tokens.jsonl" || n=="token-usage.jsonl";
            switch(store.Layout){
                case LogLayout.MiniMax:return n=="messages.jsonl";
                case LogLayout.Dsh:return n.StartsWith("session") && (n.EndsWith(".jsonl") || n.EndsWith(".jsonl.zst") || n.EndsWith(".jsonl.zstd"));
                case LogLayout.Gemini:return file.Directory.Name=="chats" && n.StartsWith("session-") && (n.EndsWith(".json") || n.EndsWith(".jsonl"));
                case LogLayout.Claude:return n.EndsWith(".jsonl");
                default:return n.EndsWith(".jsonl") || n.EndsWith(".ndjson");
            }
        }
        static void Include(Store store,FileInfo file,List<UsageFile> files){
            if(file.Exists && Accessible(file))
                files.Add(new UsageFile{File=file,Agent=store.Agent,Label=store.Label,Layout=store.Layout});
        }
        void Collect(Store store,DirectoryInfo directory,int depth,List<UsageFile> files){
            try{
                directory.Refresh();
                if(!directory.Exists || !Accessible(directory))return;
                if(store.Root){
                    foreach(var name in usageNames)Include(store,new FileInfo(Path.Combine(directory.FullName,name)),files);
                    return;
                }
                bool openClaw=store.Agent=="openclaw" && store.Folder.EndsWith("agents",StringComparison.Ordinal);
                KnownDirectory cache;
                if(!listings.TryGetValue(directory.FullName,out cache) || cache.Stamp!=directory.LastWriteTimeUtc.Ticks){
                    var entries=directory.GetFileSystemInfos();
                    cache=new KnownDirectory{Stamp=directory.LastWriteTimeUtc.Ticks,
                        Files=entries.OfType<FileInfo>().Where(f=>Allowed(store,f)).ToArray(),
                        Children=entries.OfType<DirectoryInfo>().Where(d=>!d.Name.StartsWith(".") && !skipped.Contains(d.Name)).ToArray()};
                    listings[directory.FullName]=cache;
                }
                if(!openClaw || directory.Name=="sessions")
                    foreach(var file in cache.Files){file.Refresh();Include(store,file,files);}
                if(depth==0)return;
                foreach(var child in cache.Children){
                    if(store.Layout==LogLayout.Gemini && depth==2 && child.Name!="chats")continue;
                    if(openClaw && depth==2 && child.Name!="sessions")continue;
                    Collect(store,child,depth-1,files);
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(NotSupportedException){}
        }
        internal List<UsageFile> Find(long now){
            if(now>=refreshAt || now+900<refreshAt)Discover(now);
            var files=new List<UsageFile>();
            foreach(var store in stores){
                try{Collect(store,new DirectoryInfo(store.Folder),store.Depth,files);}
                catch(ArgumentException){}catch(NotSupportedException){}catch(IOException){}
            }
            return files;
        }
    }
}
