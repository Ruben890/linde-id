using System.Threading.Channels;
using Commons.Contracts.Connector.V1;

namespace LindeId.Connector.Documents.Queues;

/// <summary>Canales acotados en memoria; no conservan datos después de reiniciar.</summary>
public sealed class DocumentObservationQueue
{
    /// <summary>Canal de respuestas de aceptación, con capacidad 8 y backpressure.</summary>
    public Channel<DocumentObservationAccepted> Results { get; } = Channel.CreateBounded<DocumentObservationAccepted>(
        new BoundedChannelOptions(8) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait });

    /// <summary>Canal de documentos entrantes, con capacidad 8 y backpressure.</summary>
    public Channel<DocumentScanned> Incoming { get; } = Channel.CreateBounded<DocumentScanned>(
        new BoundedChannelOptions(8) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait });

    /// <summary>Canal de confirmaciones de entrega, con capacidad 8 y backpressure.</summary>
    public Channel<DocumentObservationAcknowledgement> Completed { get; } = Channel.CreateBounded<DocumentObservationAcknowledgement>(
        new BoundedChannelOptions(8) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait });
}
