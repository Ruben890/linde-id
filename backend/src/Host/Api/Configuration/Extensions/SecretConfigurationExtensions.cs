namespace LindeId.Api.Configuration.Extensions;

public static class SecretConfigurationExtensions
{
    public static WebApplicationBuilder AddExternalSecrets(this WebApplicationBuilder builder)
    {
        var configured = builder.Configuration["Secrets:Directory"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var path = Path.GetFullPath(configured, builder.Environment.ContentRootPath);
            builder.Configuration.AddKeyPerFile(path, optional: false, reloadOnChange: false);
        }
        else
        {
            builder.Configuration.AddKeyPerFile("/run/secrets", optional: true, reloadOnChange: false);
        }

        return builder;
    }
}
