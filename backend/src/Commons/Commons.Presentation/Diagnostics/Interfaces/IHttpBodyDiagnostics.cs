using Microsoft.AspNetCore.Http;

namespace Commons.Presentation.Diagnostics.Interfaces;

public interface IHttpBodyDiagnostics
{
    void Record(HttpContext context, object? request, object? response, int statusCode);
}
