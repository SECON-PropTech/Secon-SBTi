using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs.Scope312;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Services;

public sealed class AtmozScope312ExportService(
    ApplicationDbContext dbContext,
    ProductMaterialQueryService materialService)
    : IAtmozScope312ExportService
{
    private static readonly StringComparer SwedishOrder =
        StringComparer.Create(
            CultureInfo.GetCultureInfo("sv-SE"),
            ignoreCase: true);

    public async Task<AtmozScope312ExportResponse> GetProductsAsync(
        int year,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 2000);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, 2100);

        var periodStart = new DateOnly(year, 1, 1);
        var nextPeriodStart = periodStart.AddYears(1);

        // Reuse the material data shown on the Scope 3.12 page.
        var products = await materialService
            .GetAllProductMaterialsAsync(cancellationToken);

        var entries = await dbContext.MobigoMaterialLines
            .Where(line =>
                line.Date >= periodStart &&
                line.Date < nextPeriodStart &&
                line.Quantity > 0)
            .OrderBy(line => line.Date)
            .ThenBy(line => line.Id)
            .Select(line => new
            {
                line.ProductId,
                line.Quantity,
                line.MeasurementQuality,
                line.Comment
            })
            .ToListAsync(cancellationToken);

        var entriesByProduct = entries.ToLookup(entry => entry.ProductId);
        var rows = new List<AtmozScope312Row>();
        var productsWithoutMaterials = new List<string>();

        foreach (var product in products)
        {
            var productEntries = entriesByProduct[product.ProductId].ToList();

            if (productEntries.Count == 0)
            {
                continue;
            }

            if (product.Materials.Count == 0)
            {
                productsWithoutMaterials.Add(
                    string.IsNullOrWhiteSpace(product.ArticleNo)
                        ? product.ProductName
                        : $"{product.ProductName} ({product.ArticleNo})");

                continue;
            }

            foreach (var qualityGroup in productEntries.GroupBy(
                entry => entry.MeasurementQuality))
            {
                var quantity = qualityGroup.Sum(entry => entry.Quantity);

                var comment = JoinComments(
                    qualityGroup.Select(entry => entry.Comment));

                foreach (var material in product.Materials)
                {
                    var weightKg = quantity * material.WeightKg;

                    if (weightKg == 0)
                    {
                        continue;
                    }

                    rows.Add(new AtmozScope312Row(
                        OrgLevel1: "Secon",
                        OrgLevel2: null,
                        OrgLevel3: null,
                        Country: null,
                        ProductType: ExcelText.Escape(product.ProductName),
                        WasteType: ExcelText.Escape(material.MaterialName),
                        WasteTreatment: ExcelText.Escape(material.TreatmentName),
                        WeightKg: weightKg,
                        MeasuredOrEstimated:
                            qualityGroup.Key == "measured"
                                ? "Uppmätt"
                                : "Uppskattat",
                        Comment: ExcelText.Escape(comment)));
                }
            }
        }

        var sortedRows = rows
            .OrderBy(row => row.ProductType, SwedishOrder)
            .ThenBy(row => row.WasteType, SwedishOrder)
            .ThenBy(row => row.WasteTreatment, SwedishOrder)
            .ThenBy(row => row.MeasuredOrEstimated, SwedishOrder)
            .ToList();

        return new AtmozScope312ExportResponse(
            year,
            sortedRows,
            productsWithoutMaterials
                .OrderBy(name => name, SwedishOrder)
                .ToList());
    }

    private static string? JoinComments(IEnumerable<string?> comments)
    {
        var values = comments
            .Select(comment => comment?.Trim())
            .OfType<string>()
            .Where(comment => comment.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return values.Count == 0 ? null : string.Join("; ", values);
    }
}