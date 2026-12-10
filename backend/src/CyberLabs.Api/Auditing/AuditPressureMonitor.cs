using CyberLabs.Infrastructure;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CyberLabs.Api.Auditing;

/// <summary>
/// D09 — continuous, low-volume memory/CPU pressure tracking. Samples the same
/// ResourceBudget counters that gate heavy work, and writes an audit event only when
/// pressure changes materially, when a heavy operation is active, or on a five-minute
/// heartbeat. This keeps a defensible operational trail without flooding the log with
/// identical rows every second.
/// </summary>
public sealed class AuditPressureMonitor(
    AuditOptions options,
    ILogger<AuditPressureMonitor> log) : BackgroundService
{
    private double lastPressure;
    private double lastCpu;
    private long lastWorking;
    private bool lastHeavy;
    private DateTime lastSampleUtc = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled) return;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            try
            {
                var now = DateTime.UtcNow;
                var working = ResourceBudget.WorkingBytes;
                var managed = GC.GetTotalMemory(false);
                var pressure = ResourceBudget.Pressure;
                var cpu = ResourceBudget.CpuFraction;
                var heavy = ResourceBudget.HeavyActive;

                var pressureChanged = Math.Abs(pressure - lastPressure) >= 0.05;
                var cpuChanged = Math.Abs(cpu - lastCpu) >= 0.05;
                var heavyChanged = heavy != lastHeavy;
                var heartbeat = now - lastSampleUtc >= TimeSpan.FromMinutes(5);
                if (!pressureChanged && !cpuChanged && !heavyChanged && !heartbeat) continue;

                var elevated = pressure > 0.85 || cpu > 0.9;
                var emitted = AuditLog.Emit(
                    AuditActions.ResourcePressureSample,
                    new
                    {
                        workingMiB = working / 1048576L,
                        managedHeapMiB = managed / 1048576L,
                        targetBudgetMiB = ResourceBudget.TargetBytes / 1048576L,
                        pressure = Math.Round(pressure, 3),
                        cpuFraction = Math.Round(cpu, 3),
                        processorCount = Environment.ProcessorCount,
                        heavyActive = heavy,
                        workingDeltaMiB = (working - lastWorking) / 1048576L,
                        reason = heavyChanged ? "HeavyStateChanged" : heartbeat ? "Heartbeat" : "ThresholdCrossed",
                        sampledAtUtc = now,
                        continuous = true
                    },
                    target: "process",
                    outcome: AuditOutcomes.Success,
                    severity: elevated ? AuditSeverities.Warning : AuditSeverities.Info);

                if (!emitted) continue;
                lastPressure = pressure;
                lastCpu = cpu;
                lastWorking = working;
                lastHeavy = heavy;
                lastSampleUtc = now;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Telemetry must never take the API down.
                try { log.LogWarning(ex, "Audit pressure sample skipped."); } catch { }
            }
        }
    }
}
