using SeconSbtiBackend.DTOs.Scope312;

namespace SeconSbtiBackend.Interfaces;

public interface IAtmozScope312ExportService
{
    Task<AtmozScope312ExportResponse> GetProductsAsync(
        int year,
        CancellationToken cancellationToken);
}