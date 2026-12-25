using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Models;

namespace SeconSbtiBackend.Services;

/// <summary>
/// Which Visma accounts count as purchased services (scope 3.1), and the service category each is reported in.
/// </summary>
public sealed class ServiceAccountMappingService(ApplicationDbContext context) : IServiceAccountMappingService
{
    private const string MappingNotFound = "Kontot är inte kopplat till någon tjänstekategori längre. Ladda om sidan.";

    public async Task<List<ServiceCategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        return await context.ServiceCategories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new ServiceCategoryResponse(category.Id, category.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ServiceAccountMappingResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await QueryMappings().ToListAsync(cancellationToken);
    }

    public async Task<ServiceAccountMappingResult> CreateAsync(
        CreateServiceAccountMappingRequest request,
        CancellationToken cancellationToken)
    {
        var accountNo = request.AccountNo!;

        if (await context.AccountCategoryMappings.AnyAsync(mapping => mapping.AccountNo == accountNo, cancellationToken))
        {
            return ServiceAccountMappingResult.ValidationError(
                "accountNo",
                $"Konto {accountNo} är redan kopplat till en tjänstekategori. Ändra det i listan i stället.");
        }

        if (!await CategoryExists(request.ServiceCategoryId!.Value, cancellationToken))
        {
            return CategoryNotFound();
        }

        context.AccountCategoryMappings.Add(new AccountCategoryMapping
        {
            AccountNo = accountNo,
            ServiceCategoryId = request.ServiceCategoryId.Value,
            ServiceLabel = CleanLabel(request.ServiceLabel)
        });

        await context.SaveChangesAsync(cancellationToken);

        var created = await QueryMappings(accountNo).SingleAsync(cancellationToken);

        return ServiceAccountMappingResult.Success(created);
    }

    // Changing the category also moves the account's earlier purchased services,
    // since the category is looked up when they are read, not stored with them.
    public async Task<ServiceAccountMappingResult> UpdateAsync(
        string accountNo,
        UpdateServiceAccountMappingRequest request,
        CancellationToken cancellationToken)
    {
        var mapping = await context.AccountCategoryMappings.FindAsync([accountNo.Trim()], cancellationToken);

        if (mapping is null)
        {
            return ServiceAccountMappingResult.NotFound(MappingNotFound);
        }

        if (!await CategoryExists(request.ServiceCategoryId!.Value, cancellationToken))
        {
            return CategoryNotFound();
        }

        mapping.ServiceCategoryId = request.ServiceCategoryId.Value;
        mapping.ServiceLabel = CleanLabel(request.ServiceLabel);

        await context.SaveChangesAsync(cancellationToken);

        return ServiceAccountMappingResult.Success();
    }

    public async Task<ServiceAccountMappingResult> DeleteAsync(string accountNo, CancellationToken cancellationToken)
    {
        accountNo = accountNo.Trim();

        // purchased_service has no foreign key to the mapping, so the database would let the delete through
        // and the account's purchased services would lose their category without anyone noticing.
        var usedCount = await context.PurchasedServices.CountAsync(service => service.AccountNo == accountNo, cancellationToken);

        if (usedCount > 0)
        {
            return ServiceAccountMappingResult.Conflict(
                $"Konto {accountNo} används av {usedCount} registrerade köpta tjänster och kan inte tas bort. " +
                "Byt tjänstekategori i stället om kontot har hamnat fel.");
        }

        var deletedCount = await context.AccountCategoryMappings
            .Where(mapping => mapping.AccountNo == accountNo)
            .ExecuteDeleteAsync(cancellationToken);

        return deletedCount == 0
            ? ServiceAccountMappingResult.NotFound(MappingNotFound)
            : ServiceAccountMappingResult.Success();
    }

    // Only adds what is missing, so nothing a user has changed is overwritten and pressing the button twice is harmless.
    public async Task<ServiceAccountDefaultsResponse> AddDefaultsAsync(CancellationToken cancellationToken)
    {
        var categoryIdsByName = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

        foreach (var category in await context.ServiceCategories.AsNoTracking().ToListAsync(cancellationToken))
        {
            categoryIdsByName.TryAdd(category.Name, category.Id);
        }

        var mappedAccounts = (await context.AccountCategoryMappings
                .AsNoTracking()
                .Select(mapping => mapping.AccountNo)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var categoriesAdded = 0;
        var accountsAdded = 0;

        foreach (var defaultCategory in ServiceAccountDefaults.Categories)
        {
            if (!categoryIdsByName.TryGetValue(defaultCategory.Name, out var categoryId))
            {
                categoryId = Guid.NewGuid();
                context.ServiceCategories.Add(new ServiceCategory { Id = categoryId, Name = defaultCategory.Name });
                categoryIdsByName[defaultCategory.Name] = categoryId;
                categoriesAdded++;
            }

            foreach (var accountNo in defaultCategory.Accounts)
            {
                if (mappedAccounts.Add(accountNo))
                {
                    context.AccountCategoryMappings.Add(new AccountCategoryMapping
                    {
                        AccountNo = accountNo,
                        ServiceCategoryId = categoryId
                    });
                    accountsAdded++;
                }
            }
        }

        // One save, so either the whole list is added or none of it.
        await context.SaveChangesAsync(cancellationToken);

        return new ServiceAccountDefaultsResponse(categoriesAdded, accountsAdded);
    }

    // The account is filtered here, since EF Core can't translate a filter on the response to SQL.
    private IQueryable<ServiceAccountMappingResponse> QueryMappings(string? accountNo = null)
    {
        // Account numbers are four digits, so sorting the text sorts them as numbers.
        return context.AccountCategoryMappings
            .AsNoTracking()
            .Where(mapping => accountNo == null || mapping.AccountNo == accountNo)
            .OrderBy(mapping => mapping.AccountNo)
            .Select(mapping => new ServiceAccountMappingResponse(
                mapping.AccountNo,
                mapping.ServiceLabel,
                mapping.ServiceCategoryId,
                mapping.ServiceCategory.Name));
    }

    private Task<bool> CategoryExists(Guid categoryId, CancellationToken cancellationToken) =>
        context.ServiceCategories.AnyAsync(category => category.Id == categoryId, cancellationToken);

    private static ServiceAccountMappingResult CategoryNotFound() =>
        ServiceAccountMappingResult.ValidationError("serviceCategoryId", "Tjänstekategorin finns inte. Ladda om sidan.");

    private static string? CleanLabel(string? label) =>
        string.IsNullOrWhiteSpace(label) ? null : label.Trim();
}
