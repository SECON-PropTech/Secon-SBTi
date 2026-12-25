using SeconSbtiBackend.DTOs;

namespace SeconSbtiBackend.Interfaces;

public interface IServiceAccountMappingService
{
    Task<List<ServiceCategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken);

    Task<List<ServiceAccountMappingResponse>> GetAllAsync(CancellationToken cancellationToken);

    Task<ServiceAccountMappingResult> CreateAsync(
        CreateServiceAccountMappingRequest request,
        CancellationToken cancellationToken);

    Task<ServiceAccountMappingResult> UpdateAsync(
        string accountNo,
        UpdateServiceAccountMappingRequest request,
        CancellationToken cancellationToken);

    Task<ServiceAccountMappingResult> DeleteAsync(string accountNo, CancellationToken cancellationToken);

    Task<ServiceAccountDefaultsResponse> AddDefaultsAsync(CancellationToken cancellationToken);
}
