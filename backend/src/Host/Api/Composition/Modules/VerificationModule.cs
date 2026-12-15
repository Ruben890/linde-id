using Verification.Application.Configuration.Options;
using LindeId.Api.Endpoints.Scanner.Liveness;
using Verification.Infrastructure.Configuration.Options;
using Verification.Application.DTOs.Liveness;
using Verification.Application.Services.Liveness;
using Verification.Application.Validation.Liveness;
using Verification.Presentation.Endpoints.Liveness;
using Commons.Infrastructure.Persistence.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Verification.Infrastructure.Configuration.Extensions;
using Verification.Presentation.Endpoints.Captures;
using FluentValidation;
using Verification.Application.Validation.Sessions;
using LindeId.Api.Health;
using Verification.Application.Interfaces.Persistence;
using Verification.Application.Interfaces.Repositories;
using Verification.Application.Services;
using Commons.Contracts.Modules;
using Verification.Infrastructure.Persistence.Contexts;
using Verification.Infrastructure.Persistence.Repositories;
using Verification.Infrastructure.Persistence.Transactions;
using Verification.Presentation.Endpoints;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

namespace LindeId.Api.Composition.Modules;

internal sealed class VerificationModule : IModule
{
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddCaptureProcessing(configuration);
        services.AddRekognitionLiveness(configuration);
        if (configuration.GetValue<bool>($"{RekognitionLivenessOptions.SectionName}:Enabled"))
        {
            services.AddSingleton<ScannerLivenessToken>();
            services.AddRateLimiter(limits => limits.AddPolicy("scanner-liveness-start", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Request.RouteValues["verificationId"]?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    })));
        }
        var connection = DatabaseConnection.Read(configuration);
        services.AddDbContext<VerificationDbContext>(options => options.UseNpgsql(connection));
        services.AddScoped<IVerificationSessionRepository, VerificationSessionRepository>();
        services.TryAddSingleton<Commons.Infrastructure.Persistence.Copy.Services.PostgresCopyWriter>();
        services.AddScoped<Commons.Infrastructure.Persistence.Transactions.EfUnitOfWork<VerificationDbContext>>();
        services.AddScoped<ISessionOperationStore, SessionOperationStore>();
        services.AddScoped<SessionService>();
        services.AddScoped<VerifiedDocumentCaptureReader>();
        services.AddScoped<LivenessResultService>();
        services.AddScoped<IValidator<ConfirmLiveness>, ConfirmLivenessValidator>();
        services.AddOptions<LivenessResultOptions>().Bind(configuration.GetSection(LivenessResultOptions.SectionName))
            .Validate(options => options.WorkerKeySha256.Length == 0 ||
                (options.WorkerKeySha256.Length == 64 && options.WorkerKeySha256.All(char.IsAsciiHexDigit)),
                "Invalid liveness worker key hash.")
            .ValidateOnStart();
        services.AddScoped<IValidator<Verification.Application.DTOs.Commands.CreateSessionCommand>, CreateSessionCommandValidator>();
        services.AddScoped<IValidator<Verification.Application.DTOs.Commands.ChangeSessionCommand>, ChangeSessionCommandValidator>();
        services.AddScoped<IValidator<Verification.Application.DTOs.Queries.GetSessionQuery>, GetSessionQueryValidator>();
        services.AddHealthChecks().AddCheck<PersistenceHealthCheck>("postgresql", tags: ["ready"]);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapSessionEndpoints();
        endpoints.MapLivenessResult();
        endpoints.MapUploadEndpoints();
    }
}
