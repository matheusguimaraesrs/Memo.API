using Memo.Application.Features.Orders.Responses;
using Memo.Domain.Entities;
using Memo.Domain.Enums;
using Memo.Domain.Exceptions;
using Memo.Domain.IRepositories;
using Memo.Domain.ValueObjects;

namespace Memo.Application.Features.Orders.Queries;

/// <summary>
/// Pedidos em aberto são apresentados com os preços da tabela vigente; os demais, com os valores gravados.
/// </summary>
internal static class OrderResponseFactory
{
    public static async Task<List<OrderResponse>> CreateAsync(
        IReadOnlyCollection<Order> orders,
        IProductRepository productRepository,
        IPriceTableRepository priceTableRepository,
        CancellationToken ct)
    {
        var catalogs = new Dictionary<Guid, (Dictionary<Guid, Product> Products, PriceTable? Table)>();
        var responses = new List<OrderResponse>(orders.Count);
        foreach (Order order in orders)
        {
            if (order.Status != OrderStatus.OPEN)
            {
                responses.Add(ToResponse(order, order.Amount, order.TotalWeightKg, null, null));
                continue;
            }

            if (!catalogs.TryGetValue(order.CompanyId, out var catalog))
            {
                var products = await productRepository.GetByCompanyIdAsync(order.CompanyId, ct) ?? [];
                catalog = (products.ToDictionary(product => product.Id),
                    await priceTableRepository.GetByCompanyIdAsync(order.CompanyId, ct));
                catalogs.Add(order.CompanyId, catalog);
            }

            responses.Add(Estimate(order, catalog.Products, catalog.Table));
        }

        return responses;
    }

    private static OrderResponse Estimate(Order order, Dictionary<Guid, Product> products, PriceTable? table)
    {
        try
        {
            List<SaleItem> lines = order.Items.Select(item =>
            {
                Product product = products.GetValueOrDefault(item.ProductId) ??
                    throw new DomainException($"O produto {item.ProductName} não está mais disponível.");
                PriceSchedule schedule = table?.FindSchedule(product.Id) ??
                    throw new DomainException($"O produto {item.ProductName} está sem preço na tabela.");
                return new SaleItem(product, item.Quantity, schedule);
            }).ToList();
            (decimal amount, decimal weight) = Sale.Quote(order.TypeSale, lines, order.IsFullLoad);
            Dictionary<Guid, decimal> prices = lines.ToDictionary(
                line => line.ProductId, line => line.PriceFor(weight, order.IsFullLoad));
            return ToResponse(order, amount, weight, prices, null);
        }
        catch (DomainException exception)
        {
            // Mostra os últimos valores gravados e explica por que não puderam ser atualizados.
            return ToResponse(order, order.Amount, order.TotalWeightKg, null, exception.Message);
        }
    }

    private static OrderResponse ToResponse(
        Order order,
        decimal amount,
        decimal weight,
        Dictionary<Guid, decimal>? prices,
        string? warning) =>
        new(
            order.Id,
            order.CustomerId,
            order.CompanyId,
            order.SellerId,
            order.OrderDate,
            order.TypeSale,
            order.IsFullLoad,
            order.Status,
            order.SaleId,
            amount,
            weight,
            order.InstallmentCount,
            order.FirstInstallmentDueDate,
            order.InstallmentIntervalDays,
            order.CashDueDate,
            order.Items
                .OrderBy(item => item.ProductName)
                .Select(item => new OrderItemResponse(
                    item.ProductId,
                    item.Quantity,
                    item.ProductCode,
                    item.ProductName,
                    item.UnitWeightKg,
                    prices?.GetValueOrDefault(item.ProductId) ?? item.UnitPrice))
                .ToList(),
            warning);
}
