using System;
using System.Globalization;

namespace Pulse {
    sealed partial class Fishery {
        // Values in the art gallery never control the sprite scale, price,
        // species roll, gear bonus or the ten bite deadlines. See fish/MEASUREMENTS.md.
        internal struct Specimen {
            internal readonly int Millimetres,Grams;
            internal Specimen(int length,int mass){Millimetres=length;Grams=mass;}
            internal bool Known {get{return Millimetres>0 && Grams>0;}}
            static string Number(double value,string format){
                return value.ToString(format,CultureInfo.InvariantCulture);
            }
            internal static string LengthText(int mm){
                if(mm<=0)return "—";
                return mm<1000?Number(mm/10.0,"0.#")+" cm":Number(mm/1000.0,"0.###")+" m";
            }
            internal static string MassText(int grams){
                if(grams<=0)return "—";
                if(grams<1000)return grams+" g";
                if(grams<1000000)return Number(grams/1000.0,"0.###")+" kg";
                return Number(grams/1000000.0,"0.###")+" 吨";
            }
            internal string Label {get{return Known?LengthText(Millimetres)+"  ·  "+MassText(Grams):"暂无测量记录";}}
        }
        internal sealed class Growth {
            internal readonly int Min,Mid,Max,Limit;
            internal readonly double A,B;
            internal Growth(int min,int mid,int max,int cap,double a,double b){
                Min=min*10;Mid=mid*10;Max=max*10;Limit=cap;A=a;B=b;
            }
            internal Specimen Sample(Random r){
                // Individual body condition varies mildly around an allometric
                // length/weight curve. Bound length first to avoid a pile-up
                // of giant catches clipped to one and the same maximum mass.
                double a=A*(1+.095*(r.NextDouble()-r.NextDouble()));
                double upper=Math.Pow(Limit/a,1/B)*10;
                int hi=Math.Min(Max,(int)Math.Floor(upper));
                int mid=Math.Min(Mid,hi);
                double u=r.NextDouble();
                double x=u<.55?mid-(mid-Min)*Math.Pow(1-u/.55,1.51):
                    mid+(hi-mid)*Math.Pow((u-.55)/.45,2.34);
                int mm=Math.Max(Min,Math.Min(hi,(int)Math.Round(x)));
                int grams=(int)Math.Round(a*Math.Pow(mm/10.0,B));
                return new Specimen(mm,Math.Max(1,Math.Min(Limit,grams)));
            }
        }
        // Min, typical and maximum centimetres, hard mass limit in grams, a, b.
        internal static readonly Growth[] Curves={
            new Growth(30,63,132,34000,0.00933,3.05), // 0 条纹鲈
            new Growth(24,53,100,13500,0.00933,3.03), // 1 虹鳟
            new Growth(82,170,393,360000,0.004670106,3), // 2 大西洋鲟
            new Growth(19,31,60,4000,0.01148,3.04), // 3 黑海鲈
            new Growth(26,54,98,22000,0.01479,2.96), // 4 红鲷
            new Growth(40,97,174,39000,0.01175,2.88), // 5 鲯鳅
            new Growth(53,113,137,75000,0.01995,3.01), // 6 月亮鱼
            new Growth(45,118,216,180000,0.01413,3.03), // 7 黄鳍金枪鱼
            new Growth(95,224,361,520000,0.0038,3.14), // 8 剑鱼
            new Growth(15,26,36,480,0.0055,3.1), // 9 大西洋鲱
            new Growth(12,20,31,240,0.00372,3.17), // 10 油胡瓜鱼
            new Growth(13,21,33,480,0.00776,3.1), // 11 太平洋沙丁鱼
            new Growth(25,59,99,14000,0.01072,2.97), // 12 蓝鱼
            new Growth(37,82,134,34000,0.01023,3.03), // 13 大西洋鲑
            new Growth(27,48,90,11500,0.00603,3.16), // 14 夏鲆
            new Growth(28,49,73,6900,0.01148,3.08), // 15 粉红鲑
            new Growth(49,85,141,58000,0.01047,3.04), // 16 帝王鲑
            new Growth(42,105,178,45000,0.0049,3.11), // 17 军曹鱼
            new Growth(81,142,249,158000,0.00295,3.18), // 18 绿鲟
            new Growth(35,79,131,22000,0.00316,3.19), // 19 短吻鲟
            new Growth(105,248,442,580000,0.00501,3.05), // 20 大齿锯鳐
            new Growth(14,25,43,1800,0.01698,3.02), // 21 菱鲷
            new Growth(24,42,64,5800,0.02239,2.88), // 22 灰鳞鲀
            new Growth(21,34,58,3100,0.01514,2.95), // 23 朱红笛鲷
            new Growth(49,98,178,75000,0.01778,2.91), // 24 高体鰤
            new Growth(20,37,65,4000,0.01514,2.95), // 25 黄尾笛鲷
            new Growth(41,83,143,80000,0.01047,3.05), // 26 黑石斑鱼
            new Growth(20,41,67,4400,0.01,3.09), // 27 金丝平鲉
            new Growth(29,58,116,22000,0.01445,3.01), // 28 红石斑鱼
            new Growth(35,76,121,28000,0.00776,3.11), // 29 金方头鱼
            new Growth(26,59,99,17500,0.01,3.09), // 30 黄眼平鲉
            new Growth(38,75,114,22000,0.0138,2.99), // 31 美洲鮟鱇
            new Growth(95,219,301,150000,0.00347,3.1), // 32 路氏双髻鲨
            new Growth(18,32,42,990,0.00631,3.07), // 33 大西洋鲭
            new Growth(35,79,183,92000,0.00676,3.08), // 34 大西洋鳕
            new Growth(25,54,98,13500,0.00661,3.08), // 35 黑线鳕
            new Growth(37,70,99,12000,0.01096,2.99), // 36 裸盖鱼
            new Growth(54,124,209,71000,0.00288,3.16), // 37 刺鲅
            new Growth(65,128,242,330000,0.00631,3.14), // 38 太平洋大比目鱼
            new Growth(45,84,121,9000,0.00288,3.07), // 39 白斑角鲨
            new Growth(80,173,282,440000,0.01349,3.03), // 40 蓝鳍金枪鱼
            new Growth(137,253,389,490000,0.00646,3.03), // 41 短鳍鲭鲨
            new Growth(151,218,262,210000,0.0055,3.15), // 42 条纹马林鱼
            new Growth(180,354,443,340000,0.00832,2.86), // 43 长尾鲨
            new Growth(180,307,409,620000,0.00427,3.12), // 44 蓝马林鱼
            new Growth(19,32,50,1800,0.00955,3.09), // 45 太平洋红鲉
            new Growth(26,51,85,6900,0.00646,3.1), // 46 蓝线方头鱼
            new Growth(26,59,99,26000,0.01072,3.11), // 47 鲣鱼
            new Growth(80,131,182,62000,0.00501,3.06), // 48 黑鳍鲨
            new Growth(110,177,236,117000,0.00479,3.07), // 49 铅灰真鲨
            new Growth(64,139,232,205000,0.01318,3.03), // 50 大眼金枪鱼
            new Growth(42,88,151,35600,0.00389,3.12), // 51 长蛇齿单线鱼
            new Growth(37,74,103,5300,0.00186,3.2), // 52 大西洋绵鳚
            new Growth(39,82,160,44000,0.00912,3.02), // 53 大耳马鲛
            new Growth(160,374,547,1800000,0.00871,3.05), // 54 大白鲨
            new Growth(225,415,534,2200000,0.01,3.04), // 55 巨型蝠鲼
            new Growth(97,184,266,165000,0.00562,3.06), // 56 远洋白鳍鲨
            new Growth(65,139,255,172000,0.008459682,3), // 57 墨西哥湾鲟
            new Growth(37,91,129,23000,0.00417,3.19), // 58 大西洋狼鱼
            new Growth(40,82,131,18500,0.00263,3.23), // 59 冬鳐
            new Growth(540,820,1030,9050000,0.008,3), // 60 小须鲸
            new Growth(930,1330,1485,40800000,0.012244898,3), // 61 灰鲸
            new Growth(290,404,460,1900000,0.020733884,3), // 62 白鲸
            new Growth(435,680,949,9900000,0.011757812,3), // 63 虎鲸
            new Growth(427,460,526,1600000,0.011303155,3), // 64 独角鲸
            new Growth(920,1420,1750,36000000,0.00708563,3), // 65 座头鲸
            new Growth(1130,1360,1580,40800000,0.010358566,3), // 66 抹香鲸
            new Growth(1570,2430,2980,149000000,0.005642242,3), // 67 蓝鲸
        };
        public partial class Ledger {
            // The seed and per-species ordinals reproduce every new specimen in
            // constant space. A sale removes the oldest fish of that species.
            // Older inventories have no measurements. Do not backfill guesses.
            public int SizeSeed;
            public int[] Measured=new int[Count],LongestMm=new int[Count],HeaviestG=new int[Count];
            internal void CopyMeasurements(){
                Measured=(int[])Measured.Clone();LongestMm=(int[])LongestMm.Clone();
                HeaviestG=(int[])HeaviestG.Clone();
            }
            internal bool MeasurementReady(){
                if(SizeSeed<0 || Measured==null || Measured.Length!=Count || LongestMm==null ||
                   LongestMm.Length!=Count || HeaviestG==null || HeaviestG.Length!=Count)return false;
                for(int i=0;i<Count;i++){
                    if(Measured[i]<0 || Measured[i]>Caught[i])return false;
                    if(Measured[i]==0){
                        if(LongestMm[i]!=0 || HeaviestG[i]!=0)return false;
                    }else if(SizeSeed==0 || LongestMm[i]<Curves[i].Min || LongestMm[i]>Curves[i].Max ||
                             HeaviestG[i]<1 || HeaviestG[i]>Curves[i].Limit)return false;
                }
                return true;
            }
            Specimen AtNumber(int id,int serial){
                int key=unchecked(SizeSeed^(id+1)*1327217885^serial*187733219);
                return Curves[id].Sample(new Random(key));
            }
            internal Specimen InBasket(int id,int index=0){
                if(id<0 || id>=Count || index<0 || index>=Bag[id] || index>=Measured[id])
                    return new Specimen();
                return AtNumber(id,Measured[id]-index);
            }
            internal void Land(int id,int seed){
                if(SizeSeed==0)SizeSeed=seed;
                Caught[id]++;Bag[id]++;LastFish=id;
                var fish=AtNumber(id,++Measured[id]);
                LongestMm[id]=Math.Max(LongestMm[id],fish.Millimetres);
                HeaviestG[id]=Math.Max(HeaviestG[id],fish.Grams);
            }
        }
        readonly int sizeSeed;
    }
}
