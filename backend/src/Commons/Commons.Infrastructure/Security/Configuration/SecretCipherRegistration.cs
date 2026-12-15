using Commons.Application.Interfaces.Security;
using Commons.Infrastructure.Security.Encryption;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.Infrastructure.Security.Configuration;

public static class SecretCipherRegistration
{
    public static void AddSecretCipher(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(ISecretCipher)))
        {
            return;
        }

        services.AddSingleton<ISecretCipher>(new AesSecretCipher(
            configuration.GetSection("Encryption").Get<EncryptionOptions>() ?? new()));
    }
}
