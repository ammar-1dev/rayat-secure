using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;
public record ReadCompletionDto(bool Confirmed=false);
public record ReviewItemDto(Guid ItemId,bool Active=true);
// Records explicit self-review interactions, not proof of attention or comprehension.
public static class ReaderRequirements {
 public static async Task RequireComplete(Run r,Section s,ContentBlock b,ReadCompletionDto x,AppDb db){
  if(await db.RunItems.AnyAsync(i=>i.RunId==r.Id&&i.ItemId==b.Id))return;
  Rules.Require(x.Confirmed,"أكد الاطلاع على عنصر الشرح كاملًا.","READING_REQUIRED",409);
  if(ContentRules.ReadingItemsRequired(b)){
   var ids=b.FocusItems.Select(i=>i.Id).ToList();var count=await db.RunItems.CountAsync(i=>i.RunId==r.Id&&i.SectionId==s.Id&&i.Kind=="ReviewItem"&&ids.Contains(i.ItemId));
   Rules.Require(count==ids.Count,"أكمل جميع نقاط المراجعة والخطوات وافتح جميع التفسيرات أولًا.","REVIEW_ITEMS_REQUIRED",409);
  }
 }
 public static void Map(RouteGroupBuilder g){
  g.MapPost("/runs/{id:guid}/sections/{sid:guid}/blocks/{bid:guid}/review-items",async(Guid id,Guid sid,Guid bid,ReviewItemDto x,HttpContext c,AppDb db)=>{
   var actor=await c.Actor(db);await using var tx=await db.Database.BeginTransactionAsync();await db.Lock(actor.Id);var(r,_,d)=await PlayEndpoints.Access(id,actor,db,true,c);
   var s=d.Sections().SingleOrDefault(s=>s.Id==sid)??throw new DomainError("NOT_FOUND","القسم غير موجود.",404);var b=s.Blocks.SingleOrDefault(b=>b.Id==bid);
   Rules.Require(b!=null&&ContentRules.ReadingItemsRequired(b)&&b.FocusItems.Any(i=>i.Id==x.ItemId),"عنصر مراجعة خارج محتوى القسم.");
   if(!await db.RunItems.AnyAsync(i=>i.RunId==id&&i.ItemId==bid)){
    var row=await db.RunItems.SingleOrDefaultAsync(i=>i.RunId==id&&i.ItemId==x.ItemId);
    if(x.Active&&row==null)db.RunItems.Add(new(){RunId=id,SectionId=sid,ItemId=x.ItemId,Kind="ReviewItem",Points=0});
    else if(!x.Active&&row?.Kind=="ReviewItem")db.RunItems.Remove(row);
    await db.SaveChangesAsync();
   }
   await tx.CommitAsync();return Results.Ok(new{saved=true});
  });
 }
}
