using System.Collections;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Commons.Presentation.Diagnostics.Serialization;

// Project bound DTOs, never raw HTTP streams. Unknown values and dynamic dictionary keys are private.
public static class HttpBodyProjection
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    private static readonly HashSet<string> Identifiers = ["tenantId", "verificationId", "captureId", "correlationId", "blobId"];
    private static readonly HashSet<string> Numbers = ["statusCode", "version", "attemptNumber", "sessionMinutes", "length", "sequence", "page", "pageSize", "total"];
    private static readonly HashSet<string> Flags = ["isSuccess", "retryable", "isEnabled", "enabled", "canCopy", "revoked", "documentNumberDeclared"];

    public static string Create(object? value, int maximumBytes)
    {
        try
        {
            using var output = new MemoryStream();
            using var writer = new Utf8JsonWriter(output);
            var remaining = 64;
            Write(writer, value, string.Empty, 0, ref remaining);
            writer.Flush();
            return output.Length <= maximumBytes ? Encoding.UTF8.GetString(output.GetBuffer(), 0, (int)output.Length) : "\"***\"";
        }
        catch (Exception)
        {
            // Diagnostics must never alter the operation or log serializer/getter errors.
            return "\"***\"";
        }
    }

    private static void Write(Utf8JsonWriter writer, object? value, string name, int depth, ref int remaining)
    {
        if (--remaining < 0 || depth > 4)
        {
            writer.WriteStringValue("***");
            return;
        }
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }
        var type = value.GetType();
        if (value is Guid id && Identifiers.Contains(name))
        {
            writer.WriteStringValue(id);
        }
        else if (value is bool flag && Flags.Contains(name))
        {
            writer.WriteBooleanValue(flag);
        }
        else if (value is int or long or uint or ulong && Numbers.Contains(name))
        {
            JsonSerializer.Serialize(writer, value, type, Json);
        }
        else if (type.IsEnum && Enum.IsDefined(type, value))
        {
            writer.WriteStringValue(value.ToString());
        }
        else if (value is string or byte[] || type.IsValueType || value is IDictionary)
        {
            writer.WriteStringValue("***");
        }
        else if (value is IEnumerable items)
        {
            writer.WriteStartArray();
            var count = 0;
            foreach (var item in items)
            {
                if (++count > 10 || remaining <= 0)
                {
                    writer.WriteStringValue("***");
                    break;
                }
                Write(writer, item, name, depth + 1, ref remaining);
            }
            writer.WriteEndArray();
        }
        else
        {
            var info = Json.GetTypeInfo(type);
            if (info.Kind != JsonTypeInfoKind.Object)
            {
                writer.WriteStringValue("***");
                return;
            }
            writer.WriteStartObject();
            foreach (var property in info.Properties.Take(32))
            {
                if (remaining <= 0 || property.Name.Length > 128 || property.Get is null)
                {
                    break;
                }
                writer.WritePropertyName(property.Name);
                if (property.PropertyType == typeof(string) || property.PropertyType == typeof(byte[]))
                {
                    // Do not even read secret/PII strings or image buffers into the projection.
                    writer.WriteStringValue("***");
                    remaining--;
                }
                else
                {
                    Write(writer, property.Get(value), property.Name, depth + 1, ref remaining);
                }
            }
            writer.WriteEndObject();
        }
    }
}
