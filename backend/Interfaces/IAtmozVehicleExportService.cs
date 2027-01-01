using SeconSbtiBackend.DTOs;

namespace SeconSbtiBackend.Interfaces;

public interface IAtmozVehicleExportService
{
    Task<AtmozVehicleExportResponse> GetVehiclesAsync(int year, CancellationToken cancellationToken);
}
