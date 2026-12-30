using System.Globalization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Services;

/// <summary>
/// Builds rows that the user copies from the website and pastes into the Atmoz collection file.
/// </summary>
public sealed class AtmozExportService(
    IPurchasedGoodsService goodsService,
    ISupplierCategoryAllocationService supplierService) : IAtmozExportService
{
    // Org. nivå 1 as Secon filled it in last year. The system only holds Secon's data.
    private const string OrganisationName = "Secon";

    // Sorts Å, Ä and Ö last, like Excel does for Swedish users.
    private static readonly StringComparer SwedishOrder =
        StringComparer.Create(CultureInfo.GetCultureInfo("sv-SE"), ignoreCase: true);

    public async Task<AtmozPurchasedGoodsExportResponse> GetPurchasedGoodsAsync(
        int year,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, 9999);

        // Reuse the detail query so the export selects the same purchases as the list and the annual summary.
        var goods = (await goodsService.GetAllAsync(year, null, cancellationToken)).Value!;
        var supplierNames = (await supplierService.GetSuppliersAsync(null, cancellationToken))
            .ToDictionary(supplier => supplier.Id, supplier => supplier.Name);

        // Atmoz wants the year's total, not every invoice. Invoices imported from Visma have no goods name
        // or specification, so they become one group per supplier. Each group is then split per category.
        var rows = goods
            .GroupBy(good => new PurchaseGroup(
                good.SupplierId,
                Clean(good.GoodsName),
                Clean(good.Specification),
                good.Unit,
                good.MeasurementQuality))
            .SelectMany(group => ToRows(group.Key, group.ToList(), supplierNames[group.Key.SupplierId]))
            .Where(row => row.ActivityData != 0m)
            .OrderBy(row => row.Category is null) // Rows without a category last, so they are easy to find.
            .ThenBy(row => row.Category, SwedishOrder)
            .ThenBy(row => row.Supplier, SwedishOrder)
            .ThenBy(row => row.Goods, SwedishOrder)
            .ThenBy(row => row.Specification, SwedishOrder)
            .ThenBy(row => row.Unit, SwedishOrder)
            .ToList();

        return new(year, rows);
    }

    /// <summary>
    /// Splits a group's total over the supplier's categories, e.g. 50 % Maskiner and 50 % Metallvaror
    /// gives two rows with half the amount each.
    /// </summary>
    private static List<AtmozPurchasedGoodRow> ToRows(
        PurchaseGroup group,
        List<PurchasedGoodResponse> goods,
        string supplierName)
    {
        var total = Math.Round(goods.Sum(good => good.Value), 2);
        var comment = JoinComments(goods);

        // All purchases in a group have the same supplier and therefore the same allocation.
        var allocations = goods[0].Categories;

        if (allocations.Count == 0)
        {
            return [ToRow(group, supplierName, null, total, comment)];
        }

        var amounts = allocations
            .Select(allocation => Math.Round(total * allocation.Share, 2))
            .ToArray();

        // Rounding each share can leave an öre over or missing. Give it to the largest share
        // so the rows always add up to the total in the annual summary.
        var largest = 0;
        for (var index = 1; index < allocations.Count; index++)
        {
            if (allocations[index].Share > allocations[largest].Share)
            {
                largest = index;
            }
        }

        amounts[largest] += total - amounts.Sum();

        return allocations
            .Select((allocation, index) =>
                ToRow(group, supplierName, allocation.Name, amounts[index], comment))
            .ToList();
    }

    private static AtmozPurchasedGoodRow ToRow(
        PurchaseGroup group,
        string supplierName,
        string? category,
        decimal amount,
        string? comment) => new(
            OrgLevel1: OrganisationName,
            OrgLevel2: null,
            OrgLevel3: null,
            Supplier: ExcelText.Escape(supplierName),
            // The system has no country for suppliers yet. Atmoz treats an empty region as "Global".
            ProductionRegion: null,
            Category: ExcelText.Escape(category),
            Goods: ExcelText.Escape(group.GoodsName),
            Specification: ExcelText.Escape(group.Specification),
            ActivityData: amount,
            Unit: ToAtmozUnit(group.Unit),
            MeasuredOrEstimated: ToAtmozQuality(group.MeasurementQuality),
            Comment: ExcelText.Escape(comment));

    // Atmoz's unit list writes currencies in capitals ("SEK") and other units in lower case ("st", "kg").
    private static string ToAtmozUnit(string unit) =>
        unit.Equals("sek", StringComparison.OrdinalIgnoreCase) ? "SEK" : unit;

    private static string ToAtmozQuality(string measurementQuality) => measurementQuality switch
    {
        "measured" => "Uppmätt",
        "estimated" => "Uppskattat",
        _ => measurementQuality
    };

    private static string? JoinComments(List<PurchasedGoodResponse> goods)
    {
        var comments = goods
            .Select(good => Clean(good.Comment))
            .OfType<string>()
            .Distinct()
            .ToList();

        return comments.Count == 0 ? null : string.Join("; ", comments);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record PurchaseGroup(
        Guid SupplierId,
        string? GoodsName,
        string? Specification,
        string Unit,
        string MeasurementQuality);
}
