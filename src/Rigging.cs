using System;
using System.IO;
using System.Linq;

namespace Pulse {
    sealed partial class Fishery {
        // Legacy fields are only read when importing v1–v6. The v7 ledger
        // stores the refund as coins and never serializes the retired items.
        public sealed class OldParts {
            public int[] GearLevel=new int[4],GearXp=new int[4];
            public int GearMask=0,Starlight=0;
            public long GearCoins=0;
        }
        static readonly int[][] Fees={
            new[]{60,80,140,240,420},new[]{90,90,135,190,285},
            new[]{70,90,160,245,365},new[]{150,150,230,325,465}
        };
        Ledger ReadLegacy(string file){
            string raw=File.ReadAllText(file);
            var ledger=json.Deserialize<Ledger>(raw);
            var parts=json.Deserialize<OldParts>(raw);
            if(ledger==null || parts==null || parts.GearLevel==null || parts.GearLevel.Length!=4 ||
               parts.GearXp==null || parts.GearXp.Length!=4 || parts.GearMask<0 || parts.GearMask>15 ||
               parts.GearCoins<0 || parts.Starlight<0 || parts.Starlight>85 || ledger.Coins<0 ||
               ledger.Caught==null || ledger.OverflowBowls!=0)throw new InvalidDataException();
            int equipped=0;
            for(int i=0;i<4;i++){
                int level=parts.GearLevel[i];
                bool worn=(parts.GearMask&(1<<i))!=0;
                if(level<0 || level>Fees[i].Length || parts.GearXp[i]<0 ||
                   (level==0 && (worn || parts.GearXp[i]!=0)))throw new InvalidDataException();
                if(worn)equipped++;
                ledger.Coins=checked(ledger.Coins+Fees[i].Take(level).Sum());
            }
            if(equipped>(ledger.Caught.Sum(x=>(long)x)>=20?2:1))throw new InvalidDataException();
            return ledger;
        }
        public partial class Ledger {
            internal bool ConvertRods(){
                if(Rod<0 || Rod>2 || OwnedRods<1 || OwnedRods>7 || AutoRods<0 || AutoRods>2 ||
                   AutoProgress==null || (AutoProgress.Length!=2 && (AutoProgress.Length!=3 || AutoProgress[2]!=0)) ||
                   (Version==6 && AutoRods>Math.Max(0,UnlockedHull-2)))return false;
                Array.Resize(ref AutoProgress,3);
                AutoLevels=new int[3];
                Rod*=2;
                OwnedRods=(OwnedRods&1)|((OwnedRods&2)<<1)|((OwnedRods&4)<<2);
                Version=VersionNow;
                return Ready();
            }
        }
    }
}
