using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Globalization;
using System.Collections.Generic;

namespace Pulse {
    partial class Face : FrameworkElement {
        const string White="FFF8E9", Muted="C4D5E8", Aqua="90ECE1", Blue="94CEFF", Purple="CABFFF";
        public const double W=366,H=344,SmallW=184,SmallH=171;
        public bool Mini, Pinned;
        public int Days=1;
        public Snapshot Data;
        public bool Failed;
        public Action<string> Command;
        public string Overlay="";
        public Point Hover=new Point(-1,-1);
        // No display controls. Preserve an existing desktop placement on load.
        public int Scale=100;
        public bool FishLeft;
        DrawingContext g;
        static readonly CultureInfo culture=CultureInfo.GetCultureInfo("zh-CN");
        static readonly Dictionary<string,Brush> palette=new Dictionary<string,Brush>();
#if !PORTABLE
        internal static readonly string UiFamily=Fonts.SystemFontFamilies
            .Where(f=>f.FamilyNames.Values.Contains("简圆") || f.Source=="JianYuan")
            .Select(f=>f.Source).FirstOrDefault()??"YouYuan";
#endif
        static readonly Typeface regular=Font(FontWeights.Normal), medium=Font(FontWeights.SemiBold),
            cn=regular, bold=Font(FontWeights.Bold);
        static Typeface Font(FontWeight w) {
#if PORTABLE
            return new Typeface(w);
#else
            return new Typeface(new FontFamily(UiFamily+", Microsoft YaHei UI, Segoe UI Symbol"),FontStyles.Normal,w,FontStretches.Normal);
#endif
        }
        static Color C(string s) { return (Color)ColorConverter.ConvertFromString("#"+s); }
        static Brush B(string s) {
            Brush b;
            if (!palette.TryGetValue(s,out b)) {
                b=new SolidColorBrush(C(s)); b.Freeze(); palette[s]=b;
            }
            return b;
        }
        static LinearGradientBrush Grad(string a,string b,double x=0,double y=1) {
            return new LinearGradientBrush(C(a),C(b),new Point(0,0),new Point(x,y));
        }
        static Pen Stroke(Brush b,double w) {
            return new Pen(b,w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        }
        void Rule(double x,double y,double x2,double y2,string color,double w=1) {
            g.DrawLine(Stroke(B(color),w),new Point(x,y),new Point(x2,y2));
        }
        void Box(double x,double y,double w,double h,double r,Brush fill,string outline=null) {
            g.DrawRoundedRectangle(fill,outline==null ? null : new Pen(B(outline),1),new Rect(x,y,w,h),r,r);
        }
        void Dot(double x,double y,double radius,string color) {
            g.DrawEllipse(B(color),null,new Point(x,y),radius,radius);
        }
        void Glow(double x,double y,double rx,double ry,string color) {
            g.DrawEllipse(new RadialGradientBrush(C(color),C("00"+color.Substring(color.Length-6))),null,new Point(x,y),rx,ry);
        }
        // Some rounded Windows typefaces contain 1-bit bitmap strikes at UI
        // sizes. Cache their outlines to keep text smooth on transparent WPF windows.
        sealed class LabelOutline {
            public double Width;
            public Geometry Path;
        }
        readonly Dictionary<Tuple<string,double,Typeface>,LabelOutline> labelsBySize=
            new Dictionary<Tuple<string,double,Typeface>,LabelOutline>();
        LabelOutline Label(string t,double size,Typeface font) {
            var key=Tuple.Create(t,size,font??regular);
            LabelOutline label;
            if(!labelsBySize.TryGetValue(key,out label)){
                var ft=new FormattedText(t,culture,FlowDirection.LeftToRight,key.Item3,size,B(White),1);
                label=new LabelOutline{Width=ft.Width,Path=ft.BuildGeometry(new Point(0,-ft.Height/2))};
                label.Path.Freeze();
                if(labelsBySize.Count>=384)labelsBySize.Clear();
                labelsBySize.Add(key,label);
            }
            return label;
        }
        void FitLabel(string t,double x,double y,double size,double available,string color,Typeface font,double align=0){
            var label=Label(t,size,font);
            Text(t,x,y,label.Width>available?size*available/label.Width:size,color,font,align);
        }
        double Text(string t,double x,double y,double size,string color,Typeface font=null,double align=0) {
            if(String.IsNullOrEmpty(t))return 0;
            var label=Label(t,size,font);
            g.PushTransform(new TranslateTransform(x-label.Width*align,y));
            var ink=B(color);
            double weight=font==bold?.25:font==medium?.19:.20;
            g.DrawGeometry(ink,size<=18?Stroke(ink,weight):null,label.Path);
            g.Pop();
            return label.Width;
        }
        void Shape(string path,string color,double thickness=1.45) {
            g.DrawGeometry(null,Stroke(B(color),thickness),Geometry.Parse(path));
        }
        public static string Short(long n,bool big=false) {
            if(n<1000) return n.ToString();
            double a=n;
            int i=0;
            while(a>=999.995 && i<4) { a/=1000; i++; }
            return a.ToString(big?"0.00":a>=100?"0.0":"0.00",CultureInfo.InvariantCulture)+" KMBT"[i];
        }
        static string Exact(long n) { return n.ToString("N0",CultureInfo.InvariantCulture); }
        public void Invalidate() { InvalidateVisual(); }
        public double Wide { get {return Island?(CompactStage?RoomWidth:488):Details?W:Mini?SmallW:RoomWidth;} }
        public double High { get {return Island?(CompactStage?RoomHeight:422):Details?H:Mini?SmallH:PetHeight;} }
        WindowLimit Limit {
            get {
                if(Report==null || Report.Quota==null) return null;
                return Report.Quota.Available(Report.Now).OrderByDescending(l=>l.window_minutes??0).FirstOrDefault();
            }
        }
        void Base() {
            Paper(new Rect(2,2,W-4,H-5),23);
        }
        string StatusColor {
            get { return Report==null || Failed || Report.Errors>0 ? UiRed: Report.Files==0 ? UiSoft:UiSea; }
        }
        static readonly int[] periods={1,7,30};
        static readonly string[] periodNames={"今日","近 7 天","近 30 天"};
        static Rect PeriodTab(int index){return new Rect(19+70*index,52,68,29);}
        void Header(string hit){
            double title=Text("Token 用量",22,28,17,UiInk,bold);
            Dot(31+title,28,3.33,StatusColor);
            SourceLabel(hit);
            UiClose(337,28,hit=="details");
        }
        void Hero(Usage total,string hit) {
            for(int i=0;i<periods.Length;i++)
                UiTab(PeriodTab(i),periodNames[i],Days==periods[i],hit==periods[i].ToString());
            var value=Data==null?"—":Short(total.total_tokens,true);
            double numberSize=value.Length>7?34:40;
            double last=20+Text(value,20,108,numberSize,UiInk,medium);
            Text("Token",last+9,115,14,UiSoft,medium);
            Ring(293,96,43,total);
        }
        void Ring(double x,double y,double r,Usage total) {
            var limit=Limit;
            bool cache=limit==null && total.input_tokens>0;
            double remain=cache?100.0*total.cached_input_tokens/total.input_tokens:limit==null?0:limit.Remaining();
            bool warn=remain<=15 && limit!=null;
            string bright=warn?UiRed:UiSea;
            Plate(12,new Rect(x-r-6,y-r-6,2*r+12,2*r+12));
            r*=.78;
            int steps=48;
            for(int i=0;i<steps;i++){
                double a=2*Math.PI*i/steps,dx=Math.Sin(a),dy=-Math.Cos(a);
                bool lit=i<Math.Round(steps*remain/100);
                double inner=r-(i%4==0?5.59:3.93);
                g.DrawLine(Stroke(B(lit?bright:"D5C9B7"),2.1),
                    new Point(x+dx*inner,y+dy*inner),new Point(x+dx*r,y+dy*r));
            }
            string pct=limit==null && !cache?"—":Math.Round(remain).ToString()+"%";
            {
                Text(pct,x,y-8,pct.Length>3?18:20,UiInk,medium,.5);
                string label=cache?"缓存占比":limit==null?"暂无数据":limit.Title()+"剩余";
                Text(label,x,y+10.7,label.Length>4?9.68:11.3,limit==null?UiSoft:bright,cn,.5);
            }
        }
        void Breakdown(Usage total,string hit) {
            long[] amounts={total.input_tokens-total.cached_input_tokens,total.cached_input_tokens,total.output_tokens};
            string[] names={"普通输入","缓存读取","输出"}, colors={UiBlue,UiSea,UiLilac};
            for (int i=0;i<3;i++) {
                int x=23+i*115;
                if(i>0) Rule(x-17,246,x-17,279,"77A9987B");
                Dot(x+3,249,3,colors[i]);
                Text(names[i],x+13,249,13,UiSoft,medium);
                Text(Data==null?"—":Short(amounts[i]),x-1,272,19,UiInk,medium);
            }
        }
        void Footer() {
            UiDivider(22,299.5,344);
            var quota=Limit;
            DateTime? reset=quota==null?null:quota.Reset();
            string date=reset.HasValue ? (MoreSources?"Codex ":"")+reset.Value.ToString("M/d HH:mm")+" 重置":"本地统计";
            var source=SelectedSource;
            if(source!=null && source.Id!="codex" && SourceStatus(source)!="")date=SourceStatus(source);
            Emblem(Symbol.Clock,29,319.5,16.3);
            Text(date,42,319.5,12.5,UiSoft,cn);
            string sync=Failed?"读取失败":Report==null?"正在读取":Report.Errors>0?"部分缺失":
                source!=null && !source.Enabled?(source.LastEvent>0?"历史用量已保留":"在用量来源中开启"):
                Report.Files==0?"暂无日志":Report.Now.ToString("HH:mm:ss")+" 更新";
            Text(sync,322,319.5,12.5,Failed || (Report!=null && Report.Errors>0) ? StatusColor:UiSoft,cn,1);
            Emblem(Symbol.Refresh,337,319.5,Hit()=="refresh"?19:16.85);
        }
        void Chart(Usage[] series,bool inspect) {
            double x=23, w=320, top=151, y=207, h=y-top;
            bool day=Days==1;
            int n=series.Length;
            double step=w/(day?n:n-1);
            int last=day && Data!=null?Data.Now.Hour*2+Data.Now.Minute/30:n-1;
            double peak=Math.Max(1,series.Max(u=>u.total_tokens));
            int cuts=day?4:Days==7?6:4;
            for (int j=0;j<=cuts;j++) {
                int ix=(int)Math.Round((day?n:n-1)*j/(double)cuts);
                double tx=x+ix*step;
                string tick=day?(ix/2).ToString("00")+":00":(Data==null?DateTime.Now:Data.Now).Date.AddDays(1-Days+ix).ToString("M/d");
                Text(tick,tx,221,12,UiSoft,medium,j==0?0:j==cuts?1:.5);
                Rule(tx,top,tx,y,"3F9B8972");
            }
            for(int j=0;j<=2;j++) {
                var pen=new Pen(B(j==2?"6EB2A38D":"44B2A38D"),.85);
                if(j<2) pen.DashStyle=new DashStyle(new double[]{3,4},0);
                g.DrawLine(pen,new Point(x,top+h*j/2),new Point(x+w,top+h*j/2));
            }
            if(Data==null) return;
            Func<int,Point> pt=i=>new Point(x+step*(i+(day?.5:0)),y-h*series[i].total_tokens/peak);
            var curve=new PathFigure{StartPoint=day?new Point(x,pt(0).Y):pt(0),IsClosed=false};
            if(day) curve.Segments.Add(new LineSegment(pt(0),true));
            for(int i=1;i<=last;i++) {
                Point l=pt(i-1),r=pt(i);
                // Horizontal tangents at extrema prevent the spline overshooting zero.
                double dl=i>1?l.Y-pt(i-2).Y:0, dr=i<last?pt(i+1).Y-r.Y:0, diff=r.Y-l.Y;
                double ml=dl*diff>0?2*dl*diff/(dl+diff):0, mr=dr*diff>0?2*dr*diff/(dr+diff):0;
                curve.Segments.Add(new BezierSegment(new Point(l.X+step/3,l.Y+ml/3),new Point(r.X-step/3,r.Y-mr/3),r,true));
            }
            var path=new PathGeometry(new[]{curve});
            var area=curve.Clone();
            Point end=pt(last);
            area.Segments.Add(new LineSegment(new Point(end.X,y),false));
            area.Segments.Add(new LineSegment(new Point(x,y),false)); area.IsClosed=true;
            var fill=Grad("7C83B8AB","0E83B8AB");
            g.DrawGeometry(fill,null,new PathGeometry(new[]{area}));
            g.DrawGeometry(null,Stroke(B(UiSea),2.12),path);
            Dot(end.X,end.Y,4.2,UiInk);Dot(end.X,end.Y,3,"F7C77B");
            if(!inspect) return;
            int idx=Math.Max(0,Math.Min(last,(int)Math.Round((Hover.X-x)/step-(day?.5:0))));
            var p=pt(idx);
            Rule(p.X,top,p.X,y,"A25B716D");
            Dot(p.X,p.Y,4.3,UiSea); Dot(p.X,p.Y,2.7,UiSun);
            string date=day?Data.Now.Date.AddMinutes(30*idx).ToString("HH:mm")+" – "+Data.Now.Date.AddMinutes(30*idx+30).ToString("HH:mm"):
                Data.Now.Date.AddDays(idx+1-Days).ToString("M/d");
            Bubble(date+"   "+Exact(series[idx].total_tokens),p.X,208);
        }
        void Bubble(string text,double x,double y) {
            var ft=new FormattedText(text,culture,FlowDirection.LeftToRight,medium,12.5,B(UiInk),VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double w=ft.Width+23;
            x=Math.Max(8,Math.Min((Details?W:Wide)-w-8,x-w/2));
            Plate(1,new Rect(x,y,w,29),13.6);
            Text(text,x+w/2,y+14.5,12.5,UiInk,medium,.5);
        }
        protected override void OnRender(DrawingContext context) {
            g=context;
            g.PushClip(new RectangleGeometry(Stage));
            g.PushTransform(new TranslateTransform(Stage.X,Stage.Y));
            bool switching=Switching;
            if(switching)DrawSwitch();
            else {
                if(shiftPose!=null)FreeShift();
                if(Island){DrawIsland();if(Travelling)ReturnButton();}
                else Pet(Hit());
                if(AtLake && !Returning && !ToolsOpen)SceneShortcut(true);
            }
            if(bucketMenu)DrawRicePanel();
            if(AtLake && !Returning)DrawBucketDrag();
            if(!Carried && !EdgeSheltered && !Travelling){
                if(switching)g.PushOpacity(Ramp(Now-shiftStart,shiftToPet?.11:0,shiftToPet?.27:.18));
                CornerButton();
                if(switching)g.Pop();
            }
            g.Pop();g.Pop();
            if(!SeparatePanel)PaintSide();
        }
        void Statistics(){
            string hit=Hit();
            if(SourcesOpen && MoreSources){SourcePage(hit);return;}
            var total=Report==null?new Usage():Report.Sum(Days);
            Base();Header(hit);
            Hero(total,hit);Breakdown(total,hit);Footer();
            if(Report!=null)Chart(Report.Series(Days),hit=="chart");
            Hints(hit,total);
        }
        void Hints(string hit,Usage total) {
            if(hit=="refresh") Bubble("立即刷新",304,267);
            if(Data==null) return;
            if(hit=="total") Bubble(Exact(total.total_tokens)+" tokens · 含缓存",130,135);
            if(hit=="status") Bubble(Failed?"读取失败，显示上次结果":SelectedSource!=null && !SelectedSource.Enabled?
                SourceStatus(SelectedSource):Report.Files==0?"未找到本地会话日志":"本地统计 · "+Report.Files+" 份日志"+(Report.Errors>0?" · 部分记录读取失败":""),110,46);
            if(hit=="quota") {
                if(Limit==null) Bubble(total.input_tokens>0?"缓存读取量占总输入量的比例":"暂无有效额度记录",264,143);
                else {
                    int row=0;
                    foreach (var l in Report.Quota.Available(Report.Now)) {
                        string reset=l.Reset().HasValue?"  ·  "+l.Reset().Value.ToString("M/d HH:mm")+" 重置":"";
                        Bubble(l.Title()+"剩余 "+l.Remaining().ToString("0.#")+"%"+reset,262,143+row++*31);
                    }
                    Bubble("Codex 额度 "+Report.QuotaAt.ToString("M/d HH:mm"),262,143+row*31);
                }
            }
            if(hit=="input") Bubble("未缓存输入  "+Exact(total.input_tokens-total.cached_input_tokens),80,200);
            if(hit=="cache") Bubble("缓存占输入 "+(total.input_tokens==0?"0":(100.0*total.cached_input_tokens/total.input_tokens).ToString("0.0"))+"%  ·  "+Exact(total.cached_input_tokens),183,200);
            if(hit=="output") Bubble("输出  "+Exact(total.output_tokens),291,200);
        }
        static readonly string[] settings={"pin","mini","hide","exit"};
        static readonly Symbol[] settingIcons={Symbol.Pin,Symbol.Mini,Symbol.Hide,Symbol.Power};
        string[] Options {get{return new[]{Pinned?"取消置顶":"窗口置顶","迷你模式","隐藏到托盘","退出挂件"};}}
        const double ItemHeight=30;
        Rect MenuRect {get{return new Rect(Wide-167,9,156,12+settings.Length*ItemHeight);}}
        void Menu() {
            var r=MenuRect;
            Paper(r,16);
            string hit=Hit();
            var labels=Options;
            for(int i=0;i<settings.Length;i++){
                double ty=r.Y+6+(i+.5)*ItemHeight;
                bool hot=hit=="item"+i;
                if(hot)Inlay(new Rect(r.X+6,ty-ItemHeight/2+1,r.Width-12,ItemHeight-2),false,true);
                string ink=settings[i]=="exit"?UiRed:hot?UiSea:UiInk;
                Emblem(settingIcons[i],r.X+20.1,ty,18.9);
                Text(labels[i],r.X+36,ty,13.5,ink,medium);
                if(settings[i]=="mini")Switch(r.Right-44,ty-8,Mini);
                if(i==1)UiDivider(r.X+36,ty+ItemHeight*.5,r.Right-13);
            }
        }
        public string Hit() {
            double x=Hover.X,y=Hover.Y;
            if(x<0 || y<0) return "";
            if(!Details){
                if(Overlay!="") {
                    var r=MenuRect;
                    int i=(int)Math.Floor((y-r.Top-6)/ItemHeight);
                    if(r.Contains(Hover) && i>=0 && i<settings.Length)return "item"+i;
                    return "back";
                }
                if(Island)return IslandHit();
                return QuickHit();
            }
            if(x>=W || y>=H)return "";
            string command=SourceHit();
            if(SourcesOpen || command!="")return command;
            if(y<47)return x>=312?"details":x<165?"status":"";
            for(int i=0;i<periods.Length;i++)if(PeriodTab(i).Contains(Hover))return periods[i].ToString();
            if(y<145 && x>=240)return "quota";
            if(y>=85 && y<135 && x<225) return "total";
            if(y>=145 && y<=227 && x>=16 && x<=350) return "chart";
            if(y>=233 && y<=291) return x<120?"input":x<235?"cache":"output";
            return y>=300 && x>210?"refresh":"";
        }
        public bool Clickable(string hit) {
            return ToolsOpen || hit=="quick" || hit=="house" || hit=="details" || hit=="menu" || hit=="refresh" ||
                (Details && (hit=="sources" || hit=="sources-prev" || hit=="sources-next" || hit.StartsWith("enable-") || hit.StartsWith("report-"))) ||
                hit=="1" || hit=="7" || hit=="30" || hit.StartsWith("item");
        }
        public void Select(string hit) {
            if(hit!="back" && !Clickable(hit))return;
            if(Details && SetFilter(hit))return;
            QuickOpen=false;
            if(hit.StartsWith("item")) {
                int i;
                if(Overlay!="menu" || !int.TryParse(hit.Substring(4),out i) || i<0 || i>=settings.Length)return;
                hit=settings[i];
            }
            if(Overlay=="menu" && hit=="mini"){if(Command!=null)Command(hit);Invalidate();return;}
            Overlay=hit=="menu"?hit:"";
            if(Overlay=="" && Command!=null) Command(hit);
            Invalidate();
        }
    }
}
