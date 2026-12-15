using LindeId.Api.Composition.Extensions;
using LindeId.Api.Configuration.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.AddExternalSecrets();
builder.AddApiDefaults();
var modules = builder.AddPlatformModules();
var app = builder.Build();
app.UseApiPipeline();
app.MapApiEndpoints(modules);
app.Run();
