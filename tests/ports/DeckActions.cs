using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Reflection;
using System.Collections.Generic;
using Expression=System.Linq.Expressions.Expression;

partial class LiveWidget {
    readonly List<string> sounds=new List<string>();
    void RecordSounds(){
        var property=face.GetType().GetField("SoundOutput",All);
        var parameters=property.FieldType.GetMethod("Invoke").GetParameters();
        var id=Expression.Parameter(parameters[0].ParameterType,"id");
        var n=Expression.Parameter(typeof(int),"n");
        Action<object,int> report=(cue,value)=>sounds.Add(cue.ToString()+"/"+value);
        property.SetValue(face,Expression.Lambda(property.FieldType,
            Expression.Invoke(Expression.Constant(report),Expression.Convert(id,typeof(object)),n),id,n).Compile());
    }
    void ClickLocal(double x,double y){
        Point p=Stage(new Point(x,y));
        Down(p);Up(p);Sample(.023);
    }
    void ClickMenu(int index,string key){
        if(!Is("QuickOpen")){
            Rect b=(Rect)Get(face,"MenuButton");
            ClickLocal(b.Left+b.Width*.5,b.Top+b.Height*.5);Sample(.19);
        }
        Rect side=(Rect)Get(face,"Side");
        double z=(int)Get(face,"Scale")/100.0;
        var press=new Point(side.Left+66/z,side.Top+(8+((index+.5)*(Is("Mini")?34:40)))/z);
        W("PointAt",F("LocalPoint",press));
        Require((string)F("Hit")==key,"menu "+index+" expected "+key+" got "+F("Hit"));
        Down(press);W("SyncPanels");Sample(.23);
    }
    void CheckTravel(double seconds,string note){
        Require(Is("Travelling"),"travel begins "+note);
        var begin=clock;
        string phase=Is("ChairExit")?"ChairExit":Is("Entering")?"Entering":Is("Crossing")?"Crossing":"Returning";
        for(int i=0;i<4;i++){
            Sample(seconds/4-.125);
            Require(Is("Travelling"),note+" stayed busy "+i+" at "+(clock-begin));
            ClickLocal(104,282);ClickLocal(305,154);ClickLocal(161,125);ClickLocal(298,28);
            F("IslandAction","skip");F("IslandAction","prevRoom");F("IslandAction","tab0");W("LeaveIsland");
            Require(Is("Travelling") && Is("Island") && !Is("QuickOpen"),"locked "+note+" "+phase+" #"+i);
        }
        Sample(.34);
        Require(!Is("Travelling"),"completed "+note);
    }
    void CheckExtraSettings(int index){
        bool deck=Is("AtLake"),pinned=Is("Pinned");
        ClickMenu(index,"menu");
        Require(Is("PanelOpen") && !Is("QuickOpen") && (string)Get(face,"Overlay")=="menu","more settings on ship");
        for(int i=0;i<2;i++){
            var r=(Rect)Get(face,"Side");var p=new Point(r.Left+66,r.Top+24);
            W("PointAt",F("LocalPoint",p));Require((string)F("Hit")=="item0","pin target");
            Down(p);Up(p);Sample(.20);
            Require(Is("Pinned")==(i==0?!pinned:pinned) && deck==Is("AtLake"),"pin without changing scenes");
            if(i==0)ClickMenu(index,"menu");
        }
        ClickMenu(index,"menu");ClosePopup();
        Require(!Is("PanelOpen") && Is("Island") && deck==Is("AtLake"),"dismiss in current scene");
    }
    void NewModes(){
        RecordSounds();
        Set(Get(face,"Data"),"Lifetime",210000000L);
        Set(Ledger,"HullTier",4);Set(Ledger,"UnlockedHull",4);
        W("OpenIsland");Center();Sample(2.62);
        Require(Is("AtLake") && Is("AutoFeed") && Is("MusicOn") && Is("EffectsOn") && Is("PlayMusic"),"fresh toggles");
        CheckExtraSettings(5);
        ClickMenu(2,"autoFeed");ClickMenu(3,"music");ClickMenu(4,"effects");
        Require(!Is("AutoFeed") && !Is("MusicOn") && !Is("EffectsOn") && !Is("PlayMusic"),"all off");
        Require(!(bool)F("DineOnDeck"),"disabled renewal");
        foreach(string k in new[]{"AutoFeed","MusicOn","EffectsOn"})Set(face,k,true);
        W("LoadPrefs");
        Require(!Is("MusicOn") && !Is("EffectsOn") && !Is("AutoFeed"),"preferences");
        ClickMenu(3,"music");ClickMenu(4,"effects");ClickMenu(0,"house");
        Require(!Is("Island") && !Is("PlayMusic") && Is("MusicOn") && Is("EffectsOn"),"desktop never plays music");
        ClickMenu(2,"effects");Require(!Is("EffectsOn") && Is("MusicOn"),"desktop switch independent");
        ClickMenu(2,"effects");ClickMenu(3,"menu");
        for(int j=0;j<2;j++){
            var r=(Rect)Get(face,"Side");var p=new Point(r.Left+76,r.Top+53);
            Down(p);Sample(.2);
            Require(Is("Mini")==(j==0) && (string)Get(face,"Overlay")=="menu","mini toggle stays open");
        }
        F("Select","back");Sample(.21);
        ClickMenu(0,"house");Require(Is("AtLake") && Is("PlayMusic"),"desktop returns to deck");
        ClickLocal(276,282);CheckTravel(4.1,"deck to cabin");
        Require(Is("InCabin"),"arrival");
        CheckExtraSettings(4);
        ClickMenu(2,"music");ClickMenu(3,"effects");Require(!Is("PlayMusic") && !Is("EffectsOn"),"cabin toggles");
        ClickMenu(2,"music");ClickMenu(3,"effects");ClickMenu(0,"house");
        Require(!Is("Island") && !Is("PlayMusic"),"desktop from cabin");
        ClickMenu(0,"house");Require(Is("InCabin") && Is("PlayMusic"),"returns to cabin");
        Sample(.5);
        foreach(string routine in new[]{"nap","dictionary"}){
            F("Play",routine);Sample(4.5);
            string locked=routine=="nap"?"Napping":"Reading";
            foreach(bool away in new[]{true,false}){
                if(away)W("LeaveIsland");else W("Action","house");
                double last=away?1:0;
                for(int i=0;i<34;i++){
                    Sample(1.0/60);
                    double amount=(double)Get(face,"worldAmount");
                    Require(Is("Switching") && Is("SmoothMotion") && Is(locked),"live pose "+routine);
                    Require((away?last-amount:amount-last)>0 && Math.Abs(amount-last)<.05,"smooth scenery");
                    last=amount;
                }
                Sample(.04);
                Require(!Is("Switching") && Is(locked) && Is("Island")!=away,"clean endpoint");
            }
            F("Wake");Sample(4);
        }
        Console.WriteLine("PASS 4 transitions at 60 Hz, 0.58s each; reading and sleep preserved. No blank frame or early wake.");
        Console.WriteLine("PASS independent sound toggles, remember settings, auto off, mini switch, desktop silent, return to correct scene.");
    }
    void CabinItems(){
        RecordSounds();
        Set(Ledger,"HullTier",4);Set(Ledger,"UnlockedHull",4);
        W("OpenCabin");Center();Sample(1.1);
        int taps=0;
        foreach(int scale in new[]{100,80,60}){
            Set(face,"Scale",scale);W("Resize",true);
            foreach(int tier in new[]{2,3,4}){
                Set(Ledger,"HullTier",tier);Set(face,"roomIndex",0);Sample(1);
                foreach(int lamp in tier==2?new[]{0}:tier==3?new[]{1}:new[]{2,3,4,5}){
                    int[] x={229,61,312,12,69,256},y={85,56,63,64,51,51},bay={0,1,0,2,2,2};
                    Set(face,"roomIndex",bay[lamp]);Sample(.22);
                    int before=(int)Get(face,"LightsOff");
                    Deferred(new Point(x[lamp],y[lamp]),"lamp");
                    Require((int)Get(face,"LightsOff")== (before^(1<<lamp)),"only target lamp toggles, no drag");
                    double half=(double)F("LampPower",lamp);
                    Require(half>0 && half<1,"light fades");
                    Set(face,"LightsOff",0);W("LoadPrefs");Require((int)Get(face,"LightsOff")== (before^(1<<lamp)),"lamp saved");
                    Sample(.4);
                    double final=(double)F("LampPower",lamp);
                    Require(final==0 || final==1,"fade endpoint");taps++;
                }
                Set(face,"roomIndex",0);Sample(.36);
                if(tier==2)continue;
                Deferred(new Point(79,149),"sofa");Sample(1.2);
                var pose=Get(face,"visiblePose");
                Require(Is("ChairActive") && (double)Get(pose,"Seated")>.99,"sat");
                Require(((Point)Get(pose,"LFoot")).Y< -36 && ((Point)Get(pose,"RFoot")).Y< -36,"swing");
                var head=Joint("Head");Down(head);Up(head);Sample(1.2);
                Require(!Is("ChairActive") && !Is("PatLive"),"stand on tap");
                ClickLocal(79,149);Sample(1.4);
                ClickLocal(304,153);Require(Is("ChairExit"),"stand before trip");
                ClickLocal(275,282);Sample(1.12);
                Require(!Is("Travelling") && Is("ChairActive") && (int)Get(face,"CabinIndex")==0,"cancel departure and sit");
                ClickLocal(304,153);Sample(1.12);Sample(1.37);ClickLocal(275,282);
                Require(Is("Travelling") && (int)Get(face,"CabinIndex")==0,"walk back through corridor");
                Sample(2);Require(!Is("Travelling"),"walk back arrived");
                ClickLocal(304,153);CheckTravel(3.30,"room to room");
                Require(Is("InCabin") && (int)Get(face,"CabinIndex")==1 && !Is("ChairActive"),"crossed to room 2");
                if(tier==4){
                    int pianoBefore=sounds.Count(z=>z.StartsWith("Piano/"));
                    Deferred(new Point(66,139),"piano");
                    int note=(int)Get(face,"LastNote");
                    ClickLocal(97,139);Require((int)Get(face,"LastNote")>note,"pitch rises to right");
                    ClickLocal(97,139);ClickLocal(30.5,128);Require((int)Get(face,"LastNote")==49,"sharp key");
                    ClickLocal(62,84);ClickLocal(102,155);ClickLocal(22,139);
                    Require(sounds.Count(z=>z.StartsWith("Piano/"))==pianoBefore+4,"only keys play, no body, bench or drag note");
                    // Independent centre marks from the 1304 x 1224 room plate.
                    int[] natural={0,2,4,5,7,9,11};
                    int notes=0;
                    for(int i=0;i<28;i++){
                        int pitch=48+12*(i/7)+natural[i%7];
                        ClickLocal(25.94+6.177*i,140);
                        Require((int)Get(face,"LastNote")==pitch,"white key "+i+" scale "+scale);
                        notes++;
                        if(i%7==2 || i%7==6)continue;
                        ClickLocal(30.52+6.099*i,128);
                        Require((int)Get(face,"LastNote")==pitch+1,"black key "+i+" scale "+scale);
                        notes++;
                    }
                    Require(notes==48 && sounds.Count(z=>z.StartsWith("Piano/"))==pianoBefore+52,"all 48 keys reachable");
                    Set(face,"EffectsOn",false);ClickLocal(82,138);
                    Require(sounds.Count(z=>z.StartsWith("Piano/"))==pianoBefore+52,"piano muted");
                    Set(face,"EffectsOn",true);
                    ClickLocal(304,153);CheckTravel(3.30,"piano to suite");
                    ClickLocal(20,153);CheckTravel(3.30,"suite to piano");
                }
                ClickLocal(20,153);CheckTravel(3.30,"return");
                ClickLocal(79,149);Sample(1.17);ClickLocal(274,282);Sample(1.10);
                CheckTravel(4.66,"sofa to fishing");
                Require(Is("AtLake"),"back on deck");
                ClickLocal(274,282);CheckTravel(4.1,"to cabin");
            }
        }
        Require(sounds.Count(z=>z.StartsWith("Lamp/"))==taps,"one switch per tap");
        Console.WriteLine("PASS 6 individual lamps x 3 scales, persistence, sofa sitting / rising, 28 white and 20 black keys x 3 scales, drag protection, unskippable transitions.");
    }
    void Serving(){
        RecordSounds();
        Set(Get(face,"Data"),"Lifetime",190000000L);
        Set(face,"AutoFeed",false);W("OpenIsland");Center();Sample(4);
        int served=0;
        foreach(int size in new[]{60,80,100})foreach(bool left in new[]{false,true}){
            Set(face,"FishLeft",left);Set(face,"Scale",size);W("Resize",true);Sample(5.27);
            var top=Stage(new Point(left?295:31,174));
            var target=Stage(new Point(left?179:147,130));
            long start=(long)Get(face,"Stock");
            Down(top);Sample(.25);Up(top);Sample(.01);
            Require(Is("bucketMenu") && !Is("HoldingBowl"),"short click");
            ClosePopup();
            Down(top);Sample(.16);
            Require(!(bool)F("MoveBowl",target),"ordinary drag");
            Up(target);Require(!Is("bucketMenu"),"no opening after movement");
            Down(top);Sample(.47);Require(Is("BowlRaised"),"long press");
            F("MoveBowl",target);win.ReleaseMouseCapture();Sample(.09);
            Require(!Is("HoldingBowl") && (long)Get(face,"Stock")==start,"lost capture");
            Down(top);Sample(.54);F("MoveBowl",target);W("StopBucket");Up(target);
            Require(!Is("HoldingBowl") && (long)Get(face,"Stock")==start,"cancel");
            Down(top);Sample(.61);var miss=Stage(new Point(31,52));F("MoveBowl",miss);Up(miss);
            Require(Is("BowlReturning") && (long)Get(face,"Stock")==start,"returns on miss");
            Sample(.35);
            long end=(long)Get(Get(face,"sea"),"Until");
            Down(top);Sample(.46);Require((bool)F("MoveBowl",target),"drag cursor meal");
            Sample(.28);long time=(long)Get(face,"FishingUtc");
            Up(target);Up(target);
            Require((long)Get(face,"Stock")==start-1 && Is("Busy") && (long)Get(Get(face,"sea"),"Until")==Math.Max(time,end)+1800*TimeSpan.TicksPerSecond,"one bowl exactly +30 min");
            for(int i=0;i<45;i++)Sample(.09);
            Require(!Is("Busy") && Is("Fishing"),"meal done");served++;
        }
        Require(sounds.Count(z=>z.StartsWith("Eat/"))==served*2 && sounds.Count(z=>z.StartsWith("Plip/"))==served,"two bites then cast");
        sounds.Clear();
        double untilBite=((long)Get(Ledger,"Next")-(long)Get(face,"FishingUtc"))/(double)TimeSpan.TicksPerSecond;
        Require(untilBite>1.7,"one upcoming bite");
        Sample(untilBite-1.7);
        for(int j=0;j<74;j++){Sample(.09);F("Animate");}
        foreach(string cue in new[]{"Reel","Catch","Land","Cast","Plip"})
            Require(sounds.Count(z=>z.StartsWith(cue+"/"))==1,"exactly one "+cue+" "+string.Join(" ",sounds));
        Require(sounds.Count(z=>z.StartsWith("Tug/"))==2,"two dips");
        Sample(6*1800+1);Sample(4);
        Require(!(bool)F("DineOnDeck") && (long)Get(face,"Stock")==13,"no automatic extra meal");
        ClickMenu(2,"autoFeed");Require((bool)F("DineOnDeck") && !(bool)F("DineOnDeck") && (long)Get(face,"Stock")==12,"one automatic refill");
        Console.WriteLine("PASS short click, movement, lost capture, cancel, miss and valid manual +30 min x6. Two bites, two dips, single cast, release, catch and splash. Automatic toggle.");
    }

}
