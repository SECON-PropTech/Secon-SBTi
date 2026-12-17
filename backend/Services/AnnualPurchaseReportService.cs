using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;

namespace SeconSbtiBackend.Services;

public sealed class AnnualPurchaseReportService(
    IPurchasedGoodsService goodsService,
    IPurchasedServicesService servicesService)
{
    public async Task<AnnualPurchaseReportResponse> GetAsync(
        int year, CancellationToken cancellationToken, int? month = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, 9999);

        if (month.HasValue)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(month.Value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(month.Value, 12);
        }

        var periodFrom = new DateOnly(year, month ?? 1, 1);
        var endMonth = month ?? 12;
        var periodTo = new DateOnly(
            year, endMonth, DateTime.DaysInMonth(year, endMonth));

        // Reuse the detail queries so the summary selects exactly the same registrations.
        var goods = (await goodsService.GetAllAsync(year, month, cancellationToken)).Value!;
        var services = await servicesService.GetAllAsync(new() { Year = year, Month = month }, cancellationToken);

        return new(year, periodFrom, periodTo,
            goods.GroupBy(good => good.Unit)
                .OrderBy(group => group.Key)
                .Select(group => new AnnualPurchaseTotal(group.Key, group.Sum(good => good.Value), group.Count()))
                .ToList(),
            new("sek", services.Sum(service => service.Value), services.Count));
    }
}
