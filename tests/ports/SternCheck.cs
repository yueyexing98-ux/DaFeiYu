using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Collections.Generic;

partial class LiveWidget {
    // Sample the actual output around the old midpoint, including bangs and
    // tail. Comparing world positions alone misses a reflected drawing.
    void QuietSea(string movie) {
        const int w=652,h=612;
        Set(Get(face,"Data"),"Lifetime",1016827654L);
        Set(face,"FishLeft",true);Set(face,"AutoFeed",true);
        W("OpenIsland");Sample(1);
        if((long)Get(Ledger,"Meals")==0)Require((bool)F("DineOnDeck"),"preview meal");
        Sample(6);
        var backdrop=new LinearGradientBrush(Color.FromRgb(24,48,68),Color.FromRgb(17,29,51),70);
        using(var sink=File.Create(movie)){
            var bytes=new byte[w*h*4];
            Set(Ledger,"UnlockedHull",4);
            Sample(.02);Sample(2.4);
            var daylight=new LinearGradientBrush(Color.FromRgb(255,249,237),Color.FromRgb(219,235,242),70);
            for(int tier=1;tier<=4;tier++){
                Set(face,"FishLeft",tier%2==1);
                Set(Ledger,"HullTier",tier);Set(Ledger,"AutoRods",tier-1);
                for(int i=0;i<(tier==1?360:180);i++){
                    Sample(1.0/60);
                    using(var dc=scene.RenderOpen()){
                        dc.DrawRectangle(tier%2==1?backdrop:daylight,null,new Rect(0,0,326,306));
                        F("OnRender",dc);
                    }
                    var bmp=new RenderTargetBitmap(w,h,192,192,PixelFormats.Pbgra32);
                    bmp.Render(scene);bmp.CopyPixels(bytes,w*4,0);
                    sink.Write(bytes,0,bytes.Length);
                }
            }

        }
    }
    void CheckWaterline(){
        const int w=652,h=612;
        byte[] px=new byte[w*h*4];
        int columns=0,frames=0;
        for(int tier=1;tier<=4;tier++){
            Set(Ledger,"HullTier",tier);
            foreach(bool left in new[]{false,true}){
                Set(face,"FishLeft",left);
                int bow=tier==4?155:tier==3?116:tier==2?122:125;
                for(int k=0;k<60;k++){
                    Sample(.137);
                    var bmp=new RenderTargetBitmap(w,h,192,192,PixelFormats.Pbgra32);
                    bmp.Render(scene);bmp.CopyPixels(px,w*4,0);frames++;
                    for(int col=2;col<bow*2;col++){
                        int x=left?w-1-col:col;
                        // The water and hull must cover one continuous opaque
                        // interval, independent of the contour and swell phase.
                        int from=555,to=col<(bow-20)*2?596:588;
                        for(int y=from;y<=to;y++)
                            if(px[(w*y+x)*4+3]<=100)Require(false,"open seam tier "+tier+" @ "+x+","+y+" t "+clock);
                        columns++;
                    }
                }
            }
        }
        Console.WriteLine("PASS solid hull and wave contact, 4 hulls, both directions, "+frames+" sampled frames, "+columns+" columns.");
    }
    void SternCheck(){
        string output=Environment.GetEnvironmentVariable("PULSE_FRAME_DIR");
        if(!String.IsNullOrEmpty(output))Directory.CreateDirectory(output);
        Set(Ledger,"UnlockedHull",4);Set(Ledger,"HullTier",1);
        Set(face,"AutoFeed",false);W("OpenIsland");Sample(4);
        CheckWaterline();
        Set(Ledger,"HullTier",1);
        const int width=652,height=612;
        foreach(bool left in new[]{false,true}){
            Set(face,"FishLeft",left);
            foreach(bool home in new[]{true,false}){
                string tag=(left?"left-":"right-")+(home?"stern":"deck");
                double begin=clock;
                F("IslandAction",home?"tab4":"tab0");
                int[] changes=new int[36];
                byte[] last=null;
                var costs=new List<double>();
                for(int i=0;i<=36;i++){
                    double time=1.76+(i-18)/60.0;
                    var sw=Stopwatch.StartNew();
                    Sample(begin+time-clock);
                    costs.Add(sw.Elapsed.TotalMilliseconds);
                    var bmp=new RenderTargetBitmap(width,height,192,192,PixelFormats.Pbgra32);
                    bmp.Render(scene);
                    if(!String.IsNullOrEmpty(output) && i>=16 && i<=20){
                        var png=new PngBitmapEncoder();
                        png.Frames.Add(BitmapFrame.Create(bmp));
                        using(var f=File.Create(Path.Combine(output,tag+"-"+i+".png")))png.Save(f);
                    }
                    var px=new byte[width*height*4];
                    bmp.CopyPixels(px,width*4,0);
                    if(last!=null){
                        int sum=0;
                        for(int y=98;y<340;y++)for(int x=122;x<534;x++){
                            int at=(y*width+x)*4;
                            int jump=0;
                            for(int c=0;c<4;c++)jump+=Math.Abs(px[at+c]-last[at+c]);
                            if(jump>92)sum++;
                        }
                        changes[i-1]=sum;
                    }
                    last=px;
                }
                var near=changes.Skip(16).Take(4).ToArray();
                int normal=changes.OrderBy(v=>v).ElementAt(18);
                int peak=near.Max();
                Console.WriteLine("{0}: head area changed pixels median={1} midpoint={2} peak={3} ratio={4:0.00}, pose CPU median={5:0.00}ms",tag,normal,String.Join(",",near),peak,(double)peak/Math.Max(1,normal),costs.OrderBy(v=>v).ElementAt(18));
                Require(peak<Math.Max(800,normal*2.65),tag+" reflected geometry jumped at midpoint");
                Sample(begin+3.56-clock);
                Require(!Is("Travelling") && Is("InCabin")==home,"same timed arrival");
                Sample(.44);
            }
        }
    }
}
