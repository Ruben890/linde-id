using System.Security.Claims;
using Auth.Application.Interfaces.Credentials;
using Auth.Presentation.Endpoints;
using Auth.Presentation.Filters;
using Auth.Presentation.Security;
using Company.Application.Interfaces;
using Commons.Application.DTOs.Results;
using Commons.Contracts.Http;
using Commons.Presentation.Filters.Exceptions;
using Commons.Presentation.Filters.Results;
using Commons.Presentation.Routing.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Company.Presentation.Endpoints;

public static class CompanyPortalEndpoints
{
    public static void MapCompanyPortal(this IEndpointRouteBuilder endpoints)
    {
        var company = endpoints.MapApiGroup("company").AddEndpointFilter<ExceptionEndpointFilter>().AddEndpointFilter<ResultEndpointFilter>().AddEndpointFilter<CsrfFilter>()
            .WithMetadata(new PortalSessionMetadata(AdminProtocol.CompanyScheme));
        company.MapPortalSession(AdminProtocol.CompanyScheme, AdminProtocol.ReaderPolicy, company: true);
        var reader = company.MapGroup("").RequireAuthorization(AdminProtocol.ReaderPolicy);
        reader.MapGet("/profile", async (HttpContext context, ICompanyDirectory data, CancellationToken ct) => Result<object>.Success((await data.FindCompanyAsync(Tenant(context), ct))!));
        reader.MapGet("/credentials", async (HttpContext context, ICredentialAccess data, CancellationToken ct) => Result<object>.Success(await data.CredentialsAsync(Tenant(context), ct)));
        reader.MapPost("/credentials/{id:guid}/copy", (Guid id, HttpContext context, ICredentialAccess data, CancellationToken ct) => data.CopyAsync(Tenant(context), id, Actor(context), Correlation(context), ct));
    }

    private static Guid Actor(HttpContext context) => Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static Guid Tenant(HttpContext context) => Guid.Parse(context.User.FindFirstValue(AdminProtocol.Tenant)!);
    private static Guid Correlation(HttpContext context) => (Guid)context.Items[ApiProtocol.CorrelationItem]!;
}
