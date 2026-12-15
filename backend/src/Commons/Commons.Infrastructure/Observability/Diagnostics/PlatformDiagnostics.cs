using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Commons.Infrastructure.Observability.Diagnostics;

public static class PlatformDiagnostics
{
    public const string SourceName = "LindeId.Operations";
    public static readonly ActivitySource Activities = new(SourceName);
    public static readonly Meter Meter = new(SourceName);
    public static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("platform.operation.duration", "s");
    public static readonly Counter<long> Completed = Meter.CreateCounter<long>("platform.operation.completed");

    public static void Record(string operation, long started, bool success)
    {
        var tags = new TagList { { "operation.name", operation }, { "operation.success", success } };
        Duration.Record(Stopwatch.GetElapsedTime(started).TotalSeconds, tags);
        Completed.Add(1, tags);
    }
}
