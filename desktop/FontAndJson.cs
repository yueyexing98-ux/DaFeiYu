using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using SkiaSharp;

namespace System.Windows.Media {
    internal sealed class Typeface(FontWeight weight) {
        internal readonly FontWeight Weight=weight;
        static SKTypeface Load(){
            using var stream=typeof(Typeface).Assembly.GetManifestResourceStream("HarborRound.ttf");
            return SKTypeface.FromStream(stream)??throw new InvalidOperationException("Missing UI font");
        }
        internal static readonly SKTypeface Native=Load();
    }
    internal sealed class FormattedText {
        readonly string text;
        readonly float size,baseline;
        readonly Typeface type;
        public readonly double Height,Width;
        SKPaint Paint()=>new(){
            Typeface=Typeface.Native,TextSize=size,IsAntialias=true,IsAutohinted=false,
            HintingLevel=SKPaintHinting.NoHinting,SubpixelText=true,FakeBoldText=type.Weight==FontWeight.Bold
        };
        public FormattedText(string value,CultureInfo culture,FlowDirection direction,Typeface font,double px,Brush color,double dpi){
            type=font;size=(float)px;text=value;
            using var paint=Paint();
            Width=paint.MeasureText(text);
            var m=paint.FontMetrics;
            baseline=-m.Ascent;
            Height=m.Descent-m.Ascent;
        }
        public Geometry BuildGeometry(Point origin){
            using var paint=Paint();
            return new Geometry(paint.GetTextPath(text,(float)origin.X,(float)origin.Y+baseline));
        }
    }
}

namespace System.Web.Script.Serialization {
    // Keep Windows v6 saves byte-compatible at the numeric and timestamp
    // level. In particular, ticks must never travel through a double.
    internal sealed class JavaScriptSerializer {
        sealed class LegacyTime:JsonConverter<DateTime> {
            public override DateTime Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options){
                var raw=reader.GetString();
                if(raw.StartsWith("/Date(",StringComparison.Ordinal) && raw.EndsWith(")/",StringComparison.Ordinal))
                    return DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(raw.AsSpan(6,raw.Length-8),CultureInfo.InvariantCulture)).UtcDateTime;
                return reader.GetDateTime();
            }
            public override void Write(Utf8JsonWriter writer,DateTime value,JsonSerializerOptions options){
                var utc=value.ToUniversalTime();
                writer.WriteStringValue("/Date("+new DateTimeOffset(utc).ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)+")/");
            }
        }
        static readonly JsonSerializerOptions Options=new(){
            IncludeFields=true,PropertyNameCaseInsensitive=true,MaxDepth=100,IgnoreReadOnlyProperties=true,
            Converters={new LegacyTime()}
        };
        public int MaxJsonLength {get;set;}=128*1024*1024;
        public string Serialize(object data)=>JsonSerializer.Serialize(data,Options);
        public T Deserialize<T>(string json){
            if(json.Length>MaxJsonLength)throw new JsonException("Input size limit");
            return JsonSerializer.Deserialize<T>(json,Options);
        }
    }
}
