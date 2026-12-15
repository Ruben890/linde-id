namespace Commons.Infrastructure.Security.Configuration;
public sealed class EncryptionOptions
{
    public string ActiveKeyId { get; set; } = string.Empty;
    public Dictionary<string, string> Keys { get; set; } = new(StringComparer.Ordinal);
    public string LookupKey { get; set; } = string.Empty;
}
