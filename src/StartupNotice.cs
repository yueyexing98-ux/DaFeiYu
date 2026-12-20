using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    // The reminder is a per-user preference, independent of the game save,
    // the last scene and the lifetime of any one desktop window.
    sealed class StartupNotice {
        internal const string AuthorUrl="https://space.bilibili.com/1668680184?spm_id_from=333.1007.0.0";
        internal const string ProjectUrl="https://github.com/yueyexing98-ux/DaFeiYu";
        internal const string Title="大肥鱼干饭记";
        internal const string Intro="免费使用，源码已在 GitHub 公开。";
        internal static readonly string Rice="每用 "+(Snapshot.Capacity/10000).ToString("N0",CultureInfo.InvariantCulture)+" 万 Token，攒一碗白米饭。";
        internal static readonly string Fishing="点右下角「去钓鱼」，每碗钓 "+(Fishery.Duration/TimeSpan.TicksPerMinute)+" 分钟。";
        internal const string Feed="默认自动吃饭，也可长按饭桶拖饭投喂。";
        internal const string Trade="点鱼筐卖鱼，用金币换鱼竿、换船。";
        internal const string Terms="欢迎分享、学习和二创，禁止商用。";
        internal const string Credit="发布二创时，请注明原作者「星月夜Shy」。";
        internal const string Paid="如果你花钱买了这款挂件，方便的话，";
        internal const string Contact="请在 B 站私信告诉我购买渠道。谢谢你！";
        internal static readonly string Description=Intro+Rice+Fishing+Feed+Trade+Terms+Credit+Paid+Contact;
        internal const int Author=0,Project=1,Skip=2,Done=3,Close=4;
        internal static readonly string[] Labels={"星月夜Shy 的 B 站","GitHub 仓库","不再提醒","我知道了","关闭"};
        internal const double Width=404,Height=446;
        internal const double LinksY=Height-114,ActionsY=Height-58;
        internal static readonly Rect[] Targets={
            new Rect(26,LinksY,171,39),new Rect(207,LinksY,171,39),
            new Rect(23,ActionsY,116,40),new Rect(259,ActionsY,119,40),new Rect(347,15,40,40)
        };
        internal int Hover=-1,Focus=-1;
        internal bool Muted;
        internal string Error;
        static string Flag {get{return Path.Combine(UsageReader.Local,"startup-notice.off");}}
        internal static bool Enabled {get{return !File.Exists(Flag);}}

        internal void Toggle(bool mute){
            try{
                if(mute){
                    Directory.CreateDirectory(UsageReader.Local);
                    using(File.Open(Flag,FileMode.OpenOrCreate,FileAccess.Write,FileShare.Read)){}
                }else if(Muted)File.Delete(Flag);
                Error=null;
            }catch(IOException){Error="未能保存，请检查数据目录的写入权限";}
            catch(UnauthorizedAccessException){Error="未能保存，请检查数据目录的写入权限";}
            Muted=!Enabled;
        }
        // Only these two baked-in destinations can leave the app. A missing
        // browser must never prevent the user closing the reminder.
        internal void Visit(int action,Action<string> open){
            if(action!=Author && action!=Project)return;
            try{open(action==Author?AuthorUrl:ProjectUrl);Error=null;}
            catch(Exception){
                Error="请访问 "+(action==Author?"space.bilibili.com/1668680184":"github.com/yueyexing98-ux/DaFeiYu");
            }
        }
        internal static void Browse(string url){
            using(Process.Start(new ProcessStartInfo(url){UseShellExecute=true})){}
        }
        internal static Rect Placement(Rect area,Rect widget){
            double scale=Math.Min(1,Math.Min(area.Width/Width,area.Height/Height));
            double w=Width*scale,h=Height*scale;
            double x=widget.Left-w-14;
            if(x<area.Left)x=widget.Right+14;
            if(x+w>area.Right)x=area.Left+(area.Width-w)/2;
            double y=widget.Top+(widget.Height-h)/2;
            return new Rect(Math.Max(area.Left,Math.Min(area.Right-w,x)),
                            Math.Max(area.Top,Math.Min(area.Bottom-h,y)),w,h);
        }
    }

    partial class Widget {
        NoticeWindow notice;
        bool noticePending;
        internal void EnableStartupNotice(){
            noticePending=StartupNotice.Enabled;
            ShowStartupNotice();
        }
        void ShowStartupNotice(){
            if(!noticePending || !IsVisible || notice!=null)return;
            noticePending=false;
            var box=StartupNotice.Placement(WorkArea(),new Rect(Left,Top,Width,Height));
#if PORTABLE
            notice=new NoticeWindow(face,box,dpi);
#else
            notice=new NoticeWindow(face,box);
#endif
            notice.Closed+=(s,e)=>notice=null;
#if PORTABLE
            notice.Show(window);
#else
            notice.Owner=this;
            notice.Show();
#endif
        }
        void HideStartupNotice(){
            if(notice!=null && notice.IsVisible)notice.Close();
        }
    }

    partial class Face {
        DrawingGroup welcomePortrait;
        void WelcomePortrait(){
            var center=new Point(58,49);
            g.DrawEllipse(Grad("B7DBDE","E5F1DE"),Stroke(B(UiSea),1.35),center,31,31);
            g.PushClip(new EllipseGeometry(center,30.3,30.3));
            Dot(74,39,8,"FFF1BB");
            Rule(28,60,86,60,"87BBB7",11);
            Rule(29,57,47,57,"FFF9DA",1.3);
            Rule(70,61,88,61,"D5F4E9",1.2);
            var pose=FrontIdle(1.3);
            Gesture(pose,"wave",1.01);
            pose.GazeX=.14;pose.Smile=.85;pose.Blink=0;
            At(57,110,.49);
            DrawPose(pose);
            g.Pop();g.Pop();
            Star(30,29,6);Star(86,64,4);
        }
        void NoticeLink(int id,StartupNotice note){
            var r=StartupNotice.Targets[id];
            bool hot=note.Hover==id;
            KeyCap(r,false,hot,14);
            double x=r.X+r.Width/2,y=r.Y+r.Height/2-(hot?1.5:.7);
            FitLabel(StartupNotice.Labels[id],x-8,y,14.4,r.Width-40,hot?UiSea:UiInk,medium,.5);
            At(r.Right-19,y);
            Shape("M-4,4 L4,-4 M-3,-4 H4 V3",UiSea,1.65);
            g.Pop();
        }
        void WelcomeGuide(){
            RiceIcon(new Point(41,117),24);
            Emblem(Symbol.Rod,41,152,28);
            Coin(41,196,11);
            Text("攒米饭",62,117,14.6,UiSea,bold);
            Text("去钓鱼",62,151,14.6,UiSea,bold);
            Text("赚金币",62,196,14.6,UiSea,bold);
            FitLabel(StartupNotice.Rice,117,117,14.4,262,UiInk,medium);
            FitLabel(StartupNotice.Fishing,117,151,14.4,262,UiInk,medium);
            FitLabel(StartupNotice.Feed,117,171,13.3,262,UiSoft,regular);
            FitLabel(StartupNotice.Trade,117,196,14.4,262,UiInk,medium);
        }
        internal void PaintNotice(DrawingContext dc,StartupNotice note){
            var prior=g;g=dc;
            try{
                Paper(new Rect(2,2,StartupNotice.Width-4,StartupNotice.Height-5),24);
                if(welcomePortrait==null)welcomePortrait=Cel(WelcomePortrait);
                g.DrawDrawing(welcomePortrait);
                Text(StartupNotice.Title,104,36,21,UiInk,bold);
                FitLabel(StartupNotice.Intro,104,63,14.25,260,UiSea,medium);
                UiClose(367,35,note.Hover==StartupNotice.Close);
                UiDivider(28,92,376);
                WelcomeGuide();
                UiDivider(28,220,376);
                double links=StartupNotice.LinksY;
                FitLabel(StartupNotice.Terms,29,links-91,15.4,347,UiInk,medium);
                FitLabel(StartupNotice.Credit,29,links-69,15.4,347,UiInk,medium);
                FitLabel(StartupNotice.Paid,29,links-38,15,347,UiSoft,regular);
                FitLabel(StartupNotice.Contact,29,links-16,15,347,UiSoft,regular);
                NoticeLink(StartupNotice.Author,note);NoticeLink(StartupNotice.Project,note);
                if(note.Error!=null)FitLabel(note.Error,202,links+47,12.6,346,UiRed,medium,.5);
                bool skip=note.Hover==StartupNotice.Skip;
                double y=StartupNotice.ActionsY+19;
                Box(29,y-9,18,18,5,B(note.Muted?UiSea:skip?"DAECE1":"FFFDF3"),skip?UiSea:UiSoft);
                if(note.Muted){
                    At(38,y);Shape("M-5,0 L-1.5,3.5 L5,-4",UiCream,2.1);g.Pop();
                }
                Text(StartupNotice.Labels[StartupNotice.Skip],55,y,14.5,skip?UiSea:UiSoft,medium);
                var done=StartupNotice.Targets[StartupNotice.Done];
                bool hot=note.Hover==StartupNotice.Done;
                KeyCap(done,true,hot,15);
                Text(StartupNotice.Labels[StartupNotice.Done],done.X+done.Width/2,hot?y-1:y,15.8,UiCream,bold,.5);
                if(note.Focus>=0){
                    var r=StartupNotice.Targets[note.Focus];
                    g.DrawRoundedRectangle(null,Stroke(B(UiBlue),1.6),new Rect(r.X-1,r.Y-1,r.Width+2,r.Height+2),11,11);
                }
            }finally{g=prior;}
        }
    }
}
