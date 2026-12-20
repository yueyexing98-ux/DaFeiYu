using System;
using System.IO;
using System.Threading;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pulse {
    partial class Face {
        // The hull, deck fittings, cabin door and cel-shaded art share a palette.
        const string ShipInk="283550",ShipNavy="405475",ShipCream="FFF6E5",
            ShipWood="DFBD94",ShipBrass="D5AB70",ShipOak="906854",ShipSea="7FA8A1",
            DustBlue="8098B2";

        // Publish a full plate for crossings, and a single cropped view for
        // each settled camera. Only immutable WPF resources leave the worker.
        static BitmapImage MarineResource(string key){
            var bitmap=new BitmapImage();
            using(var stream=typeof(Face).Assembly.GetManifestResourceStream(key)){
                if(stream==null)throw new FileNotFoundException(key);
                bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
                bitmap.StreamSource=stream;bitmap.EndInit();
            }
            bitmap.Freeze();return bitmap;
        }
        sealed class InteriorPlate {
            internal DrawingGroup All;
            internal DrawingGroup[] Views;
            internal BitmapSource[] Light;
            // Sample the real hole once, keeping the solid foreground (lamps,
            // mullions, headboard) out of the window's click target.
            readonly bool[] glass=new bool[326*104];
            internal bool IsGlass(Point point){
                return point.X>=0 && point.X<326 && point.Y>=0 && point.Y<104 &&
                    glass[(int)point.X+(int)point.Y*326];
            }
            void CaptureGlass(BitmapSource image){
                const int stride=1304*4;
                var bytes=new byte[stride*104*4];
                var rgba=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
                rgba.CopyPixels(new Int32Rect(0,0,1304,416),bytes,stride,0);
                for(int i=0;i<glass.Length;i++)glass[i]=bytes[(i/326*4+2)*stride+(i%326*4+2)*4+3]<110;
            }
            static DrawingGroup Room(BitmapSource image,double x){
                var result=new DrawingGroup();
                RenderOptions.SetBitmapScalingMode(result,BitmapScalingMode.HighQuality);
                using(var dc=result.Open())dc.DrawImage(image,new Rect(x,0,image.PixelWidth*.25,RoomHeight));
                result.Freeze();return result;
            }
            // A grayscale diffuse pass identifies only the real cabin surfaces
            // that can see the sun. Exclude the base ambient and tint the rest.
            static BitmapSource Exposure(BitmapSource light,int tier,int bay){
                const int w=1304,h=1224;
                var weights=new byte[w*h];
                var grayscale=new FormatConvertedBitmap(light,PixelFormats.Gray8,null,0);
                grayscale.CopyPixels(new Int32Rect(bay*w,0,w,h),weights,w,0);
                var palette=new Color[256];
                for(int i=0;i<palette.Length;i++){
                    byte a=(byte)Math.Round(255*Math.Pow(Math.Max(0,(i-66)/189.0),1.18));
                    palette[i]=Color.FromArgb(a,255,(byte)(tier==4?215:238),(byte)(tier==4?155:184));
                }
                var pixels=BitmapSource.Create(w,h,96,96,PixelFormats.Indexed8,new BitmapPalette(palette),weights,w);
                pixels.Freeze();return pixels;
            }
            internal InteriorPlate(int tier){
                string asset=tier==2?"launch":tier==3?"yacht":"liner";
                var photo=MarineResource("room-"+asset);
                var sun=MarineResource("sun-"+asset);
                int count=tier-1;
                if(photo.PixelWidth!=count*1304 || photo.PixelHeight!=1224 ||
                   sun.PixelWidth!=photo.PixelWidth || sun.PixelHeight!=1224)
                    throw new InvalidDataException("Invalid room resource "+asset);
                All=Room(photo,0);
                Views=new DrawingGroup[count];Light=new BitmapSource[count];
                for(int i=0;i<count;i++){
                    var view=new CroppedBitmap(photo,new Int32Rect(1304*i,0,1304,1224));
                    view.Freeze();
                    if(i>0 && i==count-1)CaptureGlass(view);
                    Views[i]=count==1?All:Room(view,i*RoomWidth);
                    if(i==0 || i==count-1)Light[i]=Exposure(sun,tier,i);
                }
            }
        }
        static readonly Lazy<InteriorPlate>[] interiors=Enumerable.Range(2,3)
            .Select(t=>new Lazy<InteriorPlate>(()=>new InteriorPlate(t))).ToArray();
        static DrawingGroup CabinArt(int tier){return interiors[tier-2].Value.All;}
        static int preparingArt;
        static volatile bool artWarm;
        internal void WarmArt(){
            if(artWarm || Interlocked.Exchange(ref preparingArt,1)!=0)return;
            int selected=ViewTier;
            // Prioritise the current ship before the tray and first window
            // finish initialising. Never publish a partially populated cache.
            var worker=new Thread(new ThreadStart(delegate{
                try{
                    if(selected>=2)CabinArt(selected);
                    var harbor=harborImages.Value;var evening=nightHarbor.Value;
                    for(int t=2;t<=4;t++)CabinArt(t);
                    for(int fish=0;fish<Fishery.Count;fish++)FishBounds(fish);
                    artWarm=true;
                }catch(Exception e){System.Diagnostics.Trace.WriteLine(e);}
            }));
            worker.IsBackground=true;
            worker.Name="Cabin and fish artwork";
            worker.Priority=ThreadPriority.BelowNormal;
#if !PORTABLE
            worker.SetApartmentState(ApartmentState.STA);
#endif
            worker.Start();
        }
    }
}
