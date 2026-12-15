using System.Text.RegularExpressions;
using Commons.Infrastructure.Observability.Diagnostics;
using Verification.Application.DTOs.Captures;

namespace LindeId.Api.Endpoints.Scanner;

internal static partial class ScannerDeviceDiagnostics
{
    internal const string Header = "X-Scanner-Device";

    internal static void CaptureAuthorized(HttpContext context, IHostEnvironment environment, ILoggerFactory loggers,
        Guid verificationId, UploadAuthorization upload)
    {
        if (!environment.IsDevelopment() ||
            !context.Request.Headers.TryGetValue(Header, out var values) || values.Count != 1 ||
            values[0] is not { Length: > 0 and <= 80 } header)
        {
            return;
        }

        var fields = header.Split(';');
        if (fields is not [var os, var brand, var model] ||
            !DeviceLabel().IsMatch(os) || !DeviceLabel().IsMatch(brand) || !ModelLabel().IsMatch(model))
        {
            return;
        }

        loggers.CreateLogger(PlatformDiagnostics.SourceName).LogInformation(
            "scanner.device {scanner.device_event} {verification.id} {capture.id} {scanner.device_os} {scanner.device_brand} {scanner.device_model}",
            "capture.authorized", verificationId.ToString("D"), upload.CaptureId.ToString("D"), os, brand, model);
    }

    [GeneratedRegex(@"\A(?=[a-z0-9-]{2,24}\z)[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex DeviceLabel();

    [GeneratedRegex(@"\A(?=[a-z0-9-]{2,30}\z)[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex ModelLabel();
}
