using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Collections.Generic;

// Load the built app without a mutex, native tray or a real save directory.
class TouchAudit {
    const BindingFlags All=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static Type face,reel,pose;
    static StreamWriter log;
    static int bad,samples;
    object actor;
    DrawingVisual visual=new DrawingVisual();
    static MethodInfo evaluate,draw,elbow,curl,strand,skull;
    static FieldInfo clockField;
    static Dictionary<string,FieldInfo> fields=new Dictionary<string,FieldInfo>();
    object Get(string key){var f=face.GetField(key,All);return f!=null?f.GetValue(actor):face.GetProperty(key,All).GetValue(actor,null);}
    void Set(string key,object x){face.GetField(key,All).SetValue(actor,x);}
    object Call(string name,params object[] args){return face.GetMethod(name,All).Invoke(actor,args);}
    static Point Pt(object p,string key){return (Point)fields[key].GetValue(p);}
    static double Value(object p,string key){return (double)fields[key].GetValue(p);}
    double Time {set{clockField.SetValue(actor,value);}}
    TouchAudit(string scene,bool left){
        actor=reel.GetField("actor",All).GetValue(Activator.CreateInstance(reel,true));
        Time=0;Set("FishLeft",left);
        if(scene=="cabin")Call("ShowCabin");
        if(scene=="deck")Call("OpenSea");
        if(scene=="mini")Set("Mini",true);
        Set("nextIdle",double.PositiveInfinity);
        face.GetMethod("LayoutFace",All,null,Type.EmptyTypes,null).Invoke(actor,null);
    }
    object Draw(double t){
        Time=t;Call("Animate");
        using(var dc=visual.RenderOpen())draw.Invoke(actor,new object[]{dc});
        return Get("visiblePose");
    }
    static void Assert(bool ok,string test){
        if(!ok){bad++;if(bad<=24)Console.WriteLine("FAILED "+test);}
    }
    void Press(double t,bool head,int side,int count){
        object p=Draw(t);
        double scale=(double)Get("actorScale");
        double x=(double)Get("actorX")+(Pt(p,head?"Head":"Chest").X+side*5.4)*scale;
        if((bool)Get("AtLake") && (bool)Get("FishLeft"))x=326-x;
        double y=(double)Get("actorY")+(Pt(p,head?"Head":"Chest").Y+(head?-1:19))*scale;
        Call("Tap",new Point(x,y));
        if(count==0){
            Assert(!(bool)Get("PatLive") && (int)Get("taps")==0,"tap should only close the book "+t);
            return;
        }
        Assert((int)Get("taps")==count && (bool)Get("headTap")==head,"click "+t+" wanted "+count+" "+head+" got "+Get("taps")+" "+Get("headTap"));
    }
    struct Metrics {
        public double angle,lower,delta,extent,slide,turn;
        public int frames;public double when,flip;
        public void Check(object a,object p,double t){
            frames++;samples++;
            double dx=Value(p,"X")-Value(a,"X");
            double k=Value(p,"Profile");
            double h=(double)curl.Invoke(null,new[]{p});
            double old=(double)curl.Invoke(null,new[]{a});
            turn=Math.Max(turn,Math.Abs(h-old));
            if(Math.Abs(k)>.99 && Math.Abs(Value(p,"TailTurn")-k)<.15)
                Assert(h*Math.Sign(k)>.85,"curl faces wrong way "+k);
            extent=Math.Max(extent,Math.Abs(Value(p,"X")));
            double d=Math.Abs(dx);
            for(int s=-1;s<=1;s+=2){
                string key=s<0?"Left":"Right";
                Vector va=Pt(a,key)-(Point)elbow.Invoke(null,new object[]{a,s});
                Vector vb=Pt(p,key)-(Point)elbow.Invoke(null,new object[]{p,s});
                lower=frames==1 && s<0?vb.Length:Math.Min(lower,vb.Length);
                d=Math.Max(d,(Pt(a,key)-Pt(p,key)).Length);
                double f=Math.Abs(Vector.AngleBetween(va,vb));
                if(f>angle){angle=f;flip=t;}
            }
            if(d>delta){delta=d;when=t;}
            if(t>.401 && t<4.16){
                var v=new Vector(dx,0);
                slide=Math.Max(slide,Math.Min((Pt(p,"LFoot")-Pt(a,"LFoot")+v).Length,(Pt(p,"RFoot")-Pt(a,"RFoot")+v).Length));
            }
        }
        public void Report(string key,double dt,bool run,bool check){
            string line=String.Format(CultureInfo.InvariantCulture,"{0},{1},{2:0.000},{3:0.000},{4:0.0000},{5:0.000},{6:0.000},{7:0.000},{8:0.00000},{9:0.00000}",key,frames,extent,delta,when,angle,flip,lower,slide,turn);
            log.WriteLine(line);
            if(check){
                Assert(delta*0.005/dt<4.5 && angle*.005/dt<15 && lower>7 && turn*.005/dt<.16,line);
                if(run)Assert(extent>=63 && slide<.005,line+" feet");
            }
        }
    }
    void CheckResponse(string scene,bool left,bool head,int n,double span,string activity){
        bool deck=scene=="deck";
        bool run=n==3 && head;
        int side=left?-1:1;
        double start=activity=="dictionary"?96.12:activity=="walk"?1.24:activity==""?2:.56;
        if(activity!="")Call("Play",activity);
        Draw(start-.01);
        double stamp=(double)Get("CurrentCastStart");
        string label=scene+"-"+(left?"L":"R")+"-"+(head?"head":"body")+n+"-"+span+"-"+activity;
        double step=deck?1/60.0:.005;
        var m=new Metrics();
        if(activity=="dictionary"){
            Assert((bool)Get("Reading") && !(bool)Get("ClosingBook"),label+" reading must persist across loops");
            object last=Draw(start);
            for(int i=0;i<=450;i++){
                double dt=i*step;
                int interval=(int)Math.Round(span/step);
                if(i%interval==0 && i/interval<n)Press(start+dt,head,side,0);
                Time=start+dt;Call("Animate");
                if(dt<2.17)Assert(!(bool)Get("Reading") && (bool)Get("ClosingBook"),label+" close once");
                object poseNow=evaluate.Invoke(actor,null);
                m.Check(last,poseNow,dt);last=poseNow;
            }
            m.Report(label,step,false,true);
            Assert(!(bool)Get("InMotion") && !(bool)Get("PatLive") && Value(last,"Book")==0,label+" return to idle");
            Press(start+2.44,head,side,1);
            return;
        }
        double t0=start+(n-1)*span;
        for(int i=0;i<n;i++)Press(start+i*span,head,side,i+1);
        Assert((bool)Get("SmoothMotion"),"smooth "+label);
        double len=(double)Get("PatLength");
        object previous=Draw(t0);
        double peak=0,smile=0,red=0,eyes=0;
        for(int j=1;j<=Math.Ceiling((len+.024)/step);j++){
            double dt=j*step;
            Time=t0+dt;
            object p=deck?Draw(t0+dt):evaluate.Invoke(actor,null);
            m.Check(previous,p,dt);
            peak=Math.Max(peak,Value(p,"Scowl"));
            smile=Math.Max(smile,Value(p,"Mouth"));red=Math.Max(red,Value(p,"Blush"));
            eyes=Math.Max(eyes,Value(p,"Blink"));
            previous=p;
        }
        m.Report(label,step,run,true);
        if(!head && n==3)Assert(peak>.85,label+" anger");
        if(!head && n<3)Assert(smile>.82 && eyes>.95,label+" laugh");
        if(head)Assert(red>.85,label+" blush");
        Assert(!(bool)Get("PatLive"),"does not settle "+label);
        if(activity=="")Assert(Math.Abs(Value(previous,"X"))<.0001,label+" centre");
        if(deck)Assert((double)Get("CurrentCastStart")==stamp,label+" cast clock");
        if(activity=="walk" && run)Assert(Math.Abs((double)Get("GestureAge")-t0)<.05,label+" walk time");
    }
    void Sequence(){
        Press(.45,true,1,1);Press(.63,true,1,2);Press(.76,false,1,1);
        Press(.99,true,1,1);Press(1.2,false,1,1);Press(2.82,false,1,1);
        Press(2.91,false,1,2);Press(3.02,false,1,3);
        Draw(3.56);Call("Tap",new Point(163,113));
        Assert((int)Get("taps")==3 && !(bool)Get("headTap"),"do not cancel huff");
        Draw(7);Call("Tap",new Point(42,42));
        Assert(!(bool)Get("PatLive"),"transparent hit");
        Call("Play","nap");Draw(14);Call("Tap",new Point(163,177));
        Assert((bool)Get("Waking") && !(bool)Get("PatLive"),"wake first");
        Draw(17);Press(17.2,true,-1,1);Press(17.3,true,-1,2);Press(17.47,true,-1,3);
        Draw(18.6);Call("IslandAction","tab0");
        Assert((bool)Get("Returning") && !(bool)Get("Darting"),"return during escape");
        Time=24;Call("Animate");Draw(24);Assert((bool)Get("AtLake") && !(bool)Get("Returning"),"return ends");
    }
    void NearBite(bool left,bool head,double lead,bool overlap){
        object n=Get("book");var L=n.GetType();
        double next=3.36+1.45+lead;
        L.GetField("Pending").SetValue(n,10);
        L.GetField("Meals").SetValue(n,1L);
        L.GetField("Next").SetValue(n,630000000000000000L+(long)(next*10000000));
        Call("OpenSea");
        Press(3,head,1,1);Press(3.18,head,1,2);Press(3.36,head,1,3);
        string key="near bite "+left+" "+head+" "+lead+" ";
        for(double t=3.36;t<next-1.45;t+=1d/60)Draw(t);
        var before=Draw(next-1.45-.0001);
        Assert(Math.Abs(Value(before,"X"))<.001 && Value(before,"RodHold")>.999,key+"waiting hands");
        var bite=Draw(next-1.45+.0001);
        Assert(Get("cast").ToString()=="Bite" && Math.Abs(Value(bite,"X"))<.001 && Value(bite,"RodHold")>.999,key+"reel start");
        Draw(next+.0001);
        n=Get("book");
        Assert(Get("cast").ToString()=="Won" && (int)L.GetField("Pending").GetValue(n)==9,key+"one fish");
        var ix=(int)Get("landed");var size=Get("landingSize");var S=size.GetType();
        Assert((bool)S.GetProperty("Known",All).GetValue(size,null),key+"size recorded");
        int different=ix==67?63:67;
        if(overlap){
            L.GetMethod("Land",All).Invoke(n,new object[]{different,1});
            Draw(next+.08);
            int cnt=(int)Call("FillCreel",true);
            Assert(cnt==1 && ((int[])Get("displayFish"))[0]==different,key+"only auto fish in basket during main flight");
            Assert((int)Get("landed")==ix && size.Equals(Get("landingSize")),key+"no substitution on label");
        }
        Draw(next+1.4);Draw(next+2.6);Draw(next+3.05);
        Assert((int)Call("FillCreel",false)==(overlap?2:1),key+"delivered to basket");
        Draw(next+3.45);
        Assert((int)L.GetField("Pending").GetValue(Get("book"))==9 && Get("cast").ToString()=="Wait",key+"no extra bite");
    }
    static void Curl(){
        for(int j=0;j<=200;j++){
            double h=(j-100)*.01;
            Point tip=(Point)strand.Invoke(null,new object[]{h,1.0,0.0});
            Point mid=(Point)strand.Invoke(null,new object[]{h,.5,-1.0});
            Point other=(Point)strand.Invoke(null,new object[]{h,.5,1.0});
            Assert((mid-other).Length>4,"curl too thin "+h);
            Assert((tip-new Point()).Length>13,"curl too short "+h);
            Assert(h*tip.X<0 || j==100,"curl backwards "+h);
        }
        foreach(bool left in new[]{false,true}){
            var a=new TouchAudit("cabin",left);
            a.Set("nextWalkSign",left?-1:1);a.Call("Play","walk");
            var m=new Metrics();
            var prev=evaluate.Invoke(a.actor,null);
            for(int j=1;j<=1120;j++){
                a.Time=j*.005;var p=evaluate.Invoke(a.actor,null);
                m.Check(prev,p,j*.005);prev=p;
            }
            m.Report("walk-"+left,.005,true,true);
        }
    }
    [STAThread] static int Main(string[] args){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var ass=Assembly.Load(File.ReadAllBytes(args[0]));
        face=ass.GetType("Pulse.Face");pose=ass.GetType("Pulse.PuppetPose");reel=ass.GetType("Pulse.Program+MotionReel");
        foreach(var f in pose.GetFields())fields[f.Name]=f;
        clockField=face.GetField("SampleTime",All);evaluate=face.GetMethod("EvaluatePose",All);
        draw=face.GetMethod("OnRender",All);elbow=face.GetMethod("BendElbow",All);
        curl=face.GetMethod("CurlHeading",All);strand=face.GetMethod("StrandPoint",All);skull=face.GetMethod("Skull",All);
        using(log=new StreamWriter(args[1])){
            log.WriteLine("scenario,frames,extent,maxJointStep,at,maxForearmAngle,angleAt,minForearm,footSlide,maxCurlStep");
            Curl();
            foreach(bool left in new[]{false,true})
            foreach(bool head in new[]{false,true})
            foreach(double lead in new[]{.06,.9,1.97,3.5,4.75,6.1})
                new TouchAudit("deck",left).NearBite(left,head,lead,lead==3.5);
            Console.WriteLine("Checked 24 combinations of deck taps near a bite, including concurrent catches.");
            new TouchAudit("cabin",false).Sequence();
            foreach(string scene in new[]{"cabin","pet","mini","deck"})
            foreach(bool left in new[]{false,true})
            foreach(bool head in new[]{true,false})
            foreach(int n in new[]{1,2,3}){
                new TouchAudit(scene,left).CheckResponse(scene,left,head,n,left?.119:.39,"");
            }
            foreach(string act in new[]{"dictionary","walk","hum","stretch","think","wave","tail-sway"})
            foreach(bool head in new[]{true,false})
            foreach(int n in new[]{1,3})
                new TouchAudit("cabin",false).CheckResponse("cabin",false,head,n,.18,act);
        }
        Console.WriteLine("Samples "+samples+" failures "+bad);
        return bad==0?0:1;
    }
}
