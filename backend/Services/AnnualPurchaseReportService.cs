using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;

namespace SeconSbtiBackend.Services;

public sealed class AnnualPurchaseReportService(
    IPurchasedGoodsService goodsService,
    IPurchasedServicesService servicesService)
{
    public async Task<AnnualPurchaseReportResponse> GetAsync(int year, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, 9999);

        // Reuse the detail queries so the summary selects exactly the same registrations.
        var goods = (await goodsService.GetAllAsync(year, null, cancellationToken)).Value!;
        var services = await servicesService.GetAllAsync(new() { Year = year }, cancellationToken);

        return new(year, new(year, 1, 1), new(year, 12, 31),
            goods.GroupBy(good => good.Unit)
                .OrderBy(group => group.Key)
                .Select(group => new AnnualPurchaseTotal(group.Key, group.Sum(good => good.Value), group.Count()))
                .ToList(),
            new("sek", services.Sum(service => service.Value), services.Count));
    }
}
