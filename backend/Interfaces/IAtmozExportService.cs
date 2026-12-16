using SeconSbtiBackend.DTOs;

namespace SeconSbtiBackend.Interfaces;

public interface IAtmozExportService
{
    Task<AtmozPurchasedGoodsExportResponse> GetPurchasedGoodsAsync(
        int year,
        CancellationToken cancellationToken);
}
