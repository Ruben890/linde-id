using Documents.Application.DTOs.Documents;

namespace Documents.Application.Interfaces;

public interface IDocumentInterpreter
{
    ExtractedDocument Interpret(string text);
}
