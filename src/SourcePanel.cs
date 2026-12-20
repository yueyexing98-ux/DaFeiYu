using System;
using System.Linq;
using System.Windows;
using System.Globalization;

namespace Pulse {
    partial class Face {
        internal bool SourcesOpen;
        internal string MeterBusy="",MeterError="";
        string filter="";
        internal Snapshot Report {get{return Data==null?null:Data.Report(filter);}}
        bool MoreSources {get{return Data!=null && Data.Sources!=null;}}
        SourceReport SelectedSource {
            get{
                if(MoreSources)foreach(var row in Data.Sources)if(row.Id==filter)return row;
                return null;
            }
        }
        const int PerSourcePage=4;
        int sourcePage,sourceDays;
        Snapshot listed;
        sealed class SourceLine {
            internal SourceReport Item;
            internal long Total;
        }
        SourceLine[] lines=new SourceLine[0];
        long aggregate;
        int SourcePages {get{return Math.Max(1,(lines.Length+PerSourcePage-1)/PerSourcePage);}}
        void RefreshLines(){
            if(Data==listed && Days==sourceDays)return;
            listed=Data;sourceDays=Days;
            aggregate=Data.Sum(Days).total_tokens;
            // Keep old pauses reachable, but never fill the page with unused
            // applications, stale accounts or installed clients with no usage.
            lines=Data.Sources.Select(row=>new SourceLine{Item=row,Total=row.Data.Sum(Days).total_tokens})
                .Where(x=>x.Total>0 || !x.Item.Enabled || x.Item.Id==filter)
                .OrderByDescending(x=>x.Total).ThenBy(x=>x.Item.Name,StringComparer.OrdinalIgnoreCase).ToArray();
            sourcePage=Math.Max(0,Math.Min(sourcePage,SourcePages-1));
        }
        static readonly Rect SourceButton=new Rect(169,13,141,29);
        static readonly Rect AllUsage=new Rect(17,51,332,48);
        static Rect SourceRow(int index){return new Rect(17,103+index*49,332,47);}
        static readonly Rect OlderSources=new Rect(97,300,50,34),NewerSources=new Rect(219,300,50,34);
        string SourceHit(){
            if(!MoreSources)return "";
            if(!SourcesOpen)return SourceButton.Contains(Hover)?"sources":"";
            if(Hover.Y<46)return Hover.X>=312?"details":Hover.X<157?"sources":"";
            if(AllUsage.Contains(Hover))return "report-all";
            RefreshLines();
            if(sourcePage>0 && OlderSources.Contains(Hover))return "sources-prev";
            if(sourcePage+1<SourcePages && NewerSources.Contains(Hover))return "sources-next";
            for(int i=0;i<PerSourcePage;i++){
                int index=i+sourcePage*PerSourcePage;
                if(index>=lines.Length || !SourceRow(i).Contains(Hover))continue;
                var item=lines[index].Item;
                if(item.Id!="codex" && Hover.X>=290)return item.Protected || MeterBusy!=""?"":"enable-"+item.Id;
                return "report-"+item.Id;
            }
            return "";
        }
        void SourceLabel(string hit){
            if(!MoreSources)return;
            var source=SelectedSource;
            Inlay(SourceButton,false,hit=="sources");
            FitLabel(source==null?"全部来源":CompactLabel(source.Name,16),232,27,13.35,108,UiSea,medium,.5);
            Emblem(Symbol.Down,294,27,14);
        }
        static string CompactLabel(string value,int limit){
            return value.Length>limit?value.Substring(0,limit-1)+"…":value;
        }
        bool SetFilter(string key){
            if(!MoreSources)return false;
            if(key=="sources"){
                SourcesOpen=!SourcesOpen;listed=null;sourcePage=0;
                if(SourcesOpen){
                    RefreshLines();
                    int selected=Array.FindIndex(lines,x=>x.Item.Id==filter);
                    if(selected>=0)sourcePage=selected/PerSourcePage;
                }
            }else if(SourcesOpen && (key=="sources-prev" || key=="sources-next")){
                sourcePage=Math.Max(0,Math.Min(SourcePages-1,sourcePage+(key=="sources-next"?1:-1)));
            }else if(SourcesOpen && key.StartsWith("report-")){
                filter=key=="report-all"?"":key.Substring(7);
                SourcesOpen=false;listed=null;
            }else return false;
            Hover=new Point(-1,-1);PanelDirty=true;WakeUI();return true;
        }
        string SourceStatus(SourceReport row){
            if(row.Protected)return "数据异常，已保护";
            if(MeterBusy==row.Id)return "更新中";
            if(MeterError==row.Id)return "保存失败";
            if(!row.Enabled)return "已暂停";
            if(row.Data.Errors>0)return "部分记录未读到";
            return "";
        }
        void SourcePage(string hit){
            RefreshLines();Base();
            Emblem(Symbol.Left,30,28,16.2);
            Text("用量来源",47,28,16.4,hit=="sources"?UiSea:UiInk,bold);
            Text(periodNames[Array.IndexOf(periods,Days)],300,28,12.3,UiSoft,medium,1);
            UiClose(337,28,hit=="details");
            Inlay(AllUsage,filter=="",hit=="report-all");
            if(filter=="")Emblem(Symbol.Check,36,75,15);
            Text("全部来源",49,75,14,filter==""?UiRust:UiInk,bold);
            FitLabel(Exact(aggregate),281,75,17,149,UiInk,bold,1);
            Text("Token",331,75.5,12,UiSoft,medium,1);
            if(lines.Length==0){
                QuickIcon("details",183,165);
                Text(Data.Errors>0?"部分记录未读到":"等待新的用量记录",183,199,13.5,UiSoft,medium,.5);
            }
            for(int i=0;i<PerSourcePage;i++){
                int index=i+sourcePage*PerSourcePage;
                if(index>=lines.Length)break;
                var entry=lines[index];var row=entry.Item;
                var bounds=SourceRow(i);
                bool active=row.Id==filter;
                bool hot=hit=="report-"+row.Id || hit=="enable-"+row.Id;
                if(active || hot)Inlay(bounds,active,hot);
                else if(i>0)UiDivider(28,bounds.Top-1,336);
                if(active)Emblem(Symbol.Check,34,bounds.Top+17,13.2);
                string ink=active?UiRust:UiInk;
                FitLabel(CompactLabel(row.Name,22),46,bounds.Top+16,13.7,132,ink,bold);
                FitLabel(Exact(entry.Total),281,bounds.Top+16,14.1,95,ink,medium,1);
                double ratio=aggregate>0?(double)entry.Total/aggregate:0;
                string state=SourceStatus(row);
                if(state==""){
                    Meter(47,bounds.Top+31,158,4.4,ratio,active?UiRust:UiSea);
                    string share=ratio>0 && ratio<.001?"<0.1%":(100*ratio).ToString("0.#",CultureInfo.InvariantCulture)+"%";
                    Text(share,281,bounds.Top+33,10.6,UiSoft,medium,1);
                }else Text(state,47,bounds.Top+33,10.7,row.Enabled?UiRed:UiSoft,medium);
                if(row.Id=="codex")Text("自动",316,bounds.Top+23,11.5,UiSea,medium,.5);
                else Switch(301,bounds.Top+15,row.Enabled);
            }
            if(SourcePages>1){
                if(sourcePage>0)Stud(122,317,24,Symbol.Left,hit=="sources-prev");
                if(sourcePage+1<SourcePages)Stud(244,317,24,Symbol.Right,hit=="sources-next");
                Text((sourcePage+1)+" / "+SourcePages,183,317,12.3,UiSoft,medium,.5);
            }else if(lines.Length>0){
                Text("自动识别  ·  "+lines.Length+" 个来源",183,317,11.6,UiSoft,medium,.5);
            }
        }
    }
}
