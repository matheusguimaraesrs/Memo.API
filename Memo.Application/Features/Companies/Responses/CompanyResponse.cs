namespace Memo.Application.Features.Companies.Responses;

public sealed record CompanyResponse(Guid Id, string Name, decimal CommissionPercentage);