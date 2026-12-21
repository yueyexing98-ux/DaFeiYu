using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Input;
using System.Collections.Generic;
using System.Text;
using System.Linq;

partial class LiveWidget : IDisposable {
    const BindingFlags All=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    readonly Assembly assembly;
    readonly Window win;
    readonly FrameworkElement face;
    readonly DispatcherTimer timer,waves;
    readonly string dir;
    readonly DrawingVisual scene=new DrawingVisual();
    object Ledger {get{return Get(face,"book");}}
    double clock;
    static object Get(object o,string key){
        var type=o as Type??o.GetType();
        var f=type.GetField(key,All);
        if(f!=null)return f.GetValue(o);
        var p=type.GetProperty(key,All);
        if(p==null)throw new MissingMemberException(type.FullName,key);
        return p.GetValue(o,null);
    }
    static void Set(object o,string key,object v){o.GetType().GetField(key,All).SetValue(o,v);}
    static object Call(object o,string method,params object[] args){return o.GetType().GetMethod(method,All).Invoke(o,args);}
    object F(string name,params object[] args){return Call(face,name,args);}
    object W(string name,params object[] args){return Call(win,name,args);}
    bool Is(string key){return (bool)Get(face,key);}
    static void Require(bool ok,string name){if(!ok)throw new Exception(name);}
    static void WaitUntil(Func<bool> test,int limit,string note){
        if(test())return;
        var frame=new DispatcherFrame();
        var watch=Stopwatch.StartNew();
        var poll=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(9)};
        poll.Tick+=delegate{if(test() || watch.ElapsedMilliseconds>=limit)frame.Continue=false;};
        poll.Start();try{Dispatcher.PushFrame(frame);}finally{poll.Stop();}
        Require(test(),"timeout "+note);
    }
    static void Wait(int ms){
        var watch=Stopwatch.StartNew();
        WaitUntil(()=>watch.ElapsedMilliseconds>=ms,ms+2000,"delay");
    }
    public LiveWidget(string path,string run,bool manual,string isolation=null){
        assembly=Assembly.Load(File.ReadAllBytes(path));
        Type reader=assembly.GetType("Pulse.UsageReader",true);
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(reader.TypeHandle);
        dir=Path.GetFullPath(Path.Combine(isolation??Path.Combine(Path.GetDirectoryName(path),"isolated"),run+"-"+Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(Path.Combine(dir,"sessions"));
        AppDomain.CurrentDomain.SetData("Pulse.AgentSandbox",dir);
        Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR",Path.Combine(dir,"claude"));
        Environment.SetEnvironmentVariable("DSH_HOME",Path.Combine(dir,"dsh"));
        foreach(var k in new[]{"Home","Local"}){
            reader.GetField(k).SetValue(null,dir);
            Require((string)Get(reader,k)==dir,"unsafe log root");
        }
        if(run=="usage")SeedRetiredSave();
        win=(Window)Activator.CreateInstance(assembly.GetType("Pulse.Widget",true));
        if(run!="tray")((System.Windows.Forms.NotifyIcon)Get(win,"tray")).Visible=false;
        win.Opacity=0;win.Topmost=false;win.ShowActivated=false;win.Focusable=false;
        win.Title="Isolated pulse "+run;
        face=(FrameworkElement)Get(win,"face");
        ((FrameworkElement)Get(win,"popContent")).Opacity=0;
        timer=(DispatcherTimer)Get(win,"timer");waves=(DispatcherTimer)Get(win,"waves");
        if(manual)Set(face,"SampleTime",clock);
        Set(face,"Scale",100);
        Set(face,"nextIdle",double.PositiveInfinity);
        if(!manual)F("OpenSea");
        W("Resize",true);
        // Long movie renders can starve the WPF dispatcher. Never create
        // a native window for that path, even a zero-opacity one.
        if(run=="quiet"){
            Set(face,"Data",Activator.CreateInstance(assembly.GetType("Pulse.Snapshot",true)));
            return;
        }
        win.Show();win.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
        WaitUntil(()=>Get(face,"Data")!=null && !(bool)Get(win,"pending"),6000,"initial stats");
        if(manual){timer.Stop();waves.Stop();W("FollowMotion",false);}
    }
    public void Dispose(){
        if(win.IsMouseCaptured)win.ReleaseMouseCapture();
        win.Close();
    }
    long Usage {get{return (long)Get(Get(face,"Data"),"Lifetime");}}
    static string Entry(long n){return "{\"timestamp\":\""+DateTime.UtcNow.ToString("o")+"\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"total_token_usage\":{\"total_tokens\":"+n+"}}}}\n";}
    void Rain(){
        string file=Path.Combine(dir,"sessions","test.jsonl");
        var watch=Stopwatch.StartNew();
        var stamps=new List<double>();
        timer.Tick+=delegate{stamps.Add(watch.Elapsed.TotalMilliseconds);};
        Require(timer.IsEnabled && timer.Interval.TotalSeconds==1 && Usage==0 && Is("AtLake"),"1s visible refresh");
        long n=0;
        int[] increments={300,2700,11000,34000,88000};
        for(int i=0;i<increments.Length;i++){
            n+=increments[i];File.AppendAllText(file,Entry(n));
            WaitUntil(()=>Usage==n,2700,"token update");
            int tier=(int)Get(face,"RainTier");
            int count=((System.Collections.IList)Get(face,"rain")).Count;
            Console.WriteLine("tick {0} ms +{1} tier {2} showers {3}",watch.ElapsedMilliseconds,increments[i],tier+1,count);
            Require(tier==i && Is("RiceFalling") && (double)Get(face,"PendingRice")>0 && (i==0 || count>=2),"tier and overlap");
        }
        // The visible shower starts when the async read finishes. Three poll
        // ticks need not span three seconds measured from that completion.
        long showerReceived=watch.ElapsedMilliseconds;
        int turns=stamps.Count;
        File.AppendAllText(file,Entry(n));
        WaitUntil(()=>stamps.Count>turns && !(bool)Get(win,"pending"),2500,"duplicate");
        Require(Usage==n && ((System.Collections.IList)Get(face,"rain")).Count<=2,"duplicate counted");
        string add=Entry(n+77000);
        File.AppendAllText(file,add.Substring(0,add.Length-4));
        turns=stamps.Count;
        WaitUntil(()=>stamps.Count>turns && !(bool)Get(win,"pending"),2500,"partial");
        Require(Usage==n && (int)Get(Get(face,"Data"),"Errors")==0,"half record");
        var stamp=File.GetLastWriteTimeUtc(Path.Combine(dir,"stats-v2.json"));
        turns=stamps.Count;
        WaitUntil(()=>stamps.Count>turns && !(bool)Get(win,"pending"),2500,"retry partial");
        Require(stamp==File.GetLastWriteTimeUtc(Path.Combine(dir,"stats-v2.json")),"unchanged half-line rewrote cache");
        WaitUntil(()=>!Is("RiceFalling"),(int)Math.Max(0,3100-(watch.ElapsedMilliseconds-showerReceived)),"shower exceeded 3.1 seconds");
        Require(Math.Abs((double)Get(face,"BucketAmount")-n/1e7)<1e-8,"settled bucket amount");
        File.AppendAllText(file,add.Substring(add.Length-4));
        WaitUntil(()=>Usage==n+77000,2500,"finish line");
        Require(Is("RiceFalling") && (int)Get(face,"RainTier")==4 && (int)Get(Get(face,"Data"),"Errors")==0,"recovered");
        double[] gaps=stamps.Skip(1).Select((s,i)=>s-stamps[i]).ToArray();
        Require(gaps.Min()>=955 && gaps.Max()<1550,"timer rhythm");
        Console.WriteLine("PASS visible timer intervals {0} ms, duplicate ignored, half-line resumed, cache stable, 5 tiers, overlapping showers, actual balance.",string.Join(", ",gaps.Select(s=>Math.Round(s))));
        win.Hide();
        File.AppendAllText(file,Entry(n+185000));
        W("Refresh");Wait(1290);
        Require(timer.Interval.TotalSeconds==10 && Usage==n+77000,"hidden polling");
        win.Show();WaitUntil(()=>Usage==n+185000,2700,"restore");
        Require(timer.Interval.TotalSeconds==1 && (long)Get(Ledger,"Meals")==0,"restored");
        Console.WriteLine("PASS hidden reads skipped; 1s polling and backlog collection resumed when visible.");
    }
    void Pace(string name,string action,double seconds){
        var gaps=new List<double>();double initial=0,old=0;
        var watch=Stopwatch.StartNew();
        if(action=="desktop")W("LeaveIsland");
        else if(action=="restore")W("Action","house");
        else F("IslandAction",action);
        Require(Is("SmoothMotion"),"animation "+name);
        var frame=new DispatcherFrame();
        EventHandler sample=delegate{
            double now=watch.Elapsed.TotalMilliseconds;
            if(initial==0)initial=now;else gaps.Add(now-old);
            old=now;
            if(now>=1000*seconds)frame.Continue=false;
        };
        var limit=new DispatcherTimer{Interval=TimeSpan.FromSeconds(seconds+4)};
        limit.Tick+=delegate{frame.Continue=false;};
        CompositionTarget.Rendering+=sample;
        limit.Start();
        try{Dispatcher.PushFrame(frame);}finally{CompositionTarget.Rendering-=sample;limit.Stop();}
        Require(gaps.Count>=15,"too few WPF callbacks");
        gaps.Sort();
        Console.WriteLine("{0,-16} {1,5} {2,7:F2} {3,7:F2} {4,7:F2} {5,7:F2} {6,3} {7,5:F1}",
            name,gaps.Count+1,initial,gaps[gaps.Count/2],gaps[(int)(gaps.Count*.95)],gaps.Last(),gaps.Count(x=>x>50),old-1000*seconds);
        Wait(80);
    }
    void Timing(){
        Require(Get(face,"SampleTime")==null,"live clock");
        WaitUntil(()=>(bool)Get(face.GetType(),"artWarm"),5000,"preload");
        Console.WriteLine("WPF Rendering callbacks in live window, 100%, transparent; timings in ms incl. dispatcher delay, not hardware presentation.");
        Console.WriteLine("Scene              n   first  median   p95     max   >50  late");
        foreach(int tier in new[]{1,2,3,4}){
            Set(Ledger,"UnlockedHull",4);Set(Ledger,"HullTier",tier);
            Set(face,"nextIdle",double.PositiveInfinity);
            Wait(180);
            Pace("pet-from-deck"+tier,"desktop",.58);
            Pace("pet-to-deck"+tier,"restore",.58);
            Pace("enter-"+tier,"tab4",tier==1?3.53:4.1);
            Pace("pet-from-room"+tier,"desktop",.58);
            Pace("pet-to-room"+tier,"restore",.58);
            for(int i=0;i<tier-2;i++)Pace("walk-"+tier+"-"+i,"nextRoom",3.30);
            if(tier>=3){
                Pace("shut-"+tier,"port",tier==3?.95:1.05);
                Pace("open-"+tier,"port",tier==3?.95:1.05);
            }
            Pace("deck-"+tier,"tab0",tier==1?3.53:4.74);
        }
    }
    void Sample(double dt){
        clock+=dt;Set(face,"SampleTime",clock);F("Animate");F("StepEdge");
        W("SyncPanels");win.UpdateLayout();
        using(var dc=scene.RenderOpen())F("OnRender",dc);
    }
    Point Stage(Point local){var r=(Rect)Get(face,"Stage");return new Point(local.X+r.X,local.Y+r.Y);}
    Point Joint(string name){
        var p=(Point)Get(Get(face,"visiblePose"),name);
        double k=(double)Get(face,"actorScale");
        double x=(double)Get(face,"actorX")+p.X*k,y=(double)Get(face,"actorY")+p.Y*k;
        if(Is("AtLake") || Is("InCabin") && Is("SternOnly")){
            double c=(double)Get(face,"boatCos"),sin=(double)Get(face,"boatSin");
            double dx=x-163,dy=y-238;
            x=163+dx*c-dy*sin;y=238+dy*c+dx*sin+(double)Get(face,"boatLift");
            if(Is("FishLeft"))x=326-x;
        }else if(Is("MirroredPet"))x=2*(double)Get(face,"PetAxis")-x;
        return Stage(new Point(x,y));
    }
    void Down(Point point){
        if(!win.IsMouseCaptured)PrimeMouse();
        W("PressAt",point,1,ModifierKeys.None,true);
    }
    void Up(Point point){
        W("ReleaseAt",point);
        Require(!win.IsMouseCaptured && Get(win,"held")==null && !Is("Carried") && !Is("EdgeHeld"),"release capture");
    }
    void ClosePopup(){
        W("DismissPanel");Sample(.39);
        Require(!Is("PanelOpen"),"panel closed");
    }
    void Deferred(Point raw,string target){
        for(int mode=0;mode<3;mode++){
            var point=Stage(raw);
            Down(point);
            Require(win.IsMouseCaptured && (string)Get(win,"releaseTarget")==target && !Is("PanelOpen"),"defer "+target+" "+raw+" on "+Get(face,"Scale")+" got "+Get(win,"releaseTarget")+" hit "+F("Hit")+" capture "+win.IsMouseCaptured);
            if(mode==0)Up(point+new Vector(4.1,0));
            if(mode==1){win.ReleaseMouseCapture();Up(point);}
            if(mode==2)Up(point+new Vector(1.1,.5));
            Sample(.12);
            if(mode<2)Require(!Is("PanelOpen") && !Is("MovingWindow"),"drag/cancel "+target);
        }
    }
    void Objects(){
        int pairs=0;
        foreach(var s in new[]{60,80,100}){
            Set(face,"Scale",s);
            foreach(bool mirror in new[]{true,false}){
                Set(face,"FishLeft",mirror);F("OpenSea");W("Resize",true);Center();Sample(5);
                var bucket=new Point(mirror?297:29,168);var creel=new Point(mirror?239:87,231);
                Deferred(bucket,"bucket");Require(Is("bucketMenu"),"rice click");
                Down(Stage(creel));Sample(.05);
                Require(!Is("PanelOpen"),"switch on press");
                Up(Stage(creel)+new Vector(0,16));Sample(.1);
                Require(Is("AtLake") && !Is("PanelOpen"),"switch drag");
                Deferred(creel,"creel");Require((int)Get(face,"page")==1 && Is("PanelOpen"),"catch click");
                Require(!((Rect)Get(face,"Side")).Contains(Stage(bucket)),"must switch from an exposed part of the bucket");
                Down(Stage(bucket));
                var requested=(string)Get(win,"releaseTarget");Sample(.11);Require(!Is("PanelOpen"),"other switch");
                Require(win.IsMouseCaptured && (string)Get(win,"releaseTarget")=="bucket","popup switch capture "+requested+" to "+Get(win,"releaseTarget")+" "+Get(win,"held")+" "+Get(face,"page"));
                Up(Stage(bucket));Sample(.17);Require(Is("bucketMenu"),"reverse switch");
                ClosePopup();
                pairs+=8;
            }
            foreach(int tier in new[]{3,4}){
                Set(Ledger,"UnlockedHull",4);Set(Ledger,"HullTier",tier);F("ShowCabin");
                Set(face,"roomIndex",tier-2);Set(face,"passDir",0);
                var key=tier==3?"YachtOpen":"SuiteOpen";
                Set(face,key,true);Sample(6);
                Point glass=new Point(-1,-1);
                for(int x=90;x<252 && glass.X<0;x+=5)for(int y=40;y<72;y+=3){
                    var p=new Point(x,y);
                    W("PointAt",p);
                    if((string)F("Hit")=="port"){glass=p;break;}
                }
                Require(glass.X>=0,"no open glass");
                Deferred(glass,"port");
                Require(!Is(key) && Is("MovingWindow"),"window toggle");
                var progress=(double)F("ExposureAt",tier-2);
                var prefs=File.ReadAllLines(Path.Combine(dir,"placement.txt"));
                Require(prefs[8+tier]=="0","closed preference");
                Down(Stage(glass));Up(Stage(glass));
                Require(Is(key) && Math.Abs(progress-(double)F("ExposureAt",tier-2))<.0001,"smooth reversal");
                Sample(2);Require(!Is("MovingWindow") && (double)F("ExposureAt",tier-2)==1,"fully open");
                Require(File.ReadAllLines(Path.Combine(dir,"placement.txt"))[8+tier]=="1","open saved");
                Set(face,key,false);W("LoadPrefs");Require(Is(key),"open restored");
                var head=Joint("Head");
                Down(head);Up(head);Sample(.25);
                Require(Is("headTap") && Is("PatLive") && !Is("MovingWindow"),"tap head priority");
                F("EndTrial");
                pairs+=5;
            }
        }
        Console.WriteLine("PASS {0} pairs through PressAt / ReleaseAt. Bucket, creel, mirrors, popup switch, cancel capture, 2 window types, mid-travel reversal, prefs and actor priority.",pairs);
    }
    void Center(){
        Rect a=(Rect)W("WorkArea");
        win.Left=a.X+(a.Width-win.Width)/2;
        win.Top=a.Y+(a.Height-win.Height)/2;
    }
    void Edge(){
        var area=(Rect)W("WorkArea");
        int tests=0;double maxDrift=0;
        foreach(bool mini in new[]{false,true})foreach(int size in new[]{60,80,100}){
            var z=size/100d;
            foreach(int side in new[]{-1,1,-2,2}){
                F("ForgetEdge");F("EndTrial");Set(face,"Mini",mini);Set(face,"Scale",size);
                W("Resize",false);Center();Sample(6);
                bool vert=Math.Abs(side)==2;
                Point start=Joint("Head");
                Require((bool)F("PetHit",start),"actor is interactive");
                Down(start);Require(win.IsMouseCaptured && Get(win,"held")!=null,"caught");
                W("DragPet",new Vector(19,20));Sample(.31);
                Require(Is("Carried") && (double)Get(Get(face,"visiblePose"),"Worried")>.99,"in hand");
                var body=(Rect)Get(face,"EdgeBounds");
                double d=vert?(side<0?area.Top+6-win.Top-body.Top*z:area.Bottom-6-win.Top-body.Bottom*z):
                    (side<0?area.Left+6-win.Left-body.Left*z:area.Right-6-win.Left-body.Right*z);
                W("DragPet",vert?new Vector(0,d/z):new Vector(d/z,0));Sample(.001);
                var old=(Rect)Get(face,"EdgeBounds");
                var oldPos=new Point(win.Left+old.X*z,win.Top+old.Y*z);
                Up(start);Sample(0);
                var after=(Rect)Get(face,"EdgeBounds");
                var drift=(oldPos-new Point(win.Left+after.X*z,win.Top+after.Y*z)).Length;
                maxDrift=Math.Max(maxDrift,drift);
                Require(Is("EdgeSheltered") && (int)Get(face,"edgeSide")==side,"edge "+side+" size "+size+" mini "+mini);
                Require(drift<2,"drop continuity "+drift);
                Sample(.8);Sample(.91);
                Require(Is("HiddenPet") && !Is("Landing"),"tucked");
                Point grip=(Point)Get(face,"CurlCenter");
                Require((bool)F("PetHit",Stage(grip)) && !(bool)F("PetHit",Stage(new Point(mini?87:163,mini?81:142))),"hidden mask");
                Require((bool)F("MouseNearCurl",grip) && !(bool)F("MouseNearCurl",new Point(-300,-250)),"proximity");
                W("UpdatePeek",true);Sample(.146);
                Require((double)Get(face,"EdgeHint")>.43 && (double)Get(face,"EdgeHint")<.57,"smooth hint");
                Sample(.3);Require((double)Get(face,"EdgeHint")>.999 && Is("HiddenPet"),"hint without head");
                W("UpdatePeek",false);Sample(.3);Require((double)Get(face,"EdgeHint")<.001,"end hint");
                Down(Stage(grip));Require(Is("EdgeHeld"),"held curled lock");
                Vector inward=vert?new Vector(0,-Math.Sign(side)):new Vector(-Math.Sign(side),0);
                W("PullFromEdge",grip+inward*39);Sample(.12);
                Require(Is("EdgeHeld") && Is("Carried") && Math.Abs((double)Get(face,"EdgeShift"))<(double)Get(face,"HideDistance"),"partial pull");
                W("PullFromEdge",grip+inward*287);Sample(.19);
                Require(!Is("EdgeSheltered") && Is("Carried") && (bool)Get(win,"draggingPet"),"pull to drag");
                W("DragPet",inward*140);Sample(.05);
                if(side<0)win.ReleaseMouseCapture();else Up(grip);
                Require(!win.IsMouseCaptured && !Is("Carried") && !(bool)Get(win,"draggingPet") && Is("Landing"),"settles");
                Sample(.7);Require(!Is("EdgeSheltered") && !Is("Landing"),"free");
                tests++;
            }
        }
        Console.WriteLine("PASS {0} size / mini / edge combinations. Drop, tuck, curl-only hit, transparent centre, fade, partial pull, full pull, let go / capture lost. Max drop drift {1:F3} DIP",tests,maxDrift);
    }
    void WalkPickup(){
        foreach(bool mini in new[]{false,true})foreach(int size in new[]{60,80,100})foreach(int sign in new[]{-1,1}){
            F("EndTrial");Set(face,"Mini",mini);Set(face,"Scale",size);Set(face,"nextWalkSign",sign);
            W("Resize",false);Center();Sample(6);
            double z=size/100d;
            F("Play","walk");Sample(2.6);
            Point start=Joint("Head");
            var actor=(double)Get(face,"actorX");
            var dx=actor-(mini?87:163);
            Require(Math.Abs(dx)>20,"mid walk");
            Down(start);
            var shift=new Vector(16,7);
            double screen=win.Left+actor*z;
            W("DragPet",shift);Sample(0);
            double offset=win.Left+(double)Get(face,"actorX")*z-screen-shift.X*z;
            Require(Math.Abs(offset)<2,"walk pickup offset "+offset);
            Sample(.42);Up(Joint("Head"));Sample(0);
            double after=win.Left+(double)Get(face,"actorX")*z;
            Sample(.7);
            double drift=win.Left+(double)Get(face,"actorX")*z-after;
            Console.WriteLine("mini {0} scale {1} sign {2} hold error {3:F3} landing drift {4:F3} DIP",mini,size,sign,offset,drift);
            Require(Math.Abs(drift)<2,"mid-stride landing drift");
        }
    }
    // Track the actual BitmapSource through WPF transforms. Clip tests use
    // the non-transparent bounds, since generous transparent gutters can
    // legitimately extend past the stage.
    static void DetectSprite(Drawing d,ImageSource image,Matrix parent,Rect mask,List<Rect> result){
        var group=d as DrawingGroup;
        if(group!=null){
            if(group.Opacity<=.001)return;
            var here=group.Transform!=null?group.Transform.Value:Matrix.Identity;
            here.Append(parent);
            foreach(Drawing child in group.Children)DetectSprite(child,image,here,mask,result);
            return;
        }
        var i=d as ImageDrawing;
        if(i==null || i.ImageSource!=image)return;
        var r=i.Rect;
        var body=new Rect(r.X+r.Width*(.5+mask.X),r.Y+r.Height*.5+r.Width*mask.Y,
                          mask.Width*r.Width,mask.Height*r.Width);
        result.Add(Rect.Transform(body,parent));
    }
    void Landings(){
        F("OpenSea");Sample(2.4);
        var ft=face.GetType();
        var art=ft.GetMethod("FishArt",All);var crop=ft.GetMethod("FishBounds",All);
        var rank=(int[])Get(assembly.GetType("Pulse.Fishery"),"Rank");
        var won=Enum.Parse(Get(face,"cast").GetType(),"Won");
        var waiting=Enum.Parse(Get(face,"cast").GetType(),"Wait");
        var trophy=Enum.Parse(Get(face,"distraction").GetType(),"Trophy");
        var clear=Enum.Parse(Get(face,"distraction").GetType(),"None");
        int checks=0,thoughts=0,full=0;
        var bag=(int[])Get(Ledger,"Bag");
        var slots=(int[])Get(face,"displayFish");
        foreach(bool left in new[]{false,true}){
            Set(face,"FishLeft",left);
            var stage=(Rect)Get(face,"Stage");
            for(int id=0;id<68;id++){
                int n=id;
                Array.Clear(bag,0,bag.Length);
                Call(Ledger,"Land",id,93078);
                Set(face,"landed",id);Set(face,"landingSerial",((int[])Get(Ledger,"Caught"))[id]);
                Set(face,"landingSize",Call(Ledger,"InBasket",id,0));
                Set(face,"cast",won);Set(face,"castStart",clock);
                var img=(ImageSource)art.Invoke(null,new object[]{n});
                var shape=(Rect)crop.Invoke(null,new object[]{n});
                var found=new List<Rect>();
                Action paint=delegate{
                    using(var dc=scene.RenderOpen())F("OnRender",dc);
                    found.Clear();DetectSprite(scene.Drawing,img,Matrix.Identity,shape,found);
                };
                double origin=clock;
                foreach(double t in new[]{.40,.85,1.95,2.29,2.47,2.62,2.78,2.95,3.019,3.12}){
                    clock=origin+t;Set(face,"SampleTime",clock);paint();
                    var label=id+" "+(left?"L":"R")+" "+t;
                    bool dropping=t<3.02;
                    Require(found.Count==1 || (!dropping && found.Count==2),"sprite count "+label+" "+found.Count);
                    Require((int)F("FillCreel",dropping)==(dropping?0:1),"duplicated or lost in transit "+label);
                    foreach(var r in found){
                        Require(stage.Contains(r),"stage clip "+label+" "+r+" vs "+stage);
                        var x=r.X+r.Width/2-stage.X;var y=r.Y+r.Height/2-stage.Y;
                        if(left)x=326-x;
                        if(t>=.85 && t<2.28)Require(x>244 && x<270 && r.Bottom-stage.Y<179,"display placement "+label+" "+r);
                        if(!dropping)Require(Math.Abs(x-87)<10 && Math.Abs(y-215)<10 && slots[0]==id,"creel placement "+label);
                    }
                    checks++;
                }
                bag[id]=65;
                Require((int)F("FillCreel",false)==50 && slots.Take(50).All(s=>s==n) && bag[id]==65,"capacity "+n);
                full++;
                Array.Clear(bag,0,bag.Length);
                if(rank[id]==4){
                    Set(face,"cast",waiting);Set(face,"distraction",trophy);
                    Set(face,"dreamFish",id);Set(face,"thoughtStart",clock-2.0);
                    paint();
                    Require(found.Count==1 && stage.Contains(found[0]) && found[0].Bottom-stage.Y<85,"dream "+id);
                    Set(face,"distraction",clear);
                    thoughts++;
                }
            }
        }
        Console.WriteLine("PASS {0} checks, all 68 sprites both ways, rising, displayed, falling and landed. Visible bounds inside viewport. {1} full creels capped at 50 of 65, {2} mirrored legendary thought checks.",checks,full,thoughts);
    }
    void Gallery(){
        var images=assembly.GetManifestResourceNames();
        var plates=images.Where(x=>x.StartsWith("shoal-")).OrderBy(x=>x).ToArray();
        Require(plates.SequenceEqual(Enumerable.Range(0,6).Select(x=>"shoal-"+x)) &&
                !images.Any(x=>x.StartsWith("fish") && x!="fish-sources" && x!="fish-measurements"),"packaged plates");
        var tex=face.GetType().GetMethod("FishArt",All);
        var crop=face.GetType().GetMethod("FishBounds",All);
        var keys=new HashSet<string>();
        for(int i=0;i<68;i++){
            var bitmap=(System.Windows.Media.Imaging.BitmapSource)tex.Invoke(null,new object[]{i});
            Require(bitmap.IsFrozen && bitmap.PixelWidth==600 && bitmap.PixelHeight==360,"region "+i);
            var w=bitmap.PixelWidth;var h=bitmap.PixelHeight;
            var bytes=new byte[w*h*4];
            new System.Windows.Media.Imaging.FormatConvertedBitmap(bitmap,PixelFormats.Pbgra32,null,0).CopyPixels(bytes,w*4,0);
            using(var hash=System.Security.Cryptography.SHA256.Create())
                Require(keys.Add(Convert.ToBase64String(hash.ComputeHash(bytes))),"duplicate "+i);
            int coverage=0;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                var alpha=bytes[(y*w+x)*4+3];if(alpha==0)continue;
                Require(x>10 && x<w-11 && y>10 && y<h-11,"sprite clips at "+i);
                if(alpha>=150)coverage++;
            }
            var alphaRect=(Rect)crop.Invoke(null,new object[]{i});
            Require(coverage>8500 && alphaRect.Height>.107 && alphaRect.Width>.49 && alphaRect.Width<.967,"empty sprite "+i);
            for(int d=0;d<3;d++)Call(Ledger,"Land",i,910374);
        }
        Console.WriteLine("PASS all 6 atlas resources, 68 unique 600 x 360 transparent images, safe crop gutters and cached frozen images. No previous fish plates.");
        F("OpenSea");Sample(4);F("IslandAction","creel");Sample(.41);
        double stamp=(double)Get(face,"CurrentCastStart");
        foreach(string tab in new[]{"tab1","tab3"}){
            F("IslandAction",tab);Sample(.39);
            var ids=new HashSet<int>();
            for(int page=0;page<8;page++){
                if(page>0){F("IslandAction","next");Sample(.42);}
                var list=(int[])Get(face,"CatchList");Require(list.Length==(page==7?5:9),"grid count");
                foreach(var id in list){
                    Require(ids.Add(id),"duplicate page item");
                    F("IslandAction","fish"+id);
                    using(var dc=scene.RenderOpen())F("RenderPanel",dc,1d);
                    Require((int)Get(face,"chosen")==id && !scene.Drawing.Bounds.IsEmpty,"render "+id);
                }
            }
            Require(ids.Count==68 && stamp==(double)Get(face,"CurrentCastStart"),"pages / uninterrupted pose");
        }
        F("IslandAction","tab1");F("IslandAction","fish67");Sample(.33);
        Set(face,"Hover",new Point(275,383));
        Require((string)F("Hit")=="olderFish","older arrow");
        F("IslandAction","olderFish");var saved=Call(Ledger,"InBasket",67,1);
        var book=Ledger;
        // Exercise a replacement of the ledger, as when the fleet lands a fish.
        var copy=Call(book,"Copy");Call(copy,"Land",67,100);
        var sea=Get(face,"sea");
        sea.GetType().GetProperty("State",All).SetValue(sea,copy,null);
        F("ReadCreel",-1);
        Require((int)Get(face,"specimenOffset")==2 && saved.Equals(Call(Ledger,"InBasket",67,2)),"preserve specimen");
        Set(face,"Hover",new Point(35,384));Require((string)F("Hit")=="newerFish","newer arrow");
        F("IslandAction","newerFish");Require((int)Get(face,"specimenOffset")==1,"newer");
        F("IslandAction","sell67");Sample(2.4);
        Require(((int[])Get(Ledger,"Bag"))[67]==3 && (long)Get(Ledger,"Coins")==168,"sale");
        F("IslandAction","all");Sample(2.4);
        Require(((int[])Get(Ledger,"Bag")).Sum()==0 && ((int[])Get(Ledger,"Measured")).Sum()==205 &&
            ((int[])Get(Ledger,"LongestMm")).All(i=>i>0) && ((int[])Get(Ledger,"HeaviestG")).All(i=>i>0),"records after sale");
        // A migrated species can still have unmeasured stock when the next
        // catch arrives. All positions must be reachable, with no invented size.
        copy=Call(Ledger,"Copy");
        ((int[])Get(copy,"Caught"))[0]+=3;
        ((int[])Get(copy,"Bag"))[0]=3;
        ((int[])Get(copy,"Measured"))[0]=0;
        ((int[])Get(copy,"LongestMm"))[0]=0;
        ((int[])Get(copy,"HeaviestG"))[0]=0;
        Call(copy,"Land",0,100);
        sea.GetType().GetProperty("State",All).SetValue(sea,copy,null);
        F("ReadCreel",0);
        Require((int)Get(face,"SpecimenCount")==4 && (bool)Get(Call(Ledger,"InBasket",0,0),"Known"),"new with legacy");
        for(int i=1;i<=3;i++){
            F("IslandAction","olderFish");
            using(var dc=scene.RenderOpen())F("RenderPanel",dc,1d);
            Require((int)Get(face,"specimenOffset")==i && !(bool)Get(Call(Ledger,"InBasket",0,i),"Known"),"unknown older fish "+i);
        }
        var measured=Call(Ledger,"InBasket",0,0);
        F("IslandAction","sell0");Sample(2.5);F("ReadCreel",-1);
        // The sell button acts on the entire species and returns to its
        // newest specimen. The old fish must be the one actually removed.
        Require((int)Get(face,"specimenOffset")==0 && (int)Get(face,"SpecimenCount")==3 &&
            measured.Equals(Call(Ledger,"InBasket",0,0)) && !(bool)Get(Call(Ledger,"InBasket",0,1),"Known") &&
            !(bool)Get(Call(Ledger,"InBasket",0,2),"Known") && (long)Get(Ledger,"Coins")>=8,"sale keeps measured fish");
        Console.WriteLine("PASS mixed legacy inventory, 1 new + 3 unknown, every position reachable, oldest sold first.");
        Console.WriteLine("PASS 136 cards across 16 pages, selecting a specimen, new fish during inspection, single sale, empty basket and all records preserved.");
    }
    void Modes(){
        var data=Get(face,"Data");
        Set(data,"Lifetime",30000000L);
        F("OpenSea");Sample(1.7);
        Require((bool)F("DineOnDeck") && (long)Get(Ledger,"Meals")==1,"meal");
        Sample(17.13);F("IslandAction","tab4");Sample(6.41);
        Set(Ledger,"UnlockedHull",4);Set(Ledger,"AutoRods",2);Set(Ledger,"HullTier",4);
        F("TickFleet",true);
        var time=(long)Get(Ledger,"Next");
        var duration=(long)Get(Get(face,"sea"),"Until");
        var paused=(long)Get(Ledger,"PausedAt");
        Require(Is("InCabin") && paused>0 && !Is("Fishing"),"main rod paused in cabin");
        F("CloseSea");Require((long)Get(Ledger,"PausedAt")==paused,"no second pause on desktop");
        Require(paused>0 && !(bool)F("DineOnDeck"),"pause");
        var remaining=duration-paused;
        Sample(1800);F("TickFleet",true);
        Require(((int[])Get(Ledger,"Bag")).Sum()==6 && (int)Get(Ledger,"Pending")==10 &&
            (long)Get(Ledger,"Meals")==1 && (long)Get(face,"Stock")==2 && !Is("Fishing"),"desktop auto only");
        F("ShowCabin");Sample(35);Require((long)Get(Ledger,"PausedAt")==paused,"no restart in house");
        F("IslandAction","tab0");
        Require((long)Get(Ledger,"PausedAt")==paused,"still paused while walking");
        Sample(6);
        // Pause covers both walks, including the final step onto the deck.
        long gap=(long)Get(face,"FishingUtc")-paused;
        Require(gap>=1841L*10000000 && gap<1848L*10000000,"sample clock");
        Require((long)Get(Ledger,"PausedAt")==0 && (long)Get(Ledger,"Next")-time==gap &&
            (long)Get(Get(face,"sea"),"Until")-(long)Get(face,"FishingUtc")==remaining,"real resume");
        Sample(1810);Require((int)Get(Ledger,"Pending")==0 && ((int[])Get(Ledger,"Measured")).Sum()==16 && (long)Get(Ledger,"Meals")==1,"paid meal only");
        F("IslandAction","tab4");Sample(6);Require(!(bool)F("DineOnDeck"),"no dine in house");
        F("CloseSea");Sample(6900);
        Require((long)Get(Ledger,"Meals")==1 && (long)Get(face,"Stock")==2 && !Is("Fishing"),"desktop cannot spend meals");
        Console.WriteLine("PASS paid bowl paused in cabin, two automatic rods in desktop mode, no main catches or new debits until back on deck.");
    }
    void DshManaged(bool hidden){
        var desktop=Directory.CreateDirectory(Path.Combine(dir,"profiles","desktop")).FullName;
        var manifest=Path.Combine(desktop,"package.json");
        const string on="{\"dsh\":{\"profile\":{\"bundles\":[\"dsh-plugin-dafeiyu\"]}}}";
        const string off="{\"dsh\":{\"profile\":{\"bundles\":[]}}}";
        File.WriteAllText(manifest,on);
        bool closed=false;
        win.Closed+=delegate{closed=true;};
        Set(win,"startScene","deck");
        W("OpenSavedScene",(object)new[]{"--dsh-profile",desktop});
        Set(Get(face,"Data"),"Lifetime",30000000L);
        Sample(2);
        Require((bool)F("DineOnDeck"),"DSH start meal");
        Sample(5);
        var watcher=(DispatcherTimer)Get(win,"dshTimer");
        Wait(650);
        Require(watcher.IsEnabled && !closed && (long)Get(Ledger,"PausedAt")==0,"DSH enabled");
        if(hidden)W("Action","hide");
        File.WriteAllText(manifest,"{");
        Wait(800);
        Require(!closed && win.IsVisible!=hidden,"incomplete profile must not close or restore");
        File.WriteAllText(manifest,off);
        Wait(70);
        File.WriteAllText(manifest,on);
        Wait(720);
        Require(!closed && watcher.IsEnabled,"switch bounced");
        File.WriteAllText(manifest,off);
        WaitUntil(()=>closed,3000,"managed widget exit");
        Require(!watcher.IsEnabled && !timer.IsEnabled && !waves.IsEnabled,"timers stopped");
        Require((long)Get(Ledger,"PausedAt")>0 && (long)Get(Ledger,"Meals")==1,"paid meal paused");
        Require(File.ReadAllLines(Path.Combine(dir,"placement.txt"))[10]=="deck","saved deck");
        Require(File.ReadAllText(Path.Combine(dir,"sources-v1.json")).Contains("\"DshPauses\":[1"),"saved pause");
        Console.WriteLine("PASS DSH saved meal, placement and metering, then stopped. Hidden = "+hidden);
    }
    [STAThread] static int Main(string[] args){return DesktopIsolation.Run(()=>Run(args));}
    static int Run(string[] args){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        try{
            using(var x=new LiveWidget(args[0],args[1],args[1]!="rain" && args[1]!="timing",args.Length>2?args[2]:null)){
                switch(args[1]){
                    case "notice":x.CheckNotice();break;
                    case "tray":x.TrayRestore();break;
                    case "restart":x.SavedScene();break;
                    case "dsh":case "dsh-hidden":x.DshManaged(args[1]=="dsh-hidden");break;
                    case "quiet":x.QuietSea(args[3]);break;
                    case "stern":x.SternCheck();break;
                    case "usage":x.UsageMenu();break;
                    case "meters":x.SourceMenu();break;
                    case "gallery":x.Gallery();break;
                    case "newmodes":x.NewModes();break;
                    case "cabins":x.CabinItems();break;
                    case "serving":x.Serving();break;
                    case "landings":x.Landings();break;
                    case "modes":x.Modes();break;
                    case "objects":x.Objects();break;
                    case "edges":x.Edge();break;
                    case "walking":x.WalkPickup();break;
                    case "rain":x.Rain();break;
                    case "timing":x.Timing();break;
                    default:throw new ArgumentException(args[1]);
                }
            }
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
