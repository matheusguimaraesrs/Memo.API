using Memo.Domain.Enums;

namespace Memo.Application.Features.Dashboard.Responses;

public sealed record CustomerLocationResponse(
    BrazilianState State,
    string City,
    string Neighborhood,
    int Customers);
