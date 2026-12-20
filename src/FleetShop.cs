using System;
using System.Windows;
using System.Windows.Media;

namespace Pulse {
    partial class Face {
        static readonly string[] hullNames={"破旧木船","温馨小艇","海景游艇","豪华游轮"};
        static Rect HullCard(int tier){return new Rect(22+(tier-1)*112,73,107,142);}
        static Rect AutoButton(int i){return new Rect(31+i*149,340,126,33);}
        long FleetNow {get{return (long)Math.Round(Now*TimeSpan.TicksPerSecond);}}
        long fleetSecond=-1,fleetRetry;
        internal bool TickFleet(bool flush=false){
            long now=FleetNow;
            if(!flush && now<fleetRetry)return false;
            int caught=sea.AdvanceFleet(now,flush);
            if(caught<0){
                fleetRetry=now+TimeSpan.TicksPerSecond*10;
                if(page==5 && Island)Notice("自动竿进度保存失败，稍后重试");
                return false;
            }
            fleetRetry=0;
            long second=now/TimeSpan.TicksPerSecond;
            if(page==5 && Island && book.ActiveRods>0 && second!=fleetSecond)PanelDirty=true;
            fleetSecond=second;
            if(caught>0){
                PanelDirty=true;
                Invalidate();
            }
            return true;
        }
        int previewHull;
        static readonly Rect backToFleet=new Rect(129,332,91,39),confirmHull=new Rect(232,332,133,39);
        string FleetHit(){
            for(int i=1;i<=4;i++)if((i!=book.HullTier || previewHull>0) && HullCard(i).Contains(Hover))return "hull"+i;
            if(previewHull!=0){
                if(backToFleet.Contains(Hover))return "backToFleet";
                if(confirmHull.Contains(Hover) && book.Coins>=sea.HullCost(previewHull))return "buyHull";
                return "";
            }
            for(int i=0;i<Fishery.Capacity(book.HullTier);i++){
                if(!OnShopButton(Hover,AutoButton(i)))continue;
                if(i==book.AutoRods)return "buyAuto";
                if(i<book.AutoRods && book.AutoLevels[i]<Fishery.AutoUpgradePrice.Length)return "speed"+i;
            }
            return "";
        }
        // The cradles are bolted to the bow. Keep the longer blank behind
        // the short one so their guides, leaders and floats never cross.
        void AutomaticRods(double offset){
            int count=book.ActiveRods;
            if(count==0 || offset>RoomWidth-163)return;
            bool liner=book.HullTier==4;
            string rim=liner?ShipInk:ShipNavy,metal=liner?ShipBrass:"A7C8BC",
                light=liner?"F4DDB7":ShipCream,paint=liner?ShipNavy:"5C847F",
                trim=liner?"985E70":"F6EBDB";
            At(offset,0);
            Oval(179.8,235.3,12.4,2.4,"69312B30");
            Fill("M169,234 L173,230 L191,227 L191,231 L184,236 L171,237 Z",paint,rim,1.3);
            Fill("M169,234 L174,229 L192,227 L185,232 Z",metal,rim,1.1);
            Rule(170.5,233.8,184.3,232,light,.95);
            Dot(172.4,232.5,.9,rim);Dot(188.2,228.8,.9,rim);
            for(int i=0;i<count;i++){
                bool near=i==count-1 && count>1;
                bool middle=i==1 && count==3;
                double time=Now+i*1.63,seaWave=.52*Wave(time);
                // Nibbles and the final flex follow this rod's saved clock.
                double remaining=(book.Interval(i)-sea.RodElapsed(i))/(double)TimeSpan.TicksPerSecond;
                double bite=.34*Pulse((2.4-remaining)/.39)+.47*Pulse((1.73-remaining)/.33)+
                    Pulse((1.12-remaining)/1.12);
                double snap=Pulse((.56-remaining)/.56);
                var seat=middle?new Point(184,218):near?new Point(176,226):count==1?new Point(184,216):new Point(191,207);
                var tip=new Point((middle?225:near?209:241)+.9*seaWave-1.4*snap,
                    (middle?193:near?212:count==1?184:174)+1.35*seaWave+5.6*bite-8*snap);
                var span=tip-seat;
                var handle=seat+span*.59+new Vector(1,-(near?5.5:8.4)-2.6*bite);
                var tangent=handle-seat;
                double roll=Math.Atan2(tangent.Y,tangent.X)*180/Math.PI;
                double x=(middle?225:near?209:241)+ .66*Math.Sin(time*1.81)+.28*Math.Sin(time*2.9);
                double y=Waterline+(middle?-2.1:near?7.8:-11.6)+.47*Wave(time+.5);
                double dip=5.2*bite-2.8*snap;
                double tilt=2.5*Math.Sin(time*2.61+1)-13*bite+.94*Math.Cos(time*1.37);
                double floatScale=near?.56:.61;
                var bob=new Point(x,y-1.58+dip+.16*Math.Sin(time*2.55-.67));
                var knot=bob+new Vector(15*floatScale*Math.Sin(tilt*Math.PI/180),-15*floatScale*Math.Cos(tilt*Math.PI/180));
                var leader=ArcLine(tip,tip+(knot-tip)*.51+new Vector(-4.1*(1-bite),.8),knot);
                g.DrawGeometry(null,Stroke(B("A2213444"),1.85),leader);
                g.DrawGeometry(null,Stroke(B("EFF3F8E8"),.84),leader);
                At(x,y,near?.42:.49);
                Water(0,0,time+.48,bite,-1);
                g.Pop();
                FloatBody(bob,y,tilt,floatScale,middle?"C87064":near?"DA9958":"4E9D9B",true);
                if(snap>0)Splash(x,y,1-remaining/.56,.46);

                // Stiff lower section, tapered tip and three wrapped guides.
                var blank=ArcLine(seat,handle,tip);
                var lower=ArcLine(seat,seat+(handle-seat)*.5,seat+(handle-seat)*.5+span*.25);
                g.DrawGeometry(null,Stroke(B(rim),2.58),blank);
                g.DrawGeometry(null,Stroke(B(rim),4.15),lower);
                g.DrawGeometry(null,Stroke(B(paint),2.7),lower);
                g.DrawGeometry(null,Stroke(B(light),1.06),blank);
                for(int j=0;j<3;j++){
                    double u=.37+.315*j;
                    var p=seat+2*u*(1-u)*(handle-seat)+u*u*span;
                    Dot(p.X+.42,p.Y+1.05,1.52-j*.12,rim);
                    Dot(p.X+.42,p.Y+.36,.92-j*.12,metal);
                }
                double baseY=near?232.4:229.8;
                Rule(seat.X-2,baseY,seat.X,seat.Y,rim,6);
                Rule(seat.X-2,baseY,seat.X,seat.Y,metal,4);
                Rule(seat.X-3,baseY-.6,seat.X-1,seat.Y,light,.95);
                if(!near)Rule(seat.X-3.5,baseY-4,seat.X+.5,baseY-3,paint,1.3);
                At(seat.X,seat.Y,1,roll);
                Box(-8,-2.5,22,5,2,B(paint),rim);
                Box(-5,-3.4,10,6.8,1.5,B(trim),rim);
                Rule(-4,-2.2,4,-2.2,light,.84);
                Dot(0,.42,1.76,rim);Dot(0,.3,1.03,metal);
                Rule(11,-2,11,2,metal,1.6);
                At(8.2,count>1 && i==0?-5:5,1,29+12*seaWave+(1-Ease(remaining/1.16))*720);
                Dot(0,0,5.22,rim);Dot(0,0,4.08,metal);Dot(0,0,2.84,paint);
                Rule(0,0,3.5,0,light,1.15);
                Dot(0,0,1.16,light);Dot(3.8,0,1.32,rim);
                g.Pop();g.Pop();
            }
            g.Pop();
        }
        internal bool FleetAction(string key){
            if(!Island || page!=5)return false;
            if(key=="backToFleet"){previewHull=0;return true;}
            if(key=="buyHull"){
                int selected=previewHull;
                if(selected<2 || selected>4 || sea.OwnsHull(selected))return true;
                if(book.Coins>=sea.HullCost(selected) && TickFleet(true)){
                    if(sea.BuyHull(selected)){previewHull=0;ChangeHull();}
                    else Notice("未能保存，金币未扣除");
                }
                return true;
            }
            for(int i=0;i<book.ActiveRods && previewHull==0;i++){
                if(key!="speed"+i)continue;
                int level=book.AutoLevels[i];
                if(level>=Fishery.AutoUpgradePrice.Length)return true;
                int cost=Fishery.AutoUpgradePrice[level];
                if(book.Coins<cost)Notice("还差 "+(cost-book.Coins)+" 金币");
                else if(TickFleet(true) && !sea.UpgradeAutoRod(i))Notice("未能保存，金币未扣除");
                return true;
            }
            if(key=="buyAuto" && previewHull==0){
                if(book.AutoRods>=Fishery.Capacity(book.HullTier))return true;
                if(book.Coins<sea.AutoRodCost)Notice("还差 "+(sea.AutoRodCost-book.Coins)+" 金币");
                else if(TickFleet(true)){
                    if(!sea.BuyAutoRod())Notice("未能保存，金币未扣除");
                    else Notice("自动竿已装好，开始钓鱼");
                }
                return true;
            }
            if(key==null || key.Length!=5 || !key.StartsWith("hull") || key[4]<'1' || key[4]>'4')return false;
            int tier=key[4]-'0';
            previewHull=sea.OwnsHull(tier)?0:tier;
            if(previewHull==0 && book.HullTier!=tier && TickFleet(true)){
                if(sea.SwitchHull(tier))ChangeHull();
                else Notice("未能保存，船只未切换");
            }
            return true;
        }
        void HullIcon(int tier,double x,double y){
            Plate(BoatOffset+tier-1,new Rect(x-49,y-50,98,98));
        }
        void HullOffer(string hit){
            int i=previewHull-1,price=sea.HullCost(previewHull);
            bool ready=book.Coins>=price;
            string note="船舱 × "+i+"      自动竿位 × "+Fishery.Capacity(previewHull);
            Text(hullNames[i],243,261,17,UiInk,bold,.5);
            Text(note,243,292,13,UiSea,medium,.5);
            Button(backToFleet,"backToFleet","返回",false,true);
            KeyCap(confirmHull,ready,hit=="buyHull",14);
            Text(price<Fishery.HullPrice[i]?"补差":"购买",248,352,14,ready?UiCream:UiSoft,bold);
            Coin(297,352,7);Text(price.ToString(),333,352,13.5,ready?UiSun:UiRust,bold,.5);
        }
        void FleetPanel(){
            string hit=Hit();
            int capacity=Fishery.Capacity(book.HullTier);
            for(int i=1;i<=4;i++){
                var r=HullCard(i);
                bool selected=(previewHull>0?previewHull:book.HullTier)==i;
                UiTile(r,13,selected,hit=="hull"+i);
                double cx=r.Left+r.Width*.5;
                HullIcon(i,cx,r.Top+45);
                Text(hullNames[i-1],cx,r.Top+92,14,selected?UiRust:UiInk,bold,.5);
                if(sea.OwnsHull(i)){
                    string status=book.HullTier==i?"使用中":"已拥有";
                    Text(status,cx,r.Top+117,12,UiSea,medium,.5);
                }else{
                    Coin(cx-21,r.Top+117,6.6);
                    Text(sea.HullCost(i).ToString(),cx+7,r.Top+117,13,UiRust,bold,.5);
                }
                if(book.HullTier==i)Emblem(Symbol.Check,r.Right-13,r.Y+13,17.8);
            }
            UiDivider(24,228,464);
            if(previewHull!=0){HullOffer(hit);return;}
            if(PanelNotice==""){
                Text("自动竿",25,244,14,UiInk,bold);
                Text(book.ActiveRods>0?"不耗米饭 · 升级后上钩更快，也更容易钓到好鱼":"不耗米饭 · 离开甲板也能钓鱼",461,244,12,UiSea,medium,1);
            }
            for(int i=0;i<3;i++){
                double x=23+149*i,cx=x+71;
                bool own=i<book.AutoRods,active=i<book.ActiveRods,open=i<capacity;
                int level=book.AutoLevels[i];
                bool max=level>=Fishery.AutoUpgradePrice.Length;
                UiTile(new Rect(x,261,142,121),12,active,false);
                if(!own && (!open || i>book.AutoRods)){
                    Emblem(Symbol.Lock,cx,304,30);
                    Text(!open?hullNames[i+1]+"解锁":"先购买前一根",cx,340,12,UiSoft,medium,.5);
                    continue;
                }
                if(!own){
                    Emblem(Symbol.Rod,cx,292,36);
                    Text("自动竿",cx,321,13,UiInk,bold,.5);
                }else{
                    Text("自动竿",x+11,280,13,UiInk,bold);
                    Text((level+1)+" 级",x+130,280,12,UiSea,medium,1);
                    Emblem(active?Symbol.Float:Symbol.Lock,cx-34,304,18);
                    Text(active?"钓鱼中":"已暂停",cx+10,304,13,active?UiSea:UiSoft,medium,.5);
                    long period=book.Interval(i),elapsed=Math.Min(period,sea.RodElapsed(i));
                    Meter(x+11,326,70,4,(double)elapsed/period,active?null:UiRust);
                    Text(TimeLeft(period-elapsed),x+131,328,11,UiSoft,medium,1);
                    if(!active || max){
                        Text(!active?hullNames[i+1]+"恢复":"已满级",cx,356,12,UiSoft,medium,.5);
                        continue;
                    }
                }
                int price=own?Fishery.AutoUpgradePrice[level]:sea.AutoRodCost;
                bool afford=book.Coins>=price;
                KeyCap(AutoButton(i),afford,hit==(own?"speed"+i:"buyAuto"),12);
                Text(own?"升级":"购买",x+22,356,13,afford?UiCream:UiSoft,bold);
                Coin(x+67,356,6.6);
                Text(price.ToString(),x+102,356,13,afford?UiSun:UiRust,bold,.5);
            }
        }
    }
}
