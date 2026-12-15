using System.Net;
using Commons.Application.DTOs.Results;
using LindeId.Connector.Contracts.Http.Documents;
using ConnectorGateway.Application.Interfaces;
using FluentValidation;

namespace ConnectorGateway.Application.Services;

public sealed class DocumentTagCatalogService(
    IConnectorStore connectors,
    IDocumentTagCatalog catalog,
    IValidator<string[]> validator)
{
    public async Task<Result<IReadOnlyList<DocumentTagDefinition>>> ResolveAsync(
        string authorization, string[] tags, CancellationToken cancellationToken)
    {
        if (!authorization.StartsWith("Bearer ", StringComparison.Ordinal) ||
            await connectors.AuthenticateAsync(authorization[7..], cancellationToken) is null)
        {
            return Result<IReadOnlyList<DocumentTagDefinition>>.Failure(HttpStatusCode.Unauthorized, "CONNECTOR_UNAUTHORIZED");
        }
        await validator.ValidateAndThrowAsync(tags, cancellationToken);
        var definitions = await catalog.FindActiveAsync(tags, cancellationToken);
        if (definitions.Count != tags.Length)
        {
            return Result<IReadOnlyList<DocumentTagDefinition>>.Failure(HttpStatusCode.BadRequest, "INVALID_DOCUMENT_TAGS");
        }
        return Result<IReadOnlyList<DocumentTagDefinition>>.Success(definitions);
    }
}
