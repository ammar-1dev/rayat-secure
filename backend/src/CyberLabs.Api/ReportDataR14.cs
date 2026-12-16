using System.Data;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace CyberLabs.Api;

/// <summary>Allowlisted read-only projections; never accepts SQL/table/column expressions.</summary>
public static class ReportDataR14 {
 static DomainError Large()=>new("REPORT_TOO_LARGE","تجاوز التقرير5000صف؛ ضيّق النطاق بالمجموعات أو الغرف أو اللاب أو التاريخ.",422);
 public static IQueryable<Room> Rooms(User u,AppDb db)=>db.Rooms.AsNoTracking().Where(r=>u.Role!="Doctor"||r.DoctorId==u.Id);
 public static async Task Access(ReportRequestR14 x,User u,AppDb db,CancellationToken ct){
  ReportingR14.Validate(x,u);
  if(x.RoomIds.Count>0){var rooms=await db.Rooms.AsNoTracking().Where(r=>x.RoomIds.Contains(r.Id)).ToListAsync(ct);Rules.Require(rooms.Count==x.RoomIds.Count,"غرفة مختارة غير متاحة.","NOT_FOUND",404);foreach(var r in rooms)Security.ManageRoom(u,r);}
  if(x.GroupIds.Count>0)Rules.Require(await db.StudentGroups.CountAsync(g=>x.GroupIds.Contains(g.Id),ct)==x.GroupIds.Count,"مجموعة مختارة غير متاحة.","NOT_FOUND",404);
  if(x.StudentIds.Count>0)Rules.Require(await db.Users.CountAsync(p=>p.Role=="Student"&&x.StudentIds.Contains(p.Id),ct)==x.StudentIds.Count,"طالب مختار غير متاح.","NOT_FOUND",404);
  if(x.LabIds.Count>0){Rules.Require(await db.Labs.CountAsync(l=>x.LabIds.Contains(l.Id),ct)==x.LabIds.Count,"لاب مختار غير متاح.","NOT_FOUND",404);if(u.Role=="Doctor")Rules.Require(await db.Labs.CountAsync(l=>x.LabIds.Contains(l.Id)&&db.RoomLabs.Any(rl=>rl.LabId==l.Id&&db.Rooms.Any(r=>r.Id==rl.RoomId&&r.DoctorId==u.Id)),ct)==x.LabIds.Count,"نتائج الدكتور تخص لابات غرفه المسموح بها فقط.","FORBIDDEN",403);}
 }
 public static async Task Reauthorize(ReportRequestR14 request,User actor,AppDb db,IEnumerable<Guid> rooms,bool requiresAdmin,CancellationToken ct){
  ReportingR14.Staff(actor);Rules.Require(!requiresAdmin||ReportingR14.IsAdmin(actor),"تغيرت صلاحية الحساب؛ هذا التقرير يحتاج الإدارة.","FORBIDDEN",403);await Access(request,actor,db,ct);var ids=rooms.Distinct().ToList();if(actor.Role=="Doctor")Rules.Require(await Rooms(actor,db).CountAsync(r=>ids.Contains(r.Id),ct)==ids.Count,"تغيرت صلاحية غرفة من بيانات التقرير؛ أعد إنشاء تقرير بالنطاق الحالي.","FORBIDDEN",403);
 }
 static IQueryable<User> People(ReportRequestR14 x,AppDb db,bool roomFilter=true){
  var q=db.Users.AsNoTracking().Where(p=>p.Role=="Student");
  if(x.StudentIds.Count>0)q=q.Where(p=>x.StudentIds.Contains(p.Id));
  if(x.GroupIds.Count>0)q=q.Where(p=>db.StudentGroupMembers.Any(m=>m.StudentId==p.Id&&x.GroupIds.Contains(m.GroupId)&&db.StudentGroups.Any(g=>g.Id==m.GroupId&&g.DeletedAt==null)));
  if(roomFilter&&x.RoomIds.Count>0)q=q.Where(p=>db.Members.Any(m=>m.StudentId==p.Id&&x.RoomIds.Contains(m.RoomId)));
  if(x.Search!=""){var term=x.Search.Trim();q=q.Where(p=>p.FullName.Contains(term)||p.Username.Contains(term)||(p.UniversityId!=null&&p.UniversityId.Contains(term)));}
  if(x.Program!="")q=q.Where(p=>p.StudyProgram==x.Program);if(x.Year.HasValue)q=q.Where(p=>p.AcademicYear==x.Year);
  if(x.StudentState!="all")q=q.Where(p=>p.Active==(x.StudentState=="active"));return q;
 }
 static async Task<Dictionary<Guid,ReportPersonR14>> LoadPeople(IQueryable<User> query,ReportRequestR14 x,CancellationToken ct){
  var email=x.Columns.Contains("email");var values=await query.OrderBy(p=>p.Username).ThenBy(p=>p.Id).Take(ReportingR14.MaxRows+1).Select(p=>new ReportPersonR14(p.Id,p.FullName,p.UniversityId??"",p.Username,p.StudyProgram,p.AcademicYear,p.Active,p.Approval,p.CreatedAt,email?p.Email??"":"")).ToListAsync(ct);if(values.Count>ReportingR14.MaxRows)throw Large();return values.ToDictionary(p=>p.Id);
 }
 static Dictionary<string,string> Person(ReportPersonR14 p,Dictionary<Guid,string> groups)=>new(){["fullName"]=p.FullName,["universityId"]=p.UniversityId,["username"]=p.Username,["program"]=ReportingR14.ProgramName(p.Program),["year"]=p.Year.ToString(),["active"]=p.Active?"نشط":"غير نشط",["approval"]=ReportingR14.Status(p.Approval),["email"]=p.Email,["groups"]=groups.GetValueOrDefault(p.Id,"—"),["createdAt"]=ReportingR14.Utc(p.CreatedAt)};
 static async Task<Dictionary<Guid,string>> GroupLabels(IEnumerable<Guid> ids,ReportRequestR14 x,AppDb db,CancellationToken ct){
  if(!x.Columns.Contains("groups"))return [];var users=ids.ToList();var rows=await(from m in db.StudentGroupMembers.AsNoTracking() join g in db.StudentGroups.AsNoTracking() on m.GroupId equals g.Id where users.Contains(m.StudentId)&&g.DeletedAt==null orderby g.Name,g.Id select new{m.StudentId,g.Name}).Take(50001).ToListAsync(ct);Rules.Require(rows.Count<=50000,"ارتباطات المجموعات كثيرة؛ قلّل الطلاب أو أزل عمود المجموعات الحالية.","REPORT_TOO_LARGE",422);return rows.GroupBy(r=>r.StudentId).ToDictionary(g=>g.Key,g=>string.Join(" • ",g.Select(x=>x.Name)));
 }
 static IQueryable<Run> Runs(ReportRequestR14 x,User u,AppDb db,IQueryable<User> people){
  var q=db.Runs.AsNoTracking().Where(r=>people.Any(p=>p.Id==r.StudentId)&&(u.Role!="Doctor"||r.RoomId!=null&&db.Rooms.Any(room=>room.Id==r.RoomId&&room.DoctorId==u.Id)));
  if(x.Scope=="general")q=q.Where(r=>r.RoomId==null);else if(x.Scope=="rooms")q=q.Where(r=>r.RoomId!=null);if(x.RoomIds.Count>0)q=q.Where(r=>r.RoomId!=null&&x.RoomIds.Contains(r.RoomId.Value));if(x.LabIds.Count>0)q=q.Where(r=>x.LabIds.Contains(r.LabId));return q;
 }
 static string Filters(ReportRequestR14 x)=>$"الغرف: {x.RoomIds.Count} • المجموعات: {x.GroupIds.Count} • الطلاب المحددون: {x.StudentIds.Count} • اللابات: {x.LabIds.Count} • من: {(x.FromDate==""?"البداية":x.FromDate)} • إلى: {(x.ToDate==""?"الآن":x.ToDate)} • UTC • النطاق: "+x.Scope+(x.Search==""?"":" • البحث: "+x.Search)+(x.AttemptPolicy=="latest"?" • آخر محاولة مطابقة لكل تشغيل وقسم":"");
 public static async Task<ReportSnapshotR14> Build(ReportRequestR14 x,User actor,AppDb db,CancellationToken ct){
  await Access(x,actor,db,ct);await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);await db.Database.ExecuteSqlRawAsync("SET TRANSACTION READ ONLY",ct);
  var d=ReportingR14.Dataset(x.Dataset);var s=new ReportSnapshotR14{Dataset=x.Dataset,Title=x.Title.Trim()==""?d.Label:x.Title.Trim(),Institution=x.Institution.Trim(),Columns=ReportingR14.Columns(x,actor).ToList(),Filters=Filters(x),RequiresAdmin=x.Columns.Contains("email")};
  var people=People(x,db);var from=ReportingR14.Date(x.FromDate);var until=ReportingR14.Date(x.ToDate)?.AddDays(1);var now=DateTime.UtcNow;
  s.Notes.Add("الهوية والعضوية الحالية تُلتقطان وقت التجهيز، لا وقت بدء الاختبار. بيانات الغرفة من جمهورها المثبت، ولا يغير التقرير أي حساب أو نتيجة أو مؤقت.");
  if(x.GroupIds.Count>0&&x.Dataset is not("groups" or "rooms"))s.Notes.Add("فلتر المجموعات هنا تقاطع مع العضوية الحالية، وليس إعادة بناء جمهور غرفة قديم. مجموعات استهداف الغرفة بأسمائها المحفوظة عمود مستقل.");
  if(x.Dataset=="student-detail"){await BuildDetailed(x,actor,db,s,ct);}
  else if(x.Dataset=="students"){
   var q=people;if(from.HasValue)q=q.Where(p=>p.CreatedAt>=from);if(until.HasValue)q=q.Where(p=>p.CreatedAt<until);
   var persons=await LoadPeople(q,x,ct);var labels=await GroupLabels(persons.Keys,x,db,ct);var ids=persons.Keys.ToList();var counts=x.Columns.Contains("groupCount")?await db.StudentGroupMembers.Where(m=>ids.Contains(m.StudentId)&&db.StudentGroups.Any(g=>g.Id==m.GroupId&&g.DeletedAt==null)).GroupBy(m=>m.StudentId).Select(g=>new{Id=g.Key,Count=g.Count()}).ToDictionaryAsync(g=>g.Id,g=>g.Count,ct):new Dictionary<Guid,int>();
   foreach(var p in persons.Values){var row=Person(p,labels);row["groupCount"]=counts.GetValueOrDefault(p.Id).ToString();s.Rows.Add(row);}
  }else if(x.Dataset=="groups"){
   var q=db.StudentGroups.AsNoTracking().AsQueryable();if(!x.IncludeArchivedGroups)q=q.Where(g=>g.DeletedAt==null);if(x.GroupIds.Count>0)q=q.Where(g=>x.GroupIds.Contains(g.Id));if(x.Search!="")q=q.Where(g=>g.Name.Contains(x.Search));if(from.HasValue)q=q.Where(g=>g.UpdatedAt>=from);if(until.HasValue)q=q.Where(g=>g.UpdatedAt<until);
   var rows=await(from g in q join owner in db.Users.AsNoTracking() on g.OwnerId equals owner.Id orderby g.Name,g.Id select new{g,owner.FullName,owner.Role,Count=db.StudentGroupMembers.Count(m=>m.GroupId==g.Id)}).Take(ReportingR14.MaxRows+1).ToListAsync(ct);if(rows.Count>ReportingR14.MaxRows)throw Large();
   foreach(var r in rows)s.Rows.Add(new(){["group"]=r.g.Name,["owner"]=r.FullName,["ownerRole"]=ReportingR14.Status(r.Role),["members"]=r.Count.ToString(),["revision"]=r.g.Revision.ToString(),["updatedAt"]=ReportingR14.Utc(r.g.UpdatedAt),["archived"]=r.g.DeletedAt==null?"متاحة":"مؤرشفة"});
  }else if(x.Dataset=="memberships"){
   // Explicit membership pairs; group filtering is applied on this row, not via an OR expansion.
   var groups=db.StudentGroups.AsNoTracking().Where(g=>x.IncludeArchivedGroups||g.DeletedAt==null);if(x.GroupIds.Count>0)groups=groups.Where(g=>x.GroupIds.Contains(g.Id));if(from.HasValue)groups=groups.Where(g=>g.UpdatedAt>=from);if(until.HasValue)groups=groups.Where(g=>g.UpdatedAt<until);
   var memberPeople=People(CloneWithoutGroupFilter(x),db);var rows=await(from m in db.StudentGroupMembers.AsNoTracking() join g in groups on m.GroupId equals g.Id join owner in db.Users.AsNoTracking() on g.OwnerId equals owner.Id where memberPeople.Any(p=>p.Id==m.StudentId) orderby g.Name,m.StudentId select new{m.StudentId,Group=g.Name,g.Revision,Owner=owner.FullName}).Take(ReportingR14.MaxRows+1).ToListAsync(ct);if(rows.Count>ReportingR14.MaxRows)throw Large();var ids=rows.Select(r=>r.StudentId).Distinct().ToList();var persons=await LoadPeople(db.Users.AsNoTracking().Where(p=>ids.Contains(p.Id)),x,ct);var labels=await GroupLabels(ids,x,db,ct);
   foreach(var r in rows){var row=Person(persons[r.StudentId],labels);row["group"]=r.Group;row["revision"]=r.Revision.ToString();row["owner"]=r.Owner;s.Rows.Add(row);}
  }else if(x.Dataset is "rooms" or "room-members"){
   var q=Rooms(actor,db);if(x.RoomIds.Count>0)q=q.Where(r=>x.RoomIds.Contains(r.Id));if(from.HasValue)q=q.Where(r=>r.CreatedAt>=from);if(until.HasValue)q=q.Where(r=>r.CreatedAt<until);
   if(x.Dataset=="rooms"){
    if(x.Search!="")q=q.Where(r=>r.Name.Contains(x.Search));if(x.GroupIds.Count>0)q=q.Where(r=>db.RoomGroupSelections.Any(g=>g.RoomId==r.Id&&x.GroupIds.Contains(g.GroupId)));
    if(x.RoomState=="Expired")q=q.Where(r=>r.Status=="Expired"||r.Status=="Active"&&r.ExpiresAt<=now);else if(x.RoomState=="Active")q=q.Where(r=>r.Status=="Active"&&r.ExpiresAt>now);else if(x.RoomState!="all")q=q.Where(r=>r.Status==x.RoomState);
   }
   var rooms=await q.OrderBy(r=>r.Name).ThenBy(r=>r.Id).Take(ReportingR14.MaxRows+1).ToListAsync(ct);if(rooms.Count>ReportingR14.MaxRows)throw Large();var roomIds=rooms.Select(r=>r.Id).ToList();var owners=await db.Users.AsNoTracking().Where(p=>rooms.Select(r=>r.DoctorId).Contains(p.Id)).Select(p=>new{p.Id,p.FullName}).ToDictionaryAsync(p=>p.Id,p=>p.FullName,ct);var rg=await db.RoomGroupSelections.AsNoTracking().Where(g=>roomIds.Contains(g.RoomId)).OrderBy(g=>g.GroupName).Take(50001).ToListAsync(ct);Rules.Require(rg.Count<=50000,"تفاصيل مجموعات الغرف كبيرة؛ ضيّق الغرف.","REPORT_TOO_LARGE",422);var groupNames=rg.GroupBy(g=>g.RoomId).ToDictionary(g=>g.Key,g=>string.Join(" • ",g.Select(r=>r.GroupName+" / إصدار"+r.GroupRevision)));
   if(x.Dataset=="rooms"){
    var counts=await db.Members.AsNoTracking().Where(m=>roomIds.Contains(m.RoomId)).GroupBy(m=>m.RoomId).Select(g=>new{Id=g.Key,Targeted=g.Count(),Joined=g.Count(m=>m.JoinedAt!=null)}).ToDictionaryAsync(g=>g.Id,ct);var rl=await(from link in db.RoomLabs.AsNoTracking() join lab in db.Labs.AsNoTracking() on link.LabId equals lab.Id where roomIds.Contains(link.RoomId) orderby lab.Name select new{link.RoomId,lab.Name}).Take(250001).ToListAsync(ct);Rules.Require(rl.Count<=250000,"عدد روابط اللابات كبير؛ ضيق الغرف.","REPORT_TOO_LARGE",422);var labNames=rl.GroupBy(r=>r.RoomId).ToDictionary(g=>g.Key,g=>string.Join(" • ",g.Select(x=>x.Name)));
    foreach(var r in rooms)s.Rows.Add(new(){["room"]=r.Name,["owner"]=owners.GetValueOrDefault(r.DoctorId,"—"),["status"]=ReportingR14.Status(ReportingR14.RoomStatus(r,now)),["targeted"]=(counts.GetValueOrDefault(r.Id)?.Targeted??0).ToString(),["joined"]=(counts.GetValueOrDefault(r.Id)?.Joined??0).ToString(),["targetGroups"]=groupNames.GetValueOrDefault(r.Id,"—"),["labs"]=labNames.GetValueOrDefault(r.Id,"—"),["startedAt"]=ReportingR14.Utc(r.StartedAt),["expiresAt"]=ReportingR14.Utc(r.ExpiresAt),["closedAt"]=ReportingR14.Utc(r.ClosedAt),["createdAt"]=ReportingR14.Utc(r.CreatedAt)});
   }else{
    var rows=await db.Members.AsNoTracking().Where(m=>roomIds.Contains(m.RoomId)&&people.Any(p=>p.Id==m.StudentId)).OrderBy(m=>m.RoomId).ThenBy(m=>m.StudentId).Take(ReportingR14.MaxRows+1).ToListAsync(ct);if(rows.Count>ReportingR14.MaxRows)throw Large();var ids=rows.Select(r=>r.StudentId).Distinct().ToList();var persons=await LoadPeople(db.Users.AsNoTracking().Where(p=>ids.Contains(p.Id)),x,ct);var labels=await GroupLabels(ids,x,db,ct);var map=rooms.ToDictionary(r=>r.Id);
    foreach(var r in rows){var row=Person(persons[r.StudentId],labels);row["room"]=map[r.RoomId].Name;row["owner"]=owners.GetValueOrDefault(map[r.RoomId].DoctorId,"—");row["joinedAt"]=r.JoinedAt==null?"لم ينضم بعد":ReportingR14.Utc(r.JoinedAt);row["invitation"]=r.SelectedDirectly?"اختيار مباشر (وقد يشمل مجموعة)":"توسعة مجموعات";row["targetGroups"]=groupNames.GetValueOrDefault(r.RoomId,"—");s.Rows.Add(row);}
   }s.ScopeRooms=roomIds;
  }else{
   var runs=Runs(x,actor,db,people);List<Run> runList;List<Attempt> attemptList=[];
   if(x.Dataset=="results"){
    if(from.HasValue)runs=runs.Where(r=>r.CreatedAt>=from);if(until.HasValue)runs=runs.Where(r=>r.CreatedAt<until);if(x.RunState!="all")runs=runs.Where(r=>(r.FinishedAt!=null)==(x.RunState=="finished"));runList=await runs.OrderBy(r=>r.CreatedAt).ThenBy(r=>r.Id).Take(ReportingR14.MaxRows+1).ToListAsync(ct);if(runList.Count>ReportingR14.MaxRows)throw Large();
   }else{
    var q=db.Attempts.AsNoTracking().Where(a=>runs.Any(r=>r.Id==a.RunId));
    if(from.HasValue)q=q.Where(a=>(a.SubmittedAt??a.CreatedAt)>=from);if(until.HasValue)q=q.Where(a=>(a.SubmittedAt??a.CreatedAt)<until);if(x.Outcome!="all")q=q.Where(a=>a.SubmittedAt!=null&&a.Passed==(x.Outcome=="passed"));
    if(x.Dataset=="exam-archive")q=q.Where(a=>a.SubmittedAt!=null&&db.Runs.Any(r=>r.Id==a.RunId&&r.FinishedAt!=null&&(r.RoomId==null||db.Rooms.Any(room=>room.Id==r.RoomId&&(room.Status=="Closed"||room.Status=="Expired"||room.Status=="Active"&&room.ExpiresAt<=now)))));
    if(x.AttemptPolicy=="latest"){var matching=q;q=q.Where(a=>!matching.Any(later=>later.RunId==a.RunId&&later.SectionId==a.SectionId&&later.Number>a.Number));}
    var archive=x.Dataset=="exam-archive";var candidates=await q.OrderBy(a=>a.CreatedAt).ThenBy(a=>a.Id).Take(ReportingR14.MaxRows+1).Select(a=>a.Id).ToArrayAsync(ct);if(candidates.Length>ReportingR14.MaxRows)throw Large();if(candidates.Length>0){var source=await db.Database.SqlQueryRaw<ReportSourceBudgetR14>("SELECT COALESCE(SUM(jsonb_array_length(\"Questions\")),0)::bigint AS \"QuestionCount\", COALESCE(SUM(octet_length(\"Questions\"::text)+octet_length(\"Answers\"::text)+octet_length(\"ArchiveEvidence\"::text)),0)::bigint AS \"Bytes\" FROM \"Attempts\" WHERE \"Id\"=ANY(@ids)",new NpgsqlParameter("ids",candidates)).SingleAsync(ct);Rules.Require((!archive||source.QuestionCount<=ReportingR14.MaxQuestions)&&source.Bytes<=16L*1024*1024,"لقطات المحاولات كبيرة؛ قسّم التقرير بالطلاب أو اللاب أو التاريخ قبل تحميل التفاصيل.","REPORT_TOO_LARGE",422);}attemptList=await q.OrderBy(a=>a.CreatedAt).ThenBy(a=>a.Id).Take(ReportingR14.MaxRows+1).Select(a=>new Attempt{Id=a.Id,RunId=a.RunId,SectionId=a.SectionId,Number=a.Number,CreatedAt=a.CreatedAt,SubmittedAt=a.SubmittedAt,ExpiresAt=a.ExpiresAt,Percentage=a.Percentage,AwardedPoints=a.AwardedPoints,Passed=a.Passed,WarningCount=a.WarningCount,ArchiveEvidence=a.ArchiveEvidence,Questions=archive?a.Questions:"[]",Answers=archive?a.Answers:"{}"}).ToListAsync(ct);if(attemptList.Count>ReportingR14.MaxRows)throw Large();var ids=attemptList.Select(a=>a.RunId).Distinct().ToList();runList=await runs.Where(r=>ids.Contains(r.Id)).ToListAsync(ct);
   }
   var runIds=runList.Select(r=>r.Id).ToList();var pids=runList.Select(r=>r.StudentId).Distinct().ToList();var persons=await LoadPeople(db.Users.AsNoTracking().Where(p=>pids.Contains(p.Id)),x,ct);var labels=await GroupLabels(pids,x,db,ct);var lids=runList.Select(r=>r.LabId).Distinct().ToList();var labs=await db.Labs.AsNoTracking().Where(l=>lids.Contains(l.Id)).Select(l=>new{l.Id,l.Name,l.Kind,l.TotalPoints}).ToDictionaryAsync(l=>l.Id,ct);var roomIds=runList.Where(r=>r.RoomId!=null).Select(r=>r.RoomId!.Value).Distinct().ToList();var roomNames=await db.Rooms.AsNoTracking().Where(r=>roomIds.Contains(r.Id)).Select(r=>new{r.Id,r.Name}).ToDictionaryAsync(r=>r.Id,r=>r.Name,ct);s.ScopeRooms=roomIds;s.RequiresAdmin|=runList.Any(r=>r.RoomId==null);var map=runList.ToDictionary(r=>r.Id);
   if(x.Dataset=="results"){
    var counts=await db.Attempts.AsNoTracking().Where(a=>runIds.Contains(a.RunId)).GroupBy(a=>a.RunId).Select(g=>new{Id=g.Key,Count=g.Count(),Warnings=g.Sum(a=>a.WarningCount)}).ToDictionaryAsync(g=>g.Id,ct);
    foreach(var r in runList){var l=labs[r.LabId];var row=Person(persons[r.StudentId],labels);row["room"]=r.RoomId.HasValue?roomNames.GetValueOrDefault(r.RoomId.Value,"—"):"تعلم عام";row["lab"]=l.Name;row["kind"]=ReportingR14.Status(l.Kind);row["points"]=ReportingR14.N(r.Points);row["labPoints"]=ReportingR14.N(l.TotalPoints);row["status"]=r.FinishedAt==null?"جارٍ — النتيجة غير نهائية":"نتيجة مثبتة";row["reason"]=ReportingR14.Status(r.CompletionReason);row["createdAt"]=ReportingR14.Utc(r.CreatedAt);row["finishedAt"]=ReportingR14.Utc(r.FinishedAt);row["attempts"]=(counts.GetValueOrDefault(r.Id)?.Count??0).ToString();row["warnings"]=(counts.GetValueOrDefault(r.Id)?.Warnings??0).ToString();s.Rows.Add(row);}
   }else{
    var archive=x.Dataset=="exam-archive";Rules.Require(!archive||pids.Count<=ReportingR14.MaxStudents,"أرشيف الاختبار حتى250طالبًا؛ قسّم النطاق.","REPORT_TOO_LARGE",422);var aids=attemptList.Select(a=>a.Id).ToList();var facts=archive?await db.AssessmentAnswers.AsNoTracking().Where(a=>aids.Contains(a.AttemptId)).Take(ReportingR14.MaxQuestions+1).ToListAsync(ct):[];Rules.Require(facts.Count<=ReportingR14.MaxQuestions,"تفاصيل الأسئلة كثيرة؛ ضيق النطاق.","REPORT_TOO_LARGE",422);var factMap=facts.GroupBy(a=>a.AttemptId).ToDictionary(g=>g.Key,g=>g.ToList());var studentArchives=new Dictionary<Guid,ReportStudentArchiveR14>();
    foreach(var a in attemptList){ct.ThrowIfCancellationRequested();var r=map[a.RunId];var l=labs[r.LabId];var row=Person(persons[r.StudentId],labels);var room=r.RoomId.HasValue?roomNames.GetValueOrDefault(r.RoomId.Value,"—"):"تعلم عام";var evidence=Json.Read<AttemptArchiveEvidence>(a.ArchiveEvidence);var known=evidence.Version==1;var section=known?evidence.SectionTitle:"قسم "+a.SectionId.ToString()[..8]+" — عنوان غير محفوظ تاريخيًا";var labName=known?evidence.LabName:l.Name;var labPoints=known?evidence.LabPoints:l.TotalPoints;var attemptNotes=new List<string>();if(!known)attemptNotes.Add("سجل قديم: عنوان اللاب وحده الأعلى المعروضان حاليان، وعنوان القسم وسياسة النجاح والعقوبة وقت الامتحان غير محفوظة. لم نستخدم التعريف الحالي لإعادة التصحيح أو لاختلاق نقاط للسؤال.");else if(evidence.MetadataSource=="CapturedAtSubmission")attemptNotes.Add("عنوان اللاب والقسم التُقطا وقت تسليم هذه المحاولة، لا عند بدئها.");if(evidence.ScoreRecorded)attemptNotes.Add("السياسة المسجلة: نقاط القسم "+ReportingR14.N(evidence.CorePointsAtGrading)+"، حد النجاح "+ReportingR14.N(evidence.PassPercentageAtGrading)+"%، خصم المحاولة "+evidence.PenaltyPercentAtGrading+"%. النجاح يمنح نقاط القسم بعد الخصم دفعة واحدة، لا توزيعًا تناسبيًا على الأسئلة.");row["room"]=room;row["lab"]=labName;row["section"]=section;row["attempt"]=a.Number.ToString();row["percentage"]=a.SubmittedAt==null?"":ReportingR14.N(a.Percentage);row["awardedPoints"]=a.SubmittedAt==null?"":ReportingR14.N(a.AwardedPoints);row["points"]=ReportingR14.N(r.Points);row["status"]=a.SubmittedAt==null?"لم تُسلّم — لا درجة نهائية":a.Passed?"ناجحة":"غير ناجحة";row["submittedAt"]=ReportingR14.Utc(a.SubmittedAt);row["createdAt"]=ReportingR14.Utc(a.CreatedAt);row["expiresAt"]=ReportingR14.Utc(a.ExpiresAt);row["warnings"]=a.WarningCount.ToString();
     if(!archive)s.Rows.Add(row);else{
      if(!studentArchives.TryGetValue(r.StudentId,out var student)){student=new(){StudentId=r.StudentId,Identity=Person(persons[r.StudentId],labels)};studentArchives.Add(r.StudentId,student);}
      var qs=ReportingR14.Questions(a,factMap.GetValueOrDefault(a.Id,[]),s.Notes);student.Attempts.Add(new(a.Id,a.RunId,r.RoomId,labName,room,section,a.Number,a.CreatedAt,a.SubmittedAt!.Value,a.ExpiresAt,a.Passed,a.Percentage,a.AwardedPoints,r.Points,labPoints,a.WarningCount,qs,attemptNotes));
     }
    }
    if(archive){s.Students=studentArchives.Values.OrderBy(p=>p.Identity["username"],StringComparer.OrdinalIgnoreCase).ToList();s.Rows=s.Students.Select(p=>p.Identity).ToList();s.Notes.Add("الأسئلة والخيارات وترتيبها والإجابات من لقطة المحاولة، والصحة من واقعة التصحيح إن وجدت. نعرض درجة كل سؤال الخام (المتحقق/الوزن) كما تُحسب قبل شرط النجاح والعقوبة، لا نختلق نقاطًا جزئية نهائية للأسئلة. نقاط المحاولة ونقاط اللاب هما القيمتان المحفوظتان، ولا يعاد تصحيحهما.");s.Notes.Add("لا يشمل هذا الأرشيف محاولة غير مسلّمة أو تشغيلًا جاريًا أو غرفة مفتوحة. التقييم العملي لا يملك ورقة اختيارات؛ يعرض ملخصه المحفوظ فقط. إجابات التدريب النصية الخام القديمة غير محفوظة ولا تُستنتج من البصمات.");}
   }
  }
  // Do not retain any unselected person fields in preview/output/snapshot.
  s.Rows=s.Rows.Select(row=>s.Columns.ToDictionary(c=>c.Key,c=>ReportingR14.XmlText(row.GetValueOrDefault(c.Key,"")))).ToList();foreach(var student in s.Students)student.Identity=s.Columns.ToDictionary(c=>c.Key,c=>ReportingR14.XmlText(student.Identity.GetValueOrDefault(c.Key,"")));
  if(x.SortBy!=""){
   var col=s.Columns.Single(c=>c.Key==x.SortBy);Comparison<Dictionary<string,string>> compare=(a,b)=>col.Type=="number"&&decimal.TryParse(a.GetValueOrDefault(col.Key),System.Globalization.NumberStyles.Any,System.Globalization.CultureInfo.InvariantCulture,out var n)&&decimal.TryParse(b.GetValueOrDefault(col.Key),System.Globalization.NumberStyles.Any,System.Globalization.CultureInfo.InvariantCulture,out var m)?n.CompareTo(m):StringComparer.OrdinalIgnoreCase.Compare(a.GetValueOrDefault(col.Key),b.GetValueOrDefault(col.Key));
   if(s.Students.Count>0){s.Students=s.Students.Select((item,i)=>(item,i)).OrderBy(t=>t,Comparer<(ReportStudentArchiveR14 item,int i)>.Create((a,b)=>{var c=compare(a.item.Identity,b.item.Identity)*(x.Descending?-1:1);return c==0?a.i.CompareTo(b.i):c;})).Select(t=>t.item).ToList();s.Rows=s.Students.Select(p=>p.Identity).ToList();}else s.Rows=s.Rows.Select((item,i)=>(item,i)).OrderBy(t=>t,Comparer<(Dictionary<string,string> item,int i)>.Create((a,b)=>{var c=compare(a.item,b.item)*(x.Descending?-1:1);return c==0?a.i.CompareTo(b.i):c;})).Select(t=>t.item).ToList();
  }
  s.Notes=s.Notes.Distinct().ToList();ReportingR14.Bound(s);await tx.CommitAsync(ct);return s;
 }
 /// <summary>Build an authorized per-student projection; answers and keys are not logged.</summary>
 static async Task BuildDetailed(ReportRequestR14 x,User actor,AppDb db,ReportSnapshotR14 snapshot,CancellationToken ct){
  var people=People(x,db);var now=DateTime.UtcNow;
  var runs=Runs(x,actor,db,people).Where(r=>r.FinishedAt!=null&&(r.RoomId==null||db.Rooms.Any(room=>room.Id==r.RoomId&&(room.Status=="Closed"||room.Status=="Expired"||room.Status=="Active"&&room.ExpiresAt<=now))));
  var from=ReportingR14.Date(x.FromDate);var until=ReportingR14.Date(x.ToDate)?.AddDays(1);
  if(from.HasValue)runs=runs.Where(r=>r.CreatedAt>=from);if(until.HasValue)runs=runs.Where(r=>r.CreatedAt<until);
  var runList=await runs.OrderBy(r=>r.CreatedAt).ThenBy(r=>r.Id).Take(ReportingR14.MaxRows+1).ToListAsync(ct);if(runList.Count>ReportingR14.MaxRows)throw Large();
  var runIds=runList.Select(r=>r.Id).ToArray();var personIds=runList.Select(r=>r.StudentId).Distinct().ToList();
  // Explicitly selected room reports also cover members who never started a lab.
  if(x.RoomIds.Count>0&&x.LabIds.Count==0){var members=await db.Members.AsNoTracking().Where(m=>x.RoomIds.Contains(m.RoomId)&&people.Any(p=>p.Id==m.StudentId)).Select(m=>m.StudentId).Distinct().Take(ReportingR14.MaxStudents+1).ToListAsync(ct);personIds=personIds.Union(members).ToList();}
  if(x.StudentIds.Count>0&&x.RoomIds.Count==0&&x.LabIds.Count==0){var selectedPeople=people.Where(p=>x.StudentIds.Contains(p.Id));if(actor.Role=="Doctor")selectedPeople=selectedPeople.Where(p=>db.Members.Any(m=>m.StudentId==p.Id&&db.Rooms.Any(r=>r.Id==m.RoomId&&r.DoctorId==actor.Id)));personIds=personIds.Union(await selectedPeople.Select(p=>p.Id).ToListAsync(ct)).ToList();}
  Rules.Require(personIds.Count<=ReportingR14.MaxStudents,"قسّم التقرير إلى مجموعات لا تتجاوز 250 طالبًا.","REPORT_TOO_LARGE",422);
  var persons=await LoadPeople(db.Users.AsNoTracking().Where(p=>personIds.Contains(p.Id)),x,ct);var labels=await GroupLabels(personIds,x,db,ct);
  var labIds=runList.Select(r=>r.LabId).Distinct().ToArray();var labs=await db.Labs.AsNoTracking().Where(l=>labIds.Contains(l.Id)).ToDictionaryAsync(l=>l.Id,ct);
  var roomIds=runList.Where(r=>r.RoomId.HasValue).Select(r=>r.RoomId!.Value).Concat(x.RoomIds).Distinct().ToArray();var roomNames=await db.Rooms.AsNoTracking().Where(r=>roomIds.Contains(r.Id)).ToDictionaryAsync(r=>r.Id,r=>r.Name,ct);
  var ids=await db.Attempts.AsNoTracking().Where(a=>runIds.Contains(a.RunId)&&a.SubmittedAt!=null).OrderBy(a=>a.CreatedAt).Take(ReportingR14.MaxRows+1).Select(a=>a.Id).ToArrayAsync(ct);if(ids.Length>ReportingR14.MaxRows)throw Large();
  if(ids.Length>0){var budget=await db.Database.SqlQueryRaw<ReportSourceBudgetR14>("SELECT COALESCE(SUM(jsonb_array_length(\"Questions\")),0)::bigint AS \"QuestionCount\", COALESCE(SUM(octet_length(\"Questions\"::text)+octet_length(\"Answers\"::text)+octet_length(\"ArchiveEvidence\"::text)),0)::bigint AS \"Bytes\" FROM \"Attempts\" WHERE \"Id\"=ANY(@ids)",new NpgsqlParameter("ids",ids)).SingleAsync(ct);Rules.Require(budget.QuestionCount<=ReportingR14.MaxQuestions&&budget.Bytes<=16L*1024*1024,"تفاصيل التقرير كبيرة؛ قسّم النطاق.","REPORT_TOO_LARGE",422);}
  var attempts=await db.Attempts.AsNoTracking().Where(a=>ids.Contains(a.Id)).ToListAsync(ct);var facts=await db.AssessmentAnswers.AsNoTracking().Where(a=>ids.Contains(a.AttemptId)).Take(ReportingR14.MaxQuestions+1).ToListAsync(ct);Rules.Require(facts.Count<=ReportingR14.MaxQuestions,"الأسئلة أكثر من الحد.","REPORT_TOO_LARGE",422);var factMap=facts.GroupBy(a=>a.AttemptId).ToDictionary(g=>g.Key,g=>g.ToList());
  var activities=await db.SectionActivities.AsNoTracking().Where(a=>runIds.Contains(a.RunId)).Take(ReportingR14.MaxRows*10+1).ToListAsync(ct);Rules.Require(activities.Count<=ReportingR14.MaxRows*10,"تفاصيل الأقسام أكثر من الحد.","REPORT_TOO_LARGE",422);
  var byRun=attempts.GroupBy(a=>a.RunId).ToDictionary(g=>g.Key,g=>(IEnumerable<Attempt>)g.ToList());var activityMap=activities.GroupBy(a=>a.RunId).ToDictionary(g=>g.Key,g=>(IEnumerable<SectionActivity>)g.ToList());
  foreach(var person in persons.Values.OrderBy(p=>p.Username,StringComparer.OrdinalIgnoreCase)){
   ct.ThrowIfCancellationRequested();var archive=new ReportStudentArchiveR14{StudentId=person.Id,Identity=Person(person,labels)};
   foreach(var run in runList.Where(r=>r.StudentId==person.Id)){
    var lab=labs[run.LabId];var room=run.RoomId is Guid rid?roomNames.GetValueOrDefault(rid,"—"):"تعلم عام";
    archive.Labs.Add(DetailedStudentReport.Lab(run,lab,room,Json.Read<Definition>(lab.Definition),activityMap.GetValueOrDefault(run.Id,[]),byRun.GetValueOrDefault(run.Id,[]),factMap,snapshot.Notes));
   }
   snapshot.Students.Add(archive);snapshot.Rows.Add(archive.Identity);
  }
  snapshot.ScopeRooms=roomIds.ToList();snapshot.RequiresAdmin|=runList.Any(r=>r.RoomId==null);
  snapshot.Notes.Add("تظهر التشغيلات المكتملة والمحاولات المسلّمة فقط، والغرف بعد انتهائها؛ لا تُعرض إجابات اختبار جارٍ.");
  snapshot.Notes.Add("أسماء الموديولات والأقسام من تعريف المختبر الحالي، ولا تعني أنها لقطة تاريخية. أوقات الأقسام غير المسجلة معروضة كغير متاحة. لا يعرض التقرير مفتاح الإجابة الصحيحة.");
 }
 static ReportRequestR14 CloneWithoutGroupFilter(ReportRequestR14 x){var copy=Json.Read<ReportRequestR14>(Json.Write(x));copy.GroupIds=[];return copy;}
}

public sealed class ReportSourceBudgetR14 { public long QuestionCount {get;set;} public long Bytes {get;set;} }
