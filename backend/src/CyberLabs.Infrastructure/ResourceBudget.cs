using System.Diagnostics;
using System.Collections.Concurrent;
namespace CyberLabs.Infrastructure;
public static class ResourceBudget {
 static readonly SemaphoreSlim Heavy=new(1,1);static readonly ConcurrentDictionary<int,Process> Children=new();public static long TargetBytes{get;set;}=2L*1024*1024*1024;public static bool HeavyActive{get;private set;}
 static long lastTick;static long cached;static double lastCpu;public static double CpuFraction{get;private set;}public static long WorkingBytes {get{var tick=Environment.TickCount64;if(tick-Interlocked.Read(ref lastTick)<1000&&Interlocked.Read(ref cached)>0)return Interlocked.Read(ref cached);using var current=Process.GetCurrentProcess();long total=current.WorkingSet64;double cpu=current.TotalProcessorTime.TotalMilliseconds;foreach(var p in Children.Values)try{if(!p.HasExited){p.Refresh();total+=p.WorkingSet64;cpu+=p.TotalProcessorTime.TotalMilliseconds;}}catch{}var elapsed=tick-Interlocked.Read(ref lastTick);if(elapsed>=1000&&lastCpu>0)CpuFraction=Math.Clamp((cpu-lastCpu)/elapsed/Math.Max(1,Environment.ProcessorCount),0,1);lastCpu=cpu;Interlocked.Exchange(ref cached,total);Interlocked.Exchange(ref lastTick,tick);return total;}}
 public static double Pressure=>WorkingBytes/(double)Math.Max(TargetBytes,512L*1024*1024);
 public static async Task<IDisposable> Enter(CancellationToken ct=default){await Heavy.WaitAsync(ct);try{var end=DateTime.UtcNow.AddMinutes(2);while(Pressure>.85||CpuFraction>.9){if(DateTime.UtcNow>end)throw new IOException("Memory budget busy; heavy work postponed.");await Task.Delay(1000,ct);}HeavyActive=true;return new Release(()=>{HeavyActive=false;Heavy.Release();});}catch{Heavy.Release();throw;}}
 public static IDisposable Track(Process p){Children[p.Id]=p;return new Release(()=>Children.TryRemove(p.Id,out _));}
 sealed class Release(Action release):IDisposable{bool done;public void Dispose(){if(done)return;done=true;release();}}
}
