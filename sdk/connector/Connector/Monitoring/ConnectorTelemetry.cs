using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace LindeId.Connector.Monitoring;
internal static class ConnectorTelemetry
{
    internal static readonly ActivitySource Activities = new("Identity.Connector", "0.1.0");
    internal static readonly Meter Meter = new("Identity.Connector", "0.1.0");
    internal static readonly Counter<long> Jobs = Meter.CreateCounter<long>("connector.jobs");
    internal static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("connector.query.duration", "ms");
}
