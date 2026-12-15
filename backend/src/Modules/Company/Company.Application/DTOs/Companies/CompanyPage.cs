namespace Company.Application.DTOs.Companies;

public sealed record CompanyPage(IReadOnlyList<CompanySummary> Items, int Total, int Page, int PageSize);
