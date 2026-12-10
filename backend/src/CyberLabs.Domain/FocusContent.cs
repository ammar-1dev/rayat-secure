namespace CyberLabs.Domain;
/// <summary>Author-written teaching content, never an assessment answer key.</summary>
public class FocusItem {
 public Guid Id {get;set;}=Guid.NewGuid();
 public string Title {get;set;}="";
 public string TitleEn {get;set;}="";
 public string Text {get;set;}="";
 public string TextEn {get;set;}="";
}
public static class FocusContent {
 public static readonly string[] Kinds=["Checklist","Steps","Reveal","Accordion","Callout"];
 public static bool IsFocus(string kind)=>Kinds.Contains(kind);
 // Zero points is a server rule, not merely a disabled authoring control.
 public static IEnumerable<string> Validate(ContentBlock b,bool publish,string section){
  var location=$"القسم «{section}» / العنصر «{b.Title}»";
  if(b.Points!=0)yield return location+": عناصر التركيز لا تمنح نقاطًا؛ وزّع النقاط على المحتوى أو التقييم الآخر.";
  if(b.AssetId!=null||b.Checkpoints.Count!=0||b.DurationSeconds!=0)yield return location+": هذا عنصر شرح تفاعلي، وليس ملف وسائط أو سؤال فيديو.";
  if(b.FocusItems.Count>20)yield return location+": الحد 20 نقطة داخل العنصر.";
  if(!new[]{"Note","Example","Warning","Summary"}.Contains(b.Tone))yield return location+": طابع الصندوق غير صالح.";
  if(b.FocusItems.Any(i=>i.Title.Length>400||i.TitleEn.Length>400||i.Text.Length>12000||i.TextEn.Length>12000))yield return location+": عنوان النقطة حتى400 محرف والتفصيل حتى12000.";
  if(b.FocusItems.Any(i=>i.Id==Guid.Empty)||b.FocusItems.Select(i=>i.Id).Distinct().Count()!=b.FocusItems.Count)yield return location+": معرّفات النقاط مكررة أو فارغة.";
  if(b.Kind=="Callout"){
   if(b.FocusItems.Count!=0)yield return location+": الصندوق يستخدم محتواه النصي فقط.";
   if(publish&&!RichTextContent.HasText(b.Text))yield return location+": اكتب محتوى المثال أو التنبيه أو الخلاصة.";
  } else if(publish){
   if(b.FocusItems.Count==0)yield return location+": أضف نقطة واحدة على الأقل قبل النشر.";
   if(b.FocusItems.Any(i=>string.IsNullOrWhiteSpace(i.Title)))yield return location+": أكمل عناوين النقاط.";
   if(b.Kind!="Checklist"&&b.FocusItems.Any(i=>!RichTextContent.HasText(i.Text)))yield return location+": أكمل تفسير كل بطاقة أو خطوة قبل النشر.";
  }
 }
}
