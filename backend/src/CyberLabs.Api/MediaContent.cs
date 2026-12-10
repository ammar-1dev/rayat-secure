using System.Buffers.Binary;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using ImageMagick;
using CyberLabs.Domain;
namespace CyberLabs.Api;

// Local format validation and image normalization. This is NOT malware scanning.
public static class MediaContent {
 public const long ImageLimit=20L*1024*1024, VideoLimit=256L*1024*1024, TemplateLimit=1024L*1024;
 public static readonly string[] ImageExtensions=[".jpg",".jpeg",".jfif",".png",".webp",".gif",".bmp",".tif",".tiff",".ico",".heic",".heif",".avif",".svg"];
 public static readonly string[] VideoExtensions=[".mp4",".m4v",".mov",".webm"];
 static readonly SemaphoreSlim imageSlots=new(2,2);
 static readonly object initialization=new();static bool initialized;
 public static void Initialize(){lock(initialization){if(initialized)return;var files=ImageMagick.Configuration.ConfigurationFiles.Default;files.Policy.Data=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"MediaPolicy","policy.xml"));MagickNET.Initialize(files);ResourceLimits.Width=16000;ResourceLimits.Height=16000;ResourceLimits.Area=40000000;ResourceLimits.Memory=256UL*1024*1024;ResourceLimits.Disk=0;ResourceLimits.Thread=2;ResourceLimits.ListLength=32;ResourceLimits.MaxProfileSize=4UL*1024*1024;initialized=true;}}
 public static long Limit(string purpose)=>purpose==ReferenceRules.Pdf?ReferenceRules.PdfBytes:purpose is ReferenceRules.Learning or ReferenceRules.Grading?ReferenceRules.PayloadBytes:purpose=="TaskZip"?ZipTasks.MaxBytes:purpose is "Video" or "WelcomeVideo"?VideoLimit:purpose=="TaskTemplate"?TemplateLimit:ImageLimit;
 public static void CheckExtension(string purpose,string extension){var allowed=purpose==ReferenceRules.Pdf?new[]{".pdf"}:purpose is ReferenceRules.Learning or ReferenceRules.Grading?new[]{".json"}:purpose=="TaskZip"?new[]{".zip"}:purpose=="WelcomeVideo"?new[]{".mp4",".webm"}:purpose=="Video"?VideoExtensions:purpose=="TaskTemplate"?[".txt"]:ImageExtensions;Rules.Require(allowed.Contains(extension),"صيغة غير مدعومة. المسموح: "+string.Join(", ",allowed),"FILE_TYPE_UNSUPPORTED",415);}
 static MagickFormat ImageFormat(string ext)=>ext switch{".jpg" or ".jpeg" or ".jfif"=>MagickFormat.Jpeg,".png"=>MagickFormat.Png,".webp"=>MagickFormat.WebP,".gif"=>MagickFormat.Gif,".bmp"=>MagickFormat.Bmp,".tif" or ".tiff"=>MagickFormat.Tiff,".ico"=>MagickFormat.Ico,".heic" or ".heif"=>MagickFormat.Heic,".avif"=>MagickFormat.Avif,".svg"=>MagickFormat.Msvg,_=>throw new DomainError("FILE_TYPE_UNSUPPORTED","صيغة صورة غير مدعومة.",415)};
 public static async Task NormalizeImage(string source,string destination,string extension,CancellationToken ct,uint maxWidth=16000,uint maxHeight=16000,ulong maxPixels=40000000){
  Rules.Require(await imageSlots.WaitAsync(TimeSpan.FromSeconds(5),ct),"معالجة الصور مشغولة؛ حاول بعد قليل.","MEDIA_BUSY",503);
  try{Initialize();ct.ThrowIfCancellationRequested();var bytes=await File.ReadAllBytesAsync(source,ct);if(extension==".svg")ValidateSvg(bytes);
   var settings=new MagickReadSettings{Format=ImageFormat(extension),FrameIndex=0,FrameCount=1};
   using var image=new MagickImage();image.Ping(bytes,settings);Dimensions(image.Width,image.Height);Rules.Require(image.Width<=maxWidth&&image.Height<=maxHeight&&(ulong)image.Width*image.Height<=maxPixels,"أبعاد صورة الكابتشا حتى1024×512 بكسل.","IMAGE_DIMENSIONS",413);image.Read(bytes,settings);Dimensions(image.Width,image.Height);Rules.Require(image.Width<=maxWidth&&image.Height<=maxHeight&&(ulong)image.Width*image.Height<=maxPixels,"أبعاد صورة الكابتشا حتى1024×512 بكسل.","IMAGE_DIMENSIONS",413);image.AutoOrient();image.Strip();image.Format=MagickFormat.WebP;image.Quality=90;
   // A new raster image is written: uploaded SVG/script/metadata is never served.
   var normalized=image.ToByteArray(MagickFormat.WebP);Rules.Require(normalized.Length<=ImageLimit,"الصورة الناتجة كبيرة جدًا؛ قلّل أبعاد الصورة.","IMAGE_TOO_LARGE",413);ct.ThrowIfCancellationRequested();await File.WriteAllBytesAsync(destination,normalized,ct);
  }catch(MagickException ex){Console.Error.WriteLine("Image decode failed ({0}): {1}",extension,ex.Message);throw new DomainError("IMAGE_DECODE_FAILED","تعذر قراءة الصورة بهذه الصيغة. قد تكون تالفة أو بترميز غير مدعوم؛ جرّب تصديرها كـ PNG أو JPEG أو WebP. تغيير الامتداد وحده لا يحوّل الملف.",415);}
  finally{imageSlots.Release();}
 }
 static void Dimensions(uint width,uint height)=>Rules.Require(width>0&&height>0&&width<=16000&&height<=16000&&(ulong)width*height<=40000000,"أبعاد الصورة تتجاوز الحد: 16000 لكل جانب و40 مليون بكسل إجمالًا.","IMAGE_DIMENSIONS",413);
 public static void ValidateSvg(byte[] bytes){
  Rules.Require(bytes.Length<=TemplateLimit,"SVG أكبر من 1MB؛ صدّره كصورة نقطية.","SVG_TOO_LARGE",413);
  try{using var ms=new MemoryStream(bytes);using var reader=XmlReader.Create(ms,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=TemplateLimit});var doc=XDocument.Load(reader);Rules.Require(doc.Root?.Name.LocalName=="svg","ليس ملف SVG صالحًا.","SVG_UNSAFE",415);
   var elements=new HashSet<string>(["svg","g","path","rect","circle","ellipse","line","polyline","polygon","text","tspan","defs","linearGradient","radialGradient","stop","clipPath","mask","title","desc","use"]);
   foreach(var el in doc.Root!.DescendantsAndSelf()){
    Rules.Require(elements.Contains(el.Name.LocalName)&&(el.Name.NamespaceName==""||el.Name.NamespaceName=="http://www.w3.org/2000/svg"),"SVG يتضمن عنصرًا نشطًا أو غير مدعوم؛ صدّره كـ PNG.","SVG_UNSAFE",415);
    foreach(var a in el.Attributes()){if(a.IsNamespaceDeclaration)continue;var n=a.Name.LocalName;var v=a.Value;Rules.Require(!n.StartsWith("on",StringComparison.OrdinalIgnoreCase)&&!v.Contains('\\')&&!v.Contains('@'),"SVG نشط غير مقبول؛ صدّره كـ PNG.","SVG_UNSAFE",415);
     if(n is "href" or "src")Rules.Require(Regex.IsMatch(v,"^#[A-Za-z_][A-Za-z0-9_.-]*$"),"SVG لا يسمح بروابط أو صور خارجية.","SVG_UNSAFE",415);
     var stripped=Regex.Replace(v,"url\\(\\s*['\"]?#[A-Za-z_][A-Za-z0-9_.-]*['\"]?\\s*\\)","",RegexOptions.IgnoreCase);
     Rules.Require(!Regex.IsMatch(stripped,"url\\s*\\(|https?:|file:|data:|javascript:|expression\\s*\\(",RegexOptions.IgnoreCase),"SVG يحتوي مرجعًا خارجيًا أو محتوى نشطًا.","SVG_UNSAFE",415);
    }
   }
  }catch(XmlException){throw new DomainError("SVG_UNSAFE","SVG غير صالح أو يتضمن تعريفات XML خارجية غير مسموحة.",415);}
 }
 public static async Task ValidateTemplate(string path,CancellationToken ct){string text;try{text=await File.ReadAllTextAsync(path,new UTF8Encoding(false,true),ct);}catch(DecoderFallbackException){throw new DomainError("TEXT_ENCODING_INVALID","قالب المهمة يجب أن يكون TXT بترميز UTF-8.",415);}Rules.Require(!text.Contains('\0')&&new[]{"{{FLAG}}","{{FLAG_BASE64}}","{{FLAG_HEX}}"}.Any(text.Contains),"قالب المهمة يحتاج {{FLAG}} أو {{FLAG_BASE64}} أو {{FLAG_HEX}}.","TEMPLATE_PLACEHOLDER_REQUIRED");}
 public static double VideoDuration(string path,string extension){try{using var stream=File.OpenRead(path);var seconds=extension==".webm"?WebmDuration(stream):Mp4Duration(stream);Rules.Require(double.IsFinite(seconds)&&seconds>0&&seconds<=7200,"مدة الفيديو يجب أن تكون أكبر من صفر وألا تتجاوز ساعتين.","VIDEO_DURATION_INVALID");return seconds;}catch(EndOfStreamException){throw new DomainError("VIDEO_CORRUPT","الفيديو مقطوع أو غير مكتمل؛ أعد تصديره ورفعه.",415);}}
 static double Mp4Duration(Stream f){
  var visited=0;IEnumerable<(string type,long offset,long length)> Boxes(long start,long end){f.Position=start;var h=new byte[16];while(f.Position+8<=end){Rules.Require(++visited<=20000,"بنية الفيديو معقدة جدًا.","VIDEO_CORRUPT",415);f.ReadExactly(h.AsSpan(0,8));long size=BinaryPrimitives.ReadUInt32BigEndian(h.AsSpan(0,4));var kind=Encoding.ASCII.GetString(h,4,4);long hs=8;if(size==1){f.ReadExactly(h.AsSpan(8,8));var big=BinaryPrimitives.ReadUInt64BigEndian(h.AsSpan(8,8));Rules.Require(big<=long.MaxValue,"حجم فيديو غير صالح.","VIDEO_CORRUPT",415);size=(long)big;hs=16;}else if(size==0)size=end-f.Position+8;var offset=f.Position;Rules.Require(size>=hs&&size-hs<=end-offset,"الفيديو تالف أو غير مكتمل.","VIDEO_CORRUPT",415);yield return(kind,offset,size-hs);f.Position=offset+size-hs;}}
  var movie=Boxes(0,f.Length).FirstOrDefault(x=>x.type=="moov");Rules.Require(movie.type!=null,"لا يوجد فهرس moov. أعد تصدير الفيديو بصيغة MP4.","VIDEO_INDEX_MISSING",415);var boxes=Boxes(movie.offset,movie.offset+movie.length).ToList();var header=boxes.FirstOrDefault(x=>x.type=="mvhd");Rules.Require(header.type!=null&&header.length>=20,"توقيت الفيديو غير موجود.","VIDEO_DURATION_MISSING",415);f.Position=header.offset;var b=new byte[(int)Math.Min(40,header.length)];f.ReadExactly(b);uint scale;ulong ticks;
  if(b[0]==0){scale=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(12,4));ticks=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(16,4));}else{Rules.Require(b[0]==1&&b.Length>=32,"توقيت MP4 غير مدعوم.","VIDEO_CORRUPT",415);scale=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(20,4));ticks=BinaryPrimitives.ReadUInt64BigEndian(b.AsSpan(24,8));}
  var hasVideo=false;foreach(var track in boxes.Where(x=>x.type=="trak")){var mdia=Boxes(track.offset,track.offset+track.length).FirstOrDefault(x=>x.type=="mdia");if(mdia.type==null)continue;var hdlr=Boxes(mdia.offset,mdia.offset+mdia.length).FirstOrDefault(x=>x.type=="hdlr");if(hdlr.type==null||hdlr.length<12)continue;f.Position=hdlr.offset+8;var type=new byte[4];f.ReadExactly(type);hasVideo|=Encoding.ASCII.GetString(type)=="vide";}
  Rules.Require(hasVideo,"الملف لا يحتوي مسار فيديو؛ الملفات الصوتية وحدها ليست فيديو.","VIDEO_TRACK_MISSING",415);return scale==0?0:(double)ticks/scale;
 }
 static double WebmDuration(Stream f){
  var visited=0;(ulong value,int width,bool unknown) Vint(bool id){var first=f.ReadByte();if(first<0)throw new EndOfStreamException();int width=1,mask=128;while(width<=8&&(first&mask)==0){width++;mask>>=1;}Rules.Require(width<=(id?4:8),"بنية WebM غير صالحة.","VIDEO_CORRUPT",415);ulong v=(ulong)(id?first:first&(mask-1));for(var i=1;i<width;i++){var n=f.ReadByte();if(n<0)throw new EndOfStreamException();v=(v<<8)|(uint)n;}return(v,width,!id&&v==((1UL<<(7*width))-1));}
  IEnumerable<(ulong id,long offset,long end)> Elements(long start,long end){f.Position=start;while(f.Position<end){Rules.Require(++visited<=20000,"بنية WebM معقدة جدًا.","VIDEO_CORRUPT",415);var id=Vint(true).value;var size=Vint(false);var offset=f.Position;Rules.Require(size.unknown||size.value<=(ulong)(end-offset),"WebM مقطوع أو تالف.","VIDEO_CORRUPT",415);var next=size.unknown?end:offset+(long)size.value;yield return(id,offset,next);f.Position=next;}}
  ulong UInt(long offset,long end){Rules.Require(end-offset is >0 and <=8,"قيمة WebM غير صالحة.","VIDEO_CORRUPT",415);f.Position=offset;ulong x=0;for(var i=offset;i<end;i++)x=(x<<8)|(byte)f.ReadByte();return x;}
  var roots=Elements(0,f.Length).ToList();var ebml=roots.FirstOrDefault(e=>e.id==0x1a45dfa3);Rules.Require(ebml.id!=0,"ليس ملف WebM.","VIDEO_CORRUPT",415);var doc=Elements(ebml.offset,ebml.end).FirstOrDefault(e=>e.id==0x4282);Rules.Require(doc.id!=0&&doc.end-doc.offset==4,"نوع WebM غير صالح.","VIDEO_CORRUPT",415);f.Position=doc.offset;var dt=new byte[4];f.ReadExactly(dt);Rules.Require(Encoding.ASCII.GetString(dt)=="webm","ملف Matroska ليس WebM؛ صدّره بصيغة WebM أو MP4.","VIDEO_CORRUPT",415);
  var segment=roots.FirstOrDefault(e=>e.id==0x18538067);Rules.Require(segment.id!=0,"مقطع WebM مفقود.","VIDEO_CORRUPT",415);var meta=Elements(segment.offset,segment.end).ToList();var info=meta.FirstOrDefault(e=>e.id==0x1549a966);Rules.Require(info.id!=0,"مدة WebM غير متاحة.","VIDEO_DURATION_MISSING",415);double duration=0;ulong scale=1000000;
  foreach(var e in Elements(info.offset,info.end).ToList()){if(e.id==0x2ad7b1)scale=UInt(e.offset,e.end);if(e.id==0x4489){Rules.Require(e.end-e.offset is 4 or 8,"توقيت WebM غير صالح.","VIDEO_CORRUPT",415);f.Position=e.offset;var b=new byte[e.end-e.offset];f.ReadExactly(b);duration=b.Length==4?BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32BigEndian(b)):BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64BigEndian(b));}}
  var tracks=meta.FirstOrDefault(e=>e.id==0x1654ae6b);var hasVideo=false;if(tracks.id!=0)foreach(var tr in Elements(tracks.offset,tracks.end).Where(e=>e.id==0xae).ToList())foreach(var t in Elements(tr.offset,tr.end).ToList())if(t.id==0x83&&UInt(t.offset,t.end)==1)hasVideo=true;
  Rules.Require(hasVideo,"WebM لا يحتوي مسار فيديو.","VIDEO_TRACK_MISSING",415);Rules.Require(duration>0,"WebM لا يتضمن مدة ثابتة. أعد تصديره قبل الرفع.","VIDEO_DURATION_MISSING",415);return duration*scale/1000000000d;
 }
}
