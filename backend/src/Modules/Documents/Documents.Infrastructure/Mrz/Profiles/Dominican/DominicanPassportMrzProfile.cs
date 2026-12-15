using Documents.Domain.Enums;
using Documents.Infrastructure.Mrz.Interfaces;
using Documents.Infrastructure.Ocr.Catalog;

namespace Documents.Infrastructure.Mrz.Profiles.Dominican;

[DocumentLayoutProfile("rd.passport", "Pasaporte dominicano · TD3", DominicanPassportMrzProfile.Issuer,
    DocumentKind.Passport, DominicanPassportMrzProfile.DataPageTag)]
internal sealed class DominicanPassportMrzProfile : IMrzPassportProfile
{
    internal const string Issuer = "DOM";
    internal const string DataPageTag = "rd.passport.td3.front";

    public string Country => Issuer;
    public string FrontTag => DataPageTag;
}
