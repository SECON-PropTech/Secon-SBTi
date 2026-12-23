using System.Globalization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Models;

namespace SeconSbtiBackend.Calculations;
/// <summary>
/// Calculations for scope 3.11, use of sold products (FK-S.05).
/// </summary>
public static class EnergyConsumptionCalculator
{
    /// <summary>
    /// Lifetime energy use in kWh: quantity × kWh/year × lifetime.
    /// Returns null when data is missing, so it is never mistaken for 0 (IF-SG.03).
    /// A product with 0 kWh/year gives 0 even without a lifetime.
    /// 
    /// Static since it is a pure calculation, no state or dependencies needed.
    /// </summary>
    public static decimal? CalculateActivityKwh(decimal quantity, decimal? kwhPerYear, decimal? lifetimeYears)
    {
        if (kwhPerYear is null)
        {
            return null;   
        }

        if (kwhPerYear == 0)
        {
            return 0;
        }
        
        if (lifetimeYears is null)
        {
            return null;
        }
        
        return quantity * kwhPerYear.Value * lifetimeYears.Value;
    }

    /// <summary>
    /// What a product lacks before it can be reported: "kwh", "lifetime" and/or "group".
    /// Empty list = complete. Lifetime is not needed when kWh/year is 0.
    /// 
    /// Static since it is a pure calculation, no state or dependencies needed.
    /// </summary>
    public static IReadOnlyList<string> FindMissingFields(decimal? kwhPerYear, decimal? lifetimeYears, Guid? groupId)
    {
        var missing = new List<string>();

        if (kwhPerYear is null)
        {
            missing.Add("kwh");
        }
        
        if (lifetimeYears is null && kwhPerYear != 0)
        {
            missing.Add("lifetime");
        }
         
        if (groupId is null)
        {
            missing.Add("group");
        } 

        return missing;
    }

    /// <summary>
    /// Builds the full scope 3.11 report from the products sold during the year.
    /// Only products with a calculated activity count towards totals and shares.
    /// </summary>
    public static EnergyConsumptionResponse BuildReport(int year, IReadOnlyList<(SoldProduct Product, decimal Quantity)> soldProducts)
    {
        var productRows = soldProducts
            .Select(soldProduct => ToProductRow(soldProduct.Product, soldProduct.Quantity))
            .OrderBy(productRow => productRow.Name)
            .ToList();

        var totalActivityKwh = productRows.Sum(productRow => productRow.ActivityKwh ?? 0);

        var groupSummaries = productRows
            .GroupBy(productRow => (productRow.GroupId, productRow.GroupName))
            .Select(rowsInGroup => ToGroupSummary(rowsInGroup.Key.GroupId, rowsInGroup.Key.GroupName, rowsInGroup.ToList(), totalActivityKwh))
            .OrderByDescending(groupSummary => groupSummary.ActivityKwh)
            .ToList();

        return new EnergyConsumptionResponse(year, totalActivityKwh, groupSummaries, productRows);
    }

    /// <summary>
    /// Turns one sold product into a report row with activity and warnings.
    /// </summary>
    private static EnergyProductRow ToProductRow(SoldProduct product, decimal quantity)
    {
        return new EnergyProductRow(
            ProductId: product.Id,
            ArticleNo: product.ArticleNo,
            Name: product.Name,
            GroupId: product.GroupId,
            GroupName: product.Group?.Name,
            Quantity: quantity,
            KwhPerYear: product.KwhPerYear,
            LifetimeYears: product.LifetimeYears,
            MeasurementQuality: product.MeasurementQuality,
            Comment: product.Comment,
            ActivityKwh: CalculateActivityKwh(quantity, product.KwhPerYear, product.LifetimeYears),
            Missing: FindMissingFields(product.KwhPerYear, product.LifetimeYears, product.GroupId));
    }

    /// <summary>
    /// Sums the products in one group and calculates the group's share of the total.
    /// Products without a group end up in "Ingen grupp".
    /// </summary>
    private static EnergyGroupSummary ToGroupSummary(
        Guid? groupId, string? groupName, List<EnergyProductRow> rowsInGroup, decimal totalActivityKwh)
    {
        var groupActivityKwh = rowsInGroup.Sum(productRow => productRow.ActivityKwh ?? 0);

        return new EnergyGroupSummary(
            GroupId: groupId,
            GroupName: groupName ?? "Ingen grupp",
            ActivityKwh: groupActivityKwh,
            SharePercent: SharePercent(groupActivityKwh, totalActivityKwh),
            ProductCount: rowsInGroup.Count,
            IncompleteCount: rowsInGroup.Count(productRow => productRow.Missing.Count > 0));
    }

    private static readonly CultureInfo Swedish = CultureInfo.GetCultureInfo("sv-SE");

    private static readonly StringComparer SwedishOrder = StringComparer.Create(Swedish, ignoreCase: true);

    /// <summary>
    /// Rows for the Atmoz tab "3.11 Användning av sålda prod.": one per product group and measurement quality.
    /// Only complete products with energy use count; products missing data are left out here.
    /// </summary>
    public static List<AtmozScope311Row> BuildAtmozRows(IEnumerable<EnergyProductRow> products)
    {
        return products
            .Where(product => product.Missing.Count == 0 && product.ActivityKwh > 0)
            .GroupBy(product => (product.GroupId, product.GroupName, Measured: product.MeasurementQuality == "measured"))
            .Select(group => new AtmozScope311Row(
                OrgLevel1: "Secon",
                OrgLevel2: null,
                OrgLevel3: null,
                Country: null,
                ProductType: group.Key.GroupName!,
                Usage: "Energiförbrukning",
                ActivityData: group.Sum(product => product.ActivityKwh!.Value),
                Unit: "kWh",
                // Anything not explicitly measured is reported as estimated, so only list values reach Atmoz.
                MeasuredOrEstimated: group.Key.Measured ? "Uppmätt" : "Uppskattat",
                Comment: AtmozComment(group.ToList())))
            .OrderBy(row => row.ProductType, SwedishOrder)
            .ThenBy(row => row.MeasuredOrEstimated, SwedishOrder)
            .ToList();
    }

    /// <summary>
    /// Shows how the kWh was reached, e.g. "15 st sålda, livslängd 10–15 år".
    /// Only called for complete products with energy use, so every lifetime is set.
    /// </summary>
    private static string AtmozComment(List<EnergyProductRow> products)
    {
        // Compared after formatting, so 10,001 and 10,004 give "10" and not "10–10".
        var shortest = Format(products.Min(product => product.LifetimeYears!.Value));
        var longest = Format(products.Max(product => product.LifetimeYears!.Value));
        var lifetime = shortest == longest ? shortest : $"{shortest}–{longest}";

        return $"{Format(products.Sum(product => product.Quantity))} st sålda, livslängd {lifetime} år";
    }

    // "0.##" drops trailing zeros that decimals from the database keep (15.00 -> 15).
    private static string Format(decimal value) => value.ToString("0.##", Swedish);

    /// <summary>
    /// A part's share of the total in percent, rounded to two decimals.
    /// Returns 0 instead of dividing by zero when no product has activity yet.
    /// </summary>    
    private static decimal SharePercent(decimal partKwh, decimal totalKwh)
    {
        return totalKwh == 0 ? 0 : Math.Round(partKwh / totalKwh * 100, 2);
    }

}