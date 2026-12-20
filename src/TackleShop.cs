using System;
using System.Windows;

namespace Pulse {
    partial class Face {
        static Rect ShopRow(int i){return new Rect(22,90+i*49,444,47);}
        static Rect RodButton(int i){
            var row=ShopRow(i);
            return new Rect(row.X+325,row.Y+6,109,35);
        }
        static bool OnShopButton(Point p,Rect r){
            if(!r.Contains(p))return false;
            // Match the bevel, excluding the blank corners of the card.
            const double radius=13;
            double dx=Math.Max(0,Math.Abs(p.X-r.X-r.Width*.5)-r.Width*.5+radius);
            double dy=Math.Max(0,Math.Abs(p.Y-r.Y-r.Height*.5)-r.Height*.5+radius);
            return dx*dx+dy*dy<=radius*radius;
        }
        string RodCommand(int i){
            if(book.Rod==i)return "";
            return (sea.OwnsRod(i)?"use":"buyRod")+i;
        }
        string ShopHit(){
            for(int i=0;i<Fishery.Rods.Length;i++){
                if(OnShopButton(Hover,RodButton(i)))return RodCommand(i);
            }
            return "";
        }
        bool ShopAction(string key){
            // Never close or reposition the shop. The same slot switches
            // from price to Equip and, only on the next click, to Equipped.
            for(int i=0;i<Fishery.Rods.Length;i++){
                if(key!=RodCommand(i) || key=="")continue;
                if(sea.OwnsRod(i)){
                    if(!sea.EquipRod(i))Notice("未能保存，装备未改变");
                }else if(book.Coins<sea.RodPrice(i)){
                    Notice("还差 "+(sea.RodPrice(i)-book.Coins)+" 金币");
                }else if(!sea.BuyRod(i))Notice("未能保存，金币未扣除");
                return true;
            }
            return false;
        }
    }
}
