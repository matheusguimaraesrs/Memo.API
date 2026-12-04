namespace Memo.Application.Features.Dashboard.Responses;

/// <param name="Month">Nulo quando o período é o ano inteiro.</param>
/// <param name="FirstYear">Ano do registro mais antigo, para a escolha do período.</param>
public sealed record SellerPerformanceResponse(
    int Year,
    int? Month,
    int FirstYear,
    IReadOnlyList<SellerPerformanceEntry> Sellers);

/// <param name="PreviousCommission">Comissão recebida no mesmo período do ano anterior.</param>
public sealed record SellerPerformanceEntry(
    Guid Id,
    string? Name,
    decimal Commission,
    decimal PreviousCommission,
    int Sales,
    decimal SalesAmount,
    int Orders,
    int CancelledOrders);
