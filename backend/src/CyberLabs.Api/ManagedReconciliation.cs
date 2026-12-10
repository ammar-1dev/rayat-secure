namespace CyberLabs.Api;

public sealed record ManagedWorkItem(Guid Id,bool Queued,DateTime CreatedAt);

/// <summary>Finish heartbeat/cleanup work before serial FIFO admission. A failed peer never renews or starves another lease.</summary>
public static class ManagedReconciliation {
 public static async Task Run(IEnumerable<ManagedWorkItem> items,Func<Guid,CancellationToken,Task> process,Action<Exception> deferred,CancellationToken ct){
  var rows=items.ToArray();
  async Task Safe(Guid id,CancellationToken token){try{await process(id,token);}catch(OperationCanceledException)when(token.IsCancellationRequested){throw;}catch(Exception ex){deferred(ex);}}
  await Parallel.ForEachAsync(rows.Where(x=>!x.Queued),new ParallelOptions{MaxDegreeOfParallelism=4,CancellationToken=ct},async(row,token)=>await Safe(row.Id,token));
  foreach(var queued in rows.Where(x=>x.Queued).OrderBy(x=>x.CreatedAt).ThenBy(x=>x.Id)){ct.ThrowIfCancellationRequested();await Safe(queued.Id,ct);}
 }
}
