using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Black-box regression checks against a built widget. The motion reel creates
// an independent seeded actor, with its own clock, inventory and save path.
sealed class CheckSleeves {
    const BindingFlags All=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
    const int Scale=3,W=Scale*122,H=Scale*80;
    readonly object actor;
    readonly Type type;
    readonly DrawingVisual scene=new DrawingVisual();
    readonly RenderTargetBitmap render=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
    readonly byte[] arm=new byte[W*H*4],dress=new byte[W*H*4],patch=new byte[W*H*4];
    readonly StreamWriter output;
    bool failed;
    readonly MethodInfo shoulder,elbow,wrist;
    readonly FieldInfo clock,graphics,chest;
    CheckSleeves(string path,StreamWriter log){
        output=log;
        var assembly=Assembly.Load(File.ReadAllBytes(path));
        var reel=assembly.GetType("Pulse.Program+MotionReel",true);
        actor=reel.GetField("actor",All).GetValue(Activator.CreateInstance(reel,true));
        type=actor.GetType();
        var pose=assembly.GetType("Pulse.PuppetPose",true);
        clock=type.GetField("SampleTime",All);graphics=type.GetField("g",All);
        chest=pose.GetField("Chest",All);
        shoulder=type.GetMethod("Shoulder",All);elbow=type.GetMethod("BendElbow",All);
        wrist=pose.GetMethod("Wrist",All);
    }
    object Call(string name,params object[] args){
        return type.GetMethod(name,All).Invoke(actor,args);
    }
    static Point Joint(MethodInfo method,object pose,int side){
        return (Point)(method.IsStatic?method.Invoke(null,new object[]{pose,side}):method.Invoke(pose,new object[]{side}));
    }
    void Capture(object pose,Point origin,byte[] pixels,int side,string part){
        using(var dc=scene.RenderOpen()){
            graphics.SetValue(actor,dc);
            try{
                dc.PushTransform(new MatrixTransform(Scale,0,0,Scale,W*.5-origin.X*Scale,H*.5-origin.Y*Scale));
                if(part=="arm"){
                    Call("FrontSleeve",pose,side,true);
                    Call("GestureSleeve",pose,side,false);
                }else if(part=="bib"){
                    var waist=(Point)pose.GetType().GetField("Hip",All).GetValue(pose);
                    waist+=((Point)chest.GetValue(pose)-waist)*(5.0/19);
                    Call("BodiceFrame",pose,waist);
                    Call("BibFrame",pose,side);
                    // Below the jaw and inside the far apron strap.
                    dc.DrawRectangle(Brushes.White,null,new Rect(0,-11.8,6.55,8.55));
                    dc.Pop();dc.Pop();
                }else if(part=="MaidDress"){
                    // A dress-only reference must exclude both sleeves,
                    // including any inserted behind the bib by the painter.
                    FieldInfo l=pose.GetType().GetField("LRaise",All),r=pose.GetType().GetField("RRaise",All);
                    object oldL=l.GetValue(pose),oldR=r.GetValue(pose);
                    l.SetValue(pose,1.0);r.SetValue(pose,1.0);
                    try{Call(part,pose);}finally{l.SetValue(pose,oldL);r.SetValue(pose,oldR);}
                }else Call(part,pose);
                dc.Pop();
            }finally{graphics.SetValue(actor,null);}
        }
        render.Clear();render.Render(scene);render.CopyPixels(pixels,W*4,0);
    }
    // Cross-sections through the cloth and through the lace. The elbow and
    // the outer edges are tested as well as the two bones' centre lines.
    int Missing(Point a,Point b,Point origin,double width,double stop){
        var along=b-a;
        double length=along.Length;
        along.Normalize();
        var across=new Vector(-along.Y,along.X);
        int n=0;
        for(double t=0;t<=length-stop;t+=.5){
            for(double h=-width;h<=width+.01;h+=.5){
                var d=(a-origin)+t*along+h*across;
                int x=(int)(W*.5+d.X*Scale),y=(int)(H*.5+d.Y*Scale);
                if(x<0 || x>=W || y<0 || y>=H || arm[4*(y*W+x)+3]<128)n++;
            }
        }
        return n;
    }
    void Result(string name,int frames,int failures,int peak,double when,double min,double max){
        var line=String.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4:F4},{5:F3},{6:F3}",name,frames,failures,peak,when,min,max);
        Console.WriteLine(line);output.WriteLine(line);output.Flush();
        if(failures>0)failed=true;
    }
    void Reset(){
        clock.SetValue(actor,90.0);
        Call("EndTrial");
        clock.SetValue(actor,91.0);Call("EvaluatePose");
        clock.SetValue(actor,0.0);
    }
    void Sleeves(string name,double time){
        Reset();
        double start=0;
        if(name=="wake"){
            Call("Play","nap");start=5;clock.SetValue(actor,start);Call("Wake");
        }else if(name!="idle")Call("Play",name);
        int frames=0,failures=0,peak=0;
        double when=0,low=999,high=0;
        for(int i=0;i<=time*60;i++){
            double t=i/60.0;
            clock.SetValue(actor,start+t);
            var pose=Call("EvaluatePose");
            var origin=(Point)chest.GetValue(pose)+new Vector(0,8);
            int missing=0;
            for(int s=-1;s<=1;s+=2){
                var a=Joint(shoulder,pose,s);
                var b=Joint(elbow,pose,s);
                var c=Joint(wrist,pose,s);
                Capture(pose,origin,arm,s,"arm");
                missing+=Missing(a,b,origin,4.5,0)+Missing(b,c,origin,4.5,3.8)+Missing(b,c,origin,2.0,0);
                if((c-b).Length<8)missing++;
                if(name=="idle"){
                    var angle=Math.Abs(Vector.AngleBetween(b-a,c-b));
                    if(angle<7 || angle>15)missing++;
                    low=Math.Min(low,angle);high=Math.Max(high,angle);
                }else{
                    low=Math.Min(low,(c-b).Length);high=Math.Max(high,(c-b).Length);
                }
            }
            if(missing>0)failures++;
            if(missing>peak){peak=missing;when=t;}
            frames++;
        }
        Result(name,frames,failures,peak,when,low,high);
    }
    void Turning(int dir){
        Reset();
        type.GetField("nextWalkSign",All).SetValue(actor,dir);Call("Play","walk");
        int frames=0,failures=0,peak=0;
        double when=0,min=0,max=0;
        for(int i=0;i<=672;i++){
            double t=i/120.0;
            clock.SetValue(actor,t);
            var pose=Call("EvaluatePose");
            double turn=(double)pose.GetType().GetField("Turn",All).GetValue(pose);
            var origin=(Point)chest.GetValue(pose);
            min=Math.Min(min,turn);max=Math.Max(max,turn);
            Capture(pose,origin,arm,0,"DrawPose");
            Capture(pose,origin,dress,0,"MaidDress");
            Capture(pose,origin,patch,turn<0?-1:1,"bib");
            int covered=0;
            for(int j=0;j<arm.Length;j+=4){
                if(patch[j+3]<238 || dress[j+3]<240)continue;
                if(Math.Abs(arm[j]-dress[j])+Math.Abs(arm[j+1]-dress[j+1])+Math.Abs(arm[j+2]-dress[j+2])>45)covered++;
            }
            if(covered>0)failures++;
            if(covered>peak){peak=covered;when=t;}
            frames++;
        }
        if(min>-.8 || max<.8)throw new InvalidOperationException("Incomplete walk");
        Result("turn"+dir,frames,failures,peak,when,min,max);
    }
    // Sample the upper edge of the actual shaded shaft. The far palm is
    // behind that line, while the fingers of the near grip hide the wood.
    bool GripOcclusion(Point near,Point far){
        render.Clear();render.Render(scene);render.CopyPixels(arm,W*4,0);
        Vector along=far-near;along.Normalize();
        Vector across=new Vector(-along.Y,along.X);
        int nearSkin=0,farWood=0;
        foreach(int s in new[]{-1,1}){
            for(int i=-3;i<=3;i++){
                // Sample midway between the central highlight (0.58)
                // and the edge of the varnish (1.45), clear of the rim.
                Point pt=(s<0?near:far)+along*(i*.55)-across;
                int x=(int)(W*.5+pt.X*Scale),y=(int)(H*.5+(pt.Y+77)*Scale);
                if(x<0 || x>=W || y<0 || y>=H)return false;
                int j=4*(y*W+x);
                int red=arm[j+2],green=arm[j+1],blue=arm[j];
                if(s<0 && red>=217 && green>=155 && blue>=131)nearSkin++;
                if(s>0 && red<208 && red>green+19 && green>blue+8)farWood++;
            }
        }
        return nearSkin>=5 && farWood>=5;
    }
    void Deck(string state,double duration){
        Reset();Call("OpenSea");Call("ClearTools");
        var data=type.GetField("Data",All);var cast=type.GetField("cast",All);
        data.SetValue(actor,Activator.CreateInstance(data.FieldType,true));
        cast.SetValue(actor,Enum.Parse(cast.FieldType,state));
        type.GetField("castStart",All).SetValue(actor,0.0);
        type.GetField("landed",All).SetValue(actor,6);
        type.GetMethod("LayoutFace",Type.EmptyTypes).Invoke(actor,null);
        int frames=0,failures=0,peak=0;
        double when=0,low=999,high=0;
        for(int i=0;i<=duration*120;i++){
            double t=i/120.0;
            clock.SetValue(actor,t);
            using(var dc=scene.RenderOpen()){
                graphics.SetValue(actor,dc);
                dc.PushTransform(new MatrixTransform(Scale,0,0,Scale,W*.5-146*Scale,H*.5-161*Scale));
                try{Call("DrawLake");}finally{dc.Pop();graphics.SetValue(actor,null);}
            }
            object pose=type.GetField("visiblePose",All).GetValue(actor);
            Point a=Joint(shoulder,pose,1),b=Joint(elbow,pose,1),c=Joint(wrist,pose,1);
            int n=0;
            bool holding=state=="Ready" || state=="Wait" || state=="Won" && t<.36;
            if(holding && (b.Y<a.Y+10 || c.X<b.X+5 || c.Y>b.Y+4))n++;
            if(holding && !GripOcclusion(Joint(wrist,pose,-1),c))n++;
            for(int s=-1;s<=1;s+=2){
                double length=(Joint(elbow,pose,s)-Joint(wrist,pose,s)).Length;
                if(length<8)n++;
                low=Math.Min(low,length);high=Math.Max(high,length);
            }
            if(n>0)failures++;
            if(n>peak){peak=n;when=t;}
            frames++;
        }
        Result(state,frames,failures,peak,when,low,high);
    }
    [STAThread] public static int Main(string[] args){
        try{
            using(var log=new StreamWriter(args[1])){
                log.WriteLine("case,frames,failed_frames,peak_errors,peak_time_s,minimum,maximum");
                var run=new CheckSleeves(args[0],log);
                run.Sleeves("idle",7);run.Sleeves("think",4.25);
                run.Sleeves("nap",7.3);run.Sleeves("wake",2.037);
                run.Sleeves("dictionary",26);run.Sleeves("wave",2.27);
                run.Sleeves("jump",1.8);run.Sleeves("meal-break",2.64);
                run.Turning(-1);run.Turning(1);
                run.Deck("Ready",5);run.Deck("Wait",1.68);
                run.Deck("Won",3.26);run.Deck("Eating",2.70);
                return run.failed?1:0;
            }
        }catch(Exception e){Console.Error.WriteLine(e);return 2;}
    }
}
