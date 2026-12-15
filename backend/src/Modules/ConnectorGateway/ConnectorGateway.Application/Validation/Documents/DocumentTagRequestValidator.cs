using FluentValidation;

namespace ConnectorGateway.Application.Validation.Documents;

public sealed class DocumentTagRequestValidator : AbstractValidator<string[]>
{
    public DocumentTagRequestValidator()
    {
        RuleFor(tags => tags).Must(tags => tags.Length is >= 1 and <= 64 &&
            tags.Distinct(StringComparer.Ordinal).Count() == tags.Length);
        RuleForEach(tags => tags).Must(tag => tag is { Length: >= 1 and <= 64 } &&
            tag.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character is '.' or '-' or '_' or ':'));
    }
}
