namespace Documents.Infrastructure.Ocr.Interfaces;

internal interface IFrontOcrDiagnosticsProfile
{
    (bool Country, bool Title, bool Number, bool BirthDate, bool ExpiryDate) InspectFront(string text);
}
