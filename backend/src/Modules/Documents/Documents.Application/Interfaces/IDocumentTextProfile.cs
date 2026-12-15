using Documents.Application.DTOs.Documents;

namespace Documents.Application.Interfaces;

public interface IDocumentTextProfile
{
    ExtractedDocument Interpret(string text);
}
