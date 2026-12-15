using System.Net;
using System.Text.Json;
using Commons.Application.DTOs.Results;
using ConnectorGateway.Application.DTOs.Catalog;
using ConnectorGateway.Application.Interfaces;
using ConnectorGateway.Domain.Enums;
using ConnectorGateway.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;

namespace ConnectorGateway.Infrastructure.Persistence.Repositories;

public sealed class AppDocumentPolicyStore(GatewayDbContext database) : IAppDocumentPolicyStore
{
    public async Task<Result<AppDocumentPolicySettings>> GetAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var account = await database.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == tenantId, cancellationToken);
        return account is null
            ? Result<AppDocumentPolicySettings>.Failure(HttpStatusCode.NotFound, "APP_ENVIRONMENT_NOT_FOUND")
            : Result<AppDocumentPolicySettings>.Success(new(ReadRules(account.DocumentPolicy)));
    }

    public async Task<Result<AppDocumentPolicySettings>> SaveAsync(Guid tenantId, AppDocumentPolicySettings settings,
        CancellationToken cancellationToken)
    {
        var account = await database.Accounts.SingleOrDefaultAsync(row => row.Id == tenantId, cancellationToken);
        if (account is null)
        {
            return Result<AppDocumentPolicySettings>.Failure(HttpStatusCode.NotFound, "APP_ENVIRONMENT_NOT_FOUND");
        }

        var rules = settings.Rules;
        if (rules is not null && !await ValidAsync(rules, cancellationToken))
        {
            return Result<AppDocumentPolicySettings>.Failure(HttpStatusCode.BadRequest, "INVALID_DOCUMENT_POLICY");
        }

        account.SetDocumentPolicy(rules is null ? null : JsonSerializer.Serialize(rules));
        await database.SaveChangesAsync(cancellationToken);
        return Result<AppDocumentPolicySettings>.Success(settings);
    }

    public async Task<bool> AllowsAsync(Guid tenantId, string country, CatalogDocumentKind? kind, string? tag,
        CancellationToken cancellationToken)
    {
        var settings = await GetAsync(tenantId, cancellationToken);
        if (!settings.IsSuccess)
        {
            return false;
        }

        if (tag is not null && await database.DocumentTags.AnyAsync(row => row.Id == tag && !row.IsEnabled, cancellationToken))
        {
            return false;
        }

        var rules = settings.Value!.Rules;
        if (rules is null)
        {
            return true;
        }

        var rule = rules.FirstOrDefault(item => item.Kind == kind && item.Country == country) ??
            rules.FirstOrDefault(item => item.Kind == kind && item.Country == "*");
        return rule is not null && (rule.Tags is null || tag is not null && rule.Tags.Contains(tag, StringComparer.Ordinal));
    }

    private async Task<bool> ValidAsync(AppDocumentRule[] rules, CancellationToken cancellationToken)
    {
        if (rules.Length > 128 || rules.Any(rule => rule is null || !Enum.IsDefined(rule.Kind) ||
            (rule.Country != "*" && (rule.Country is not { Length: 3 } || !rule.Country.All(char.IsAsciiLetterUpper))) ||
            rule.Tags is not null && (rule.Tags.Length > 128 || rule.Tags.Any(tag => tag is not { Length: >= 1 and <= 64 }))) ||
            rules.Select(rule => (rule.Country, rule.Kind)).Distinct().Count() != rules.Length)
        {
            return false;
        }

        var ids = rules.SelectMany(rule => rule.Tags ?? []).Distinct(StringComparer.Ordinal).ToArray();
        var tags = await database.DocumentTags.AsNoTracking().Where(tag => tag.IsEnabled && ids.Contains(tag.Id))
            .ToDictionaryAsync(tag => tag.Id, StringComparer.Ordinal, cancellationToken);
        return rules.All(rule => rule.Tags is null || rule.Tags.All(id => tags.TryGetValue(id, out var tag) &&
            tag.DocumentKind == rule.Kind && (rule.Country == "*" || tag.IssuingCountryAlpha3 == rule.Country)));
    }

    private static AppDocumentRule[]? ReadRules(string? value) =>
        value is null ? null : JsonSerializer.Deserialize<AppDocumentRule[]>(value);
}
