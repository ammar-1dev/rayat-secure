using CyberLabs.Api;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

// Local-only test data. Never points to the platform database or a network host.
const string file="/home/user/audit/simulation-browser-test-private.json";
const string master="Host=127.0.0.1;Port=55432;Database=postgres;Username=user;Pooling=false";
static async Task Drop(string name){
 if(!Regex.IsMatch(name,"^simulation_browser_[0-9a-f]{10}$",RegexOptions.CultureInvariant))throw new InvalidOperationException("Refusing unsafe database name.");
 NpgsqlConnection.ClearAllPools();await using var conn=new NpgsqlConnection(master);await conn.OpenAsync();
 await new NpgsqlCommand($"DROP DATABASE IF EXISTS {name} WITH (FORCE)",conn){CommandTimeout=180}.ExecuteNonQueryAsync();
}
if(args.Length!=1||args[0] is not ("seed" or "cleanup"))throw new ArgumentException("Use seed or cleanup.");
if(args[0]=="cleanup"){
 if(File.Exists(file)){using var setup=JsonDocument.Parse(await File.ReadAllTextAsync(file));await Drop(setup.RootElement.GetProperty("dbname").GetString()!);File.Delete(file);}
 Console.WriteLine("Temporary database and session removed.");return;
}
if(File.Exists(file))throw new InvalidOperationException("Existing test setup found. Run cleanup before seeding.");
if(OperatingSystem.IsWindows())throw new PlatformNotSupportedException("Local test fixture requires Unix file permissions.");
var name="simulation_browser_"+Guid.NewGuid().ToString("N")[..10];bool created=false,wroteFile=false;
try{
 await using(var conn=new NpgsqlConnection(master)){await conn.OpenAsync();await new NpgsqlCommand($"CREATE DATABASE {name} TEMPLATE flag_prefix_test",conn){CommandTimeout=180}.ExecuteNonQueryAsync();created=true;}
 var connection=$"Host=127.0.0.1;Port=55432;Database={name};Username=user;Pooling=false";
 var options=new DbContextOptionsBuilder<AppDb>().UseNpgsql(connection).Options;var cookie=Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
 var author=new User{Username="qa"+Guid.NewGuid().ToString("N")[..8],FullName="مؤلف تجريبي",Role="SuperAdmin",Approval="Approved",Active=true};
 var section=new Section{Type="Practical",Title="تقييم تجريبي",Points=100,Simulation=SimulationTemplates.Create("Linux")};
 var lab=new Lab{Name="مسودة اختبار محاكاة",Kind="Exam",CreatorId=author.Id,TotalPoints=100,Definition=Json.Write(new Definition{FinalTest=section})};
 await using(var db=new AppDb(options)){
  await db.Database.MigrateAsync();db.Users.Add(author);await db.SaveChangesAsync();
  db.Sessions.Add(new Session{UserId=author.Id,Hash=Security.Hash(cookie),ExpiresAt=DateTime.UtcNow.AddDays(1)});db.Labs.Add(lab);
  var policy=PolicyEndpoints.Draft with{Operator="Test",Country="Test",Contact="example@example.test",Published=true,Version="browser-real-test"};
  db.Log(null,"PolicyPublished",policy.Version,Json.Write(policy));db.Log(author.Id,"PolicyAccepted",policy.Version);await db.SaveChangesAsync();
 }
 Directory.CreateDirectory(Path.GetDirectoryName(file)!);
 using(var stream=new FileStream(file,new FileStreamOptions{Mode=FileMode.CreateNew,Access=FileAccess.Write,UnixCreateMode=UnixFileMode.UserRead|UnixFileMode.UserWrite})){
  wroteFile=true;await JsonSerializer.SerializeAsync(stream,new{dbname=name,connection,cookie,labId=lab.Id,sectionId=section.Id});
 }
 Console.WriteLine("Isolated test database ready. The local session file is private.");
}catch{if(created)await Drop(name);if(wroteFile)File.Delete(file);throw;}
