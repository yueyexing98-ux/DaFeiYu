using System;
using System.IO;
using SkiaSharp;

namespace System.Windows.Media.Imaging {
    internal enum BitmapCacheOption {OnLoad}
    internal enum PixelFormats { Bgra32,Pbgra32,Indexed8,Gray8 }
    internal sealed class BitmapPalette(Color[] colors) {
        internal readonly Color[] Colors=colors;
    }
    // Crops are immutable views over the same decoded sheet. This keeps a
    // three-room ship and the 68 fish from being decoded for every camera.
    internal class BitmapSource {
        internal SKBitmap Pixels;
        internal Int32Rect Region;
        internal PixelFormats Format=PixelFormats.Pbgra32;
        public int PixelWidth=>Region.Width;
        public int PixelHeight=>Region.Height;
        public void Freeze()=>Pixels.SetImmutable();
        internal void Use(SKBitmap bitmap){
            Pixels=bitmap??throw new InvalidDataException("Invalid PNG");
            Region=new Int32Rect(0,0,bitmap.Width,bitmap.Height);
        }
        internal void Draw(SKCanvas canvas,SKRect destination,SKPaint paint){
            var r=Region;
            canvas.DrawBitmap(Pixels,SKRect.Create(r.X,r.Y,r.Width,r.Height),destination,paint);
        }
        static uint Premultiply(uint pixel){
            uint alpha=pixel>>24;
            if(alpha==255 || alpha==0)return alpha==0?0:pixel;
            return (pixel&0xff000000) | ((((pixel>>16)&255)*alpha+127)/255<<16) |
                ((((pixel>>8)&255)*alpha+127)/255<<8) | ((pixel&255)*alpha+127)/255;
        }
        static uint Unpremultiply(uint pixel){
            uint alpha=pixel>>24;
            if(alpha==0 || alpha==255)return pixel;
            return (pixel&0xff000000) | ((((pixel>>16)&255)*255+alpha/2)/alpha<<16) |
                ((((pixel>>8)&255)*255+alpha/2)/alpha<<8) | ((pixel&255)*255+alpha/2)/alpha;
        }
        internal unsafe static BitmapSource Create(int width,int height,double dx,double dy,PixelFormats format,BitmapPalette palette,byte[] raw,int stride){
            var pixels=new SKBitmap(width,height,SKColorType.Bgra8888,SKAlphaType.Premul);
            var lookup=palette==null?null:Array.ConvertAll(palette.Colors,c=>Premultiply((uint)c.Native));
            fixed(byte* bytes=raw){
                for(int y=0;y<height;y++){
                    var dest=(uint*)((byte*)pixels.GetPixels()+pixels.RowBytes*y);
                    var source=bytes+y*stride;
                    for(int x=0;x<width;x++){
                        dest[x]=format==PixelFormats.Indexed8?lookup[source[x]]:Premultiply(((uint*)source)[x]);
                    }
                }
            }
            pixels.NotifyPixelsChanged();
            var result=new BitmapSource();result.Use(pixels);return result;
        }
        public void CopyPixels(Array dst,int stride,int start)=>CopyPixels(new Int32Rect(0,0,PixelWidth,PixelHeight),dst,stride,start);
        public unsafe void CopyPixels(Int32Rect crop,Array dst,int stride,int start){
            if(crop.X<0 || crop.Y<0 || crop.Width<0 || crop.Height<0 || (long)crop.X+crop.Width>PixelWidth ||
               (long)crop.Y+crop.Height>PixelHeight || stride<(long)crop.Width*(Format==PixelFormats.Gray8?1:4) ||
               start<0 || start+(long)stride*crop.Height>Buffer.ByteLength(dst))throw new ArgumentOutOfRangeException(nameof(crop));
            byte[] bytes=dst as byte[]??new byte[Buffer.ByteLength(dst)];
            var top=(byte*)Pixels.GetPixels()+(Region.Y+crop.Y)*Pixels.RowBytes+4*(Region.X+crop.X);
            fixed(byte* target=bytes){
                for(int y=0;y<crop.Height;y++){
                    var input=(uint*)(top+y*Pixels.RowBytes);
                    var row=target+start+y*stride;
                    if(Format==PixelFormats.Gray8){
                        for(int x=0;x<crop.Width;x++)row[x]=(byte)input[x];
                    }else if(Format==PixelFormats.Bgra32){
                        for(int x=0;x<crop.Width;x++)((uint*)row)[x]=Unpremultiply(input[x]);
                    }else Buffer.MemoryCopy(input,row,stride,4*crop.Width);
                }
            }
            GC.KeepAlive(Pixels);
            if(bytes!=dst)Buffer.BlockCopy(bytes,start,dst,start,stride*crop.Height);
        }
    }
    internal sealed class CroppedBitmap:BitmapSource {
        internal CroppedBitmap(BitmapSource parent,Int32Rect crop){
            if(crop.X<0 || crop.Y<0 || crop.Width<=0 || crop.Height<=0 ||
               (long)crop.X+crop.Width>parent.PixelWidth || (long)crop.Y+crop.Height>parent.PixelHeight)
                throw new ArgumentOutOfRangeException(nameof(crop));
            Pixels=parent.Pixels;Format=parent.Format;
            Region=crop with {X=parent.Region.X+crop.X,Y=parent.Region.Y+crop.Y};
        }
    }
    internal sealed class BitmapImage:BitmapSource {
        internal BitmapCacheOption CacheOption {get;set;}
        internal Stream StreamSource;
        internal void BeginInit(){}
        internal void EndInit(){
            using var stream=new SKManagedStream(StreamSource,false);
            using var codec=SKCodec.Create(stream);
            if(codec==null)throw new InvalidDataException("Cannot decode PNG");
            Use(SKBitmap.Decode(codec,new SKImageInfo(codec.Info.Width,codec.Info.Height,SKColorType.Bgra8888,SKAlphaType.Premul)));
            StreamSource=null;
        }
    }
    internal sealed class FormatConvertedBitmap:BitmapSource {
        internal FormatConvertedBitmap(BitmapSource source,PixelFormats format,BitmapPalette palette,double threshold){
            Pixels=source.Pixels;Region=source.Region;Format=format;
        }
    }
}
