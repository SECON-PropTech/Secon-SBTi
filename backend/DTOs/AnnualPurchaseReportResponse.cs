namespace SeconSbtiBackend.DTOs;

public sealed record AnnualPurchaseTotal(string Unit, decimal Value, int Count);

public sealed record AnnualPurchaseReportResponse(
    int Year,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    List<AnnualPurchaseTotal> Goods,
    AnnualPurchaseTotal Services);
