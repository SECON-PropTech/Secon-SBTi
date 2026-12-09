namespace SeconSbtiBackend.DTOs;

/// <summary>
/// One row for the tab "3.1 Köpta varor" in the Atmoz collection file (Insamlingsfil).
/// The properties are columns B–M in order. Values use the file's own words (SEK, Uppmätt)
/// so the row can be pasted as it is.
/// </summary>
public sealed record AtmozPurchasedGoodRow(
    string OrgLevel1,           // B  Org. nivå 1
    string? OrgLevel2,          // C  Org. nivå 2
    string? OrgLevel3,          // D  Org. nivå 3
    string Supplier,            // E  Leverantör
    string? ProductionRegion,   // F  Produktionsland/ Region
    string? Category,           // G  Kategori. Null when the supplier has no category allocation.
    string? Goods,              // H  Vara
    string? Specification,      // I  Specifikation (valfritt)
    decimal ActivityData,       // J  Aktivitetsdata
    string Unit,                // K  Enhet
    string MeasuredOrEstimated, // L  Uppmätt/ uppskattat?
    string? Comment);           // M  Kommentar

public sealed record AtmozPurchasedGoodsExportResponse(
    int Year,
    List<AtmozPurchasedGoodRow> Rows);
