using Commons.Infrastructure.Observability.Configuration;
using System.Text.RegularExpressions;
using Commons.Presentation.Configuration.Options;
using System.Text.Json.Serialization;
using Commons.Presentation.Errors.Handlers;
using Commons.Presentation.Diagnostics.Interfaces;
using LindeId.Api.Configuration.Options;
using LindeId.Api.Middleware.Telemetry;

namespace LindeId.Api.Configuration.Extensions;

public static class ServiceConfigurationExtensions
{
    public static WebApplicationBuilder AddApiDefaults(this WebApplicationBuilder builder)
    {
        builder.Services.AddOptions<ApiVersionOptions>().Bind(builder.Configuration.GetSection(ApiVersionOptions.SectionName)).Validate(options => options.Version is not null && Regex.IsMatch(options.Version, @"\Av[1-9][0-9]{0,8}\z", RegexOptions.CultureInvariant), "Api:Version must be v followed by a positive integer without leading zeros.").ValidateOnStart();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddPlatformTelemetry(builder.Configuration, "identity-api");
        builder.Services.AddOptions<HttpBodyDiagnosticOptions>()
            .Bind(builder.Configuration.GetSection(HttpBodyDiagnosticOptions.SectionName))
            .Validate(options => !options.Enabled || builder.Environment.IsDevelopment(), "HTTP body diagnostics require Development.")
            .Validate(options => options.MaximumBodyBytes is >= 256 and <= 8192, "HTTP diagnostic body limit must be 256–8192 bytes.")
            .ValidateOnStart();
        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddSingleton<IHttpBodyDiagnostics, HttpBodyDiagnostics>();
        }
        builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
        builder.Logging.AddFilter("Npgsql", LogLevel.None);
        builder.Services.AddHealthChecks();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        });
        builder.Services.AddScanner(builder.Configuration);
        builder.AddAdministration();
        builder.AddGateway();
        return builder;
    }
}
