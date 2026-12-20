using System;
using System.IO;
using System.Windows;

partial class LiveWidget {
    void ClickStatistics(double x,double y,string hit){
        Rect r=(Rect)Get(face,"Side");
        double z=(int)Get(face,"Scale")/100.0;
        Point p=new Point(r.Left+(x+2)/z,r.Top+(y+2)/z);
        if(Is("Island")){
            Require((bool)Get(Get(win,"pop"),"IsOpen"),"island popup open");
            p=(Point)Call(Get(win,"popContent"),"ToScene",new Point(x+2,y+2));
        }else Require((bool)F("PetHit",p),"desktop receives usage click");
        W("PointAt",F("LocalPoint",p));
        Require((string)F("Hit")==hit,hit+" hit, got "+F("Hit"));
        Down(p);Up(p);Sample(.055);
    }
    object MeterRow(string id){
        foreach(var row in (Array)Get(Get(face,"Data"),"Sources"))if((string)Get(row,"Id")==id)return row;
        throw new Exception("No source "+id);
    }
    void ChangeSource(string id,double y,bool enable){
        ClickStatistics(318,y,"enable-"+id);
        WaitUntil(()=>(string)Get(face,"MeterBusy")=="" && !(bool)Get(win,"pending") &&
            (bool)Get(MeterRow(id),"Enabled")==enable,4500,"source "+id+" "+enable);
        Require(Is("SourcesOpen") && Is("Details") && (string)Get(face,"MeterError")=="","switch stays open");
    }
    void SourceMenu(){
        string a=Path.Combine(Directory.CreateDirectory(Path.Combine(dir,".claude","projects","example")).FullName,"a.jsonl");
        string d=Path.Combine(Directory.CreateDirectory(Path.Combine(dir,".dsh","sessions","one")).FullName,"session.v4.jsonl");
        Func<string,DateTime,string> response=(id,t)=>"{\"type\":\"assistant\",\"timestamp\":\""+t.ToString("o")+
            "\",\"message\":{\"id\":\""+id+"\",\"usage\":{\"input_tokens\":10,\"output_tokens\":10,\"cache_read_input_tokens\":30}}}\n";
        Func<int,DateTime,string> turn=(seq,t)=>"{\"type\":\"assistant/message\",\"seq\":"+seq+",\"time\":"+new DateTimeOffset(t).ToUnixTimeMilliseconds()+
            ",\"data\":{\"usage\":{\"inputTokens\":15,\"outputTokens\":32,\"cacheReadTokens\":3,\"totalTokens\":50}}}\n";
        var old=DateTime.UtcNow.AddDays(-1);
        File.WriteAllText(a,response("pre",old));File.WriteAllText(d,turn(1,old));
        File.WriteAllText(Path.Combine(dir,"sessions","main.jsonl"),Entry(9999900));
        W("Refresh");WaitUntil(()=>Usage==9999900 && !(bool)Get(win,"pending"),4500,"baseline");
        W("OpenIsland");Set(face,"AutoFeed",false);
        Center();Sample(4.0);ClickMenu(1,"details");
        ClickStatistics(232,27,"sources");
        Require(Is("SourcesOpen") && ((Array)Get(Get(face,"Data"),"Sources")).Length==1,"only Codex initially, never list zero-use log folders");
        Require(Usage==9999900 && (long)Get(face,"Stock")==0,"activation never backfills");
        var reply=response("new",DateTime.UtcNow);var record=turn(2,DateTime.UtcNow);
        File.AppendAllText(a,reply+reply+response("import",old));
        File.AppendAllText(d,record+record+turn(3,old));
        W("Refresh");
        WaitUntil(()=>Usage==10000000 && !(bool)Get(win,"pending"),4000,"cross-agent bowl");
        Require(((Array)Get(Get(face,"Data"),"Sources")).Length==3,"auto enroll Claude and DSH");
        ClickStatistics(130,175,"report-claude");
        Require((long)Get(Get(face,"Report"),"Lifetime")==50 && (long)Get(face,"Stock")==1,"filter never alters bowl");
        ClickStatistics(232,27,"sources");ChangeSource("claude",175,false);
        File.AppendAllText(a,response("disabled",DateTime.UtcNow));Wait(25);
        ChangeSource("claude",175,true);
        Require(Usage==10000000,"skips disabled interval");
        ClickStatistics(130,224,"report-dsh");
        Require(!Is("SourcesOpen") && (long)Get(Get(face,"Report"),"Lifetime")==50,"per-provider total");
        ClickStatistics(232,27,"sources");ClickStatistics(100,80,"report-all");
        Require((long)Get(Get(face,"Report"),"Lifetime")==10000000,"return to combined usage");
        ClickStatistics(232,27,"sources");
        var inbox=Directory.CreateDirectory(Path.Combine(dir,".dafeiyu","usage")).FullName;
        var mini=Directory.CreateDirectory(Path.Combine(dir,".minimax","v2","sessions","test")).FullName;
        string stamp=DateTime.UtcNow.ToString("o");
        string unique="Quill"+Guid.NewGuid().ToString("N").Substring(0,6);
        string extra="{\"agent\":\""+unique+"\",\"timestamp\":\""+stamp+"\",\"id\":\"response-a\",\"usage\":{\"input_tokens\":1,\"output_tokens\":2}}\n";
        string miniResponse="{\"message_id\":\"reply-a\",\"message\":{\"role\":\"assistant\",\"timestamp\":\""+stamp+"\",\"usage\":{\"input\":9,\"cacheRead\":5,\"cacheWrite\":2,\"output\":4,\"totalTokens\":20}}}\n";
        File.WriteAllText(Path.Combine(inbox,"events.jsonl"),extra+extra);
        File.WriteAllText(Path.Combine(mini,"messages.jsonl"),miniResponse+miniResponse);
        W("Refresh");WaitUntil(()=>Usage==10000023 && !(bool)Get(win,"pending"),4500,"MiniMax and unknown agent");
        Require(Is("SourcesOpen") && (long)Get(face,"TokensToNextBowl")==9999977L,"new source refresh and live barrel balance");
        ClickStatistics(244,317,"sources-next");
        ClickStatistics(112,126,"report-"+unique.ToLowerInvariant());
        Require((long)Get(Get(face,"Report"),"Lifetime")==3 && (long)Get(face,"TokensToNextBowl")==9999977L,"other agent on page two");
        ClickStatistics(232,27,"sources");ClickStatistics(122,317,"sources-prev");
        ClickStatistics(109,273,"report-minimax");
        Require((long)Get(Get(face,"Report"),"Lifetime")==20,"MiniMax reported automatically");
        ClickStatistics(337,28,"details");
        Require(Is("AtLake") && !Is("PanelOpen") && (long)Get(face,"Stock")==1,"no auto debit");
        Console.WriteLine("PASS auto-detection including MiniMax and a never-seen agent, paging, pause and resume, dedupe, combined +1 bowl, live bowl progress, no scene changes.");
    }
    const string OldSave="{\"Version\":6,\"Coins\":8000,\"HullTier\":4,\"UnlockedHull\":4}";
    void SeedRetiredSave(){
        // A pre-update settings file from a trial session must never reopen
        // that ledger, even if the old file remains in the data directory.
        File.WriteAllText(Path.Combine(dir,"island-test-v6.json"),OldSave);
        var prefs=Path.Combine(dir,"placement.txt");
        File.WriteAllLines(prefs,new[]{"82","90","0","0","7","100","1","0","0","1","0","1","0","deck","0","56","0","1"});
    }
    void UsageMenu(){
        int focusLosses=0;
        win.Deactivated+=delegate{focusLosses++;};
        var prefs=Path.Combine(dir,"placement.txt");
        var retired=Path.Combine(dir,"island-test-v6.json");
        Require((long)Get(Ledger,"Coins")==0 && (int)Get(Ledger,"HullTier")==1 &&
            !Is("AutoFeed") && !Is("MusicOn") && Is("EffectsOn"),"restore formal progress only");
        var logs=Path.Combine(dir,"sessions","menu.jsonl");
        var now=DateTime.UtcNow;
        Func<int,long,string> entry=(days,n)=>"{\"timestamp\":\""+now.AddDays(-days).ToString("o")+
            "\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"total_token_usage\":{\"total_tokens\":"+n+"}}}}\n";
        File.WriteAllText(logs,entry(18,3000000)+entry(4,7000000)+entry(0,29000000));
        W("Refresh");WaitUntil(()=>Usage==29000000 && !(bool)Get(win,"pending"),3500,"three log dates");
        int screens=0;
        foreach(int scale in new[]{60,80,100}){
            Set(face,"Scale",scale);Set(face,"Mini",false);W("Resize",true);
            W("OpenIsland");
            if(scale==60){
                Set(face,"AutoFeed",true);Require((bool)F("DineOnDeck"),"paid cast");
                Set(face,"AutoFeed",false);
            }
            Sample(3.5);
            foreach(string mode in new[]{"deck","stern","cabin","pet","mini"}){
                if(mode=="stern" || mode=="cabin"){
                    Set(Ledger,"HullTier",mode=="stern"?1:2);
                    Set(Ledger,"UnlockedHull",2);W("OpenCabin");
                }
                if(mode=="pet")W("LeaveIsland");
                if(mode=="mini")W("Action","mini");
                if(mode!="deck")F("Play",mode=="cabin" || mode=="mini"?"dictionary":"nap");
                Center();Sample(4.8);
                var origin=(Point)Get(win,"ScenePosition");
                var start=Get(face,"CurrentCastStart");
                var deadline=Get(Ledger,"Next");
                var stock=Get(face,"Stock");
                var activity=Get(face,"CurrentAction");
                ClickMenu(1,"details");
                Require(Is("Details") && !Is("QuickOpen") && Is("PanelClear") && !Is("HoldingBowl"),
                    "first tier, no overlap or food drag "+mode+" "+scale);
                Require(Is("AtLake")==(mode=="deck") && Is("InCabin")==(mode=="stern" || mode=="cabin") &&
                    Is("Mini")==(mode=="mini"),"same scene "+mode);
                foreach(int days in new[]{1,7,30}){
                    ClickStatistics(days==1?53:days==7?123:193,66,days.ToString());
                    Require(Is("Details") && (int)Get(face,"Days")==days,"period stays open");
                    var sum=Call(Get(face,"Data"),"Sum",days);
                    Require((long)Get(sum,"total_tokens")==Usage-(days==1?7000000:days==7?3000000:0),"period data "+days);
                }
                ClickStatistics(164,175,"chart");
                Require(Is("Details"),"inspecting chart keeps it open");
                long updated=Usage+200;
                File.AppendAllText(logs,entry(0,updated));
                // Model losing focus to a floating window, then clicking
                // refresh before the old tray-dismiss timeout has elapsed.
                var delayedClose=(System.Windows.Threading.DispatcherTimer)Get(win,"dismiss");
                delayedClose.Start();
                ClickStatistics(337,320,"refresh");
                Require(!delayedClose.IsEnabled,"refresh cancels a previous focus-loss timeout");
                WaitUntil(()=>Usage==updated && !(bool)Get(win,"pending"),3500,"refresh in "+mode);
                Sample(.11);
                Require(Is("Details") && !Is("LayoutPending"),"in-place refresh "+mode+" x"+scale+
                    " details="+Is("Details")+" layout="+Is("LayoutPending")+" active="+win.IsActive+
                    " losses="+focusLosses+" stage="+Get(face,"Stage")+" source="+Get(face,"SideSource"));
                ClickStatistics(337,28,"details");
                Require(!Is("PanelOpen") && !Is("HoldingBowl"),"close panel");
                Require(stock.Equals(Get(face,"Stock")) && deadline.Equals(Get(Ledger,"Next")) &&
                    start.Equals(Get(face,"CurrentCastStart")) && activity.Equals(Get(face,"CurrentAction")),
                    "opening statistics preserves cast, meal and animation "+mode);
                Require((origin-(Point)Get(win,"ScenePosition")).Length<1.1,"stage stationary "+mode);
                if(mode!="deck"){
                    Require(Is("Reading") || Is("Napping"),"still reading or sleeping");
                    var head=Joint("Head");Down(head);Up(head);Sample(2.5);
                    Require(!Is("InMotion"),"personal tap closes book or wakes pet "+mode);
                }
                screens++;
            }
        }
        Require(File.ReadAllLines(prefs)[6]=="0" && File.ReadAllText(retired)==OldSave,"retired flag cleared and old file untouched");
        Console.WriteLine("PASS {0} stage/scale combinations, first-tier usage, 45 period clicks, chart, live refresh, close, original stage and gesture, old trial flag ignored.",screens);
    }
}
