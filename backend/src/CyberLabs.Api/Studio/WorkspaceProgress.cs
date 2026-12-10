using CyberLabs.Domain;
namespace CyberLabs.Api.Studio;
public static class WorkspaceProgress
{
    public static HashSet<Guid> Completed(Run? run) => run is null ? [] : Json.Read<Dictionary<Guid,decimal>>(run.Progress).Keys.ToHashSet();
    public static string State(Run? run, Guid section, ISet<Guid> completed, ISet<Guid> started) =>
        completed.Contains(section) ? "Completed" : run?.FinishedAt != null ? "EndedIncomplete" : started.Contains(section) ? "InProgress" : "NotStarted";
}
