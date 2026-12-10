namespace CyberLabs.Domain;
public record BudgetPart(string Kind,Guid Id,string Title,decimal Points);
public record BudgetRow(string Scope,Guid? ModuleId,Guid? SectionId,string Title,decimal Allowed,decimal Used,List<BudgetPart> Items){
 public decimal Remaining=>Allowed-Used;
 public string Status=>Used>Allowed?"Exceeded":Used<Allowed?"Incomplete":"Balanced";
 public string Message=>$"{Title}: المسموح {Allowed} نقطة؛ الموزع {Used}؛ "+(Used>Allowed?$"التجاوز {Used-Allowed} نقطة.":$"المتبقي {Allowed-Used} نقطة.");
}
public static class PointBudgets{
 public static List<BudgetRow> Inspect(Lab lab,Definition d){
  var rows=new List<BudgetRow>();
  rows.Add(new("Lab",null,null,$"اللاب «{lab.Name}»",lab.TotalPoints,d.Modules.Sum(m=>m.Points)+(d.FinalTest?.Points??0),d.Modules.Select(m=>new BudgetPart("Module",m.Id,m.Name,m.Points)).Concat(d.FinalTest is {} f?[new BudgetPart("FinalTest",f.Id,f.Title,f.Points)]:[]).ToList()));
  foreach(var m in d.Modules){
   rows.Add(new("Module",m.Id,null,$"الوحدة «{m.Name}»",m.Points,m.Sections.Sum(s=>s.Points),m.Sections.Select(s=>new BudgetPart("Section",s.Id,s.Title,s.Points)).ToList()));
   foreach(var s in m.Sections){
    var title=$"الوحدة «{m.Name}» / القسم «{s.Title}»";
    if(CatalogRules.Shared(s)&&s.Managed.Choices.Count>0)foreach(var choice in s.Managed.Choices)rows.Add(Section(s,m.Id,title+$" / البديل «{choice.Title}»",choice));
    else rows.Add(Section(s,m.Id,title));
   }
  }
  if(d.FinalTest is {} final)rows.Add(Section(final,null,$"الاختبار النهائي «{final.Title}»"));
  return rows;
 }
 private static BudgetRow Section(Section s,Guid? moduleId,string title,CatalogTaskChoice? choice=null){
  var parts=s.Practice.Select(p=>new BudgetPart("Practice",p.Id,p.Text,p.Points)).ToList();
  foreach(var b in s.Blocks){parts.Add(new("Block",b.Id,string.IsNullOrWhiteSpace(b.Title)?b.Kind:b.Title,b.Points));parts.AddRange(b.Checkpoints.Select(c=>new BudgetPart("Checkpoint",c.Id,$"{b.Title} / تفتيش {c.Seconds}ث: {c.Question.Text}",c.Points)));}
  // Without rich blocks, the remaining budget belongs to the core explanation/test/task.
  if(s.Blocks.Count==0){
   if(s.Type=="Task"&&ManagedRules.Flexible(s)){var flags=choice?.Flags??(s.Flags.Count>0?s.Flags:s.TaskVariants.FirstOrDefault()?.Flags??[]);parts.InsertRange(0,flags.Select(f=>new BudgetPart("Flag",f.Id,f.Title,f.Points)));}
   else parts.Insert(0,new("Core",s.Id,"النشاط الأساسي",Math.Max(0,s.Points-s.Practice.Sum(p=>p.Points))));
  }
  return new("Section",moduleId,s.Id,title,s.Points,parts.Sum(p=>p.Points),parts);
 }
}
