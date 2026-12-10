namespace CyberLabs.Domain;

/// <summary>قفل مشترك بين التطبيق وأداة النقل، على القرص الدائم لنفس المثيل فقط.</summary>
public sealed class OperationGate
{
    public string? Root { get; }
    public string? MaintenanceFile => Root is null ? null : Path.Combine(Root, "maintenance.json");
    public bool Maintenance => MaintenanceFile is not null && File.Exists(MaintenanceFile);
    public OperationGate(string? root)
    {
        Root = string.IsNullOrWhiteSpace(root) ? null : Path.GetFullPath(root);
        if (Root is null) return;
        Directory.CreateDirectory(Root);
        var path=Path.Combine(Root,"operations.lock");
        if(!File.Exists(path)) { try { using var initialize = new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.ReadWrite); } catch(IOException) when(File.Exists(path)) { } }
    }
    // القراء متزامنون؛ النسخ والصيانة يحتاجان قفلاً حصرياً بعد انتهاء كل الطلبات والعمال.
    public FileStream? TryRead()
    {
        if (Root is null) return null;
        try { return new FileStream(Path.Combine(Root,"operations.lock"),FileMode.Open,FileAccess.Read,FileShare.Read); }
        catch (IOException) { return null; }
    }
    public async Task<FileStream> Exclusive(CancellationToken ct = default)
    {
        if (Root is null) throw new InvalidOperationException("Cloud control path required.");
        for (var i=0;i<600;i++)
        {
            ct.ThrowIfCancellationRequested();
            try { return new FileStream(Path.Combine(Root,"operations.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None); }
            catch (IOException) { await Task.Delay(100,ct); }
        }
        throw new IOException("Busy: a request or background export still owns the gate. Wait, then retry. No data changed.");
    }
    public async Task SetMaintenance(bool on)
    {
        using var held=await Exclusive();
        if(on) File.WriteAllText(MaintenanceFile!,System.Text.Json.JsonSerializer.Serialize(new{startedAtUtc=DateTime.UtcNow}));
        else if(File.Exists(MaintenanceFile)) File.Delete(MaintenanceFile!);
    }
}
