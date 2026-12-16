using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Api;

public static class RoomBrowserBinding {
 public static async Task Require(Room room,Guid studentId,HttpContext context,AppDb db) {
  if(!room.BindBrowser||room.Status!="Active"||room.ExpiresAt<=DateTime.UtcNow)return;
  var member=await db.Members.AsNoTracking().SingleOrDefaultAsync(m=>m.RoomId==room.Id&&m.StudentId==studentId);
  var browser=await BrowserSecurity.Current(context,db);
  Rules.Require(member?.JoinedAt!=null&&member.BoundBrowserId==browser.Id,"الغرفة مرتبطة بمتصفح آخر؛ راجع مشرف الغرفة.","ROOM_BROWSER_CHANGED",409);
 }
}
