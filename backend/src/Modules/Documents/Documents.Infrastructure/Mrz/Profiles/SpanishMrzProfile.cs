using Documents.Infrastructure.Mrz.Interfaces;

namespace Documents.Infrastructure.Mrz.Profiles;

public sealed class SpanishMrzProfile : IMrzNationalIdProfile
{
    public string Country => "ESP";

    // Preserve the existing contract: no optional national-identifier interpretation for this profile.
    public string? ReadNationalIdentifier(IReadOnlyList<string> lines, string documentNumber) => null;
}
