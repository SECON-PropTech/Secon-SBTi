namespace SeconSbtiBackend.Services;

/// <summary>
/// The standard list: the 26 service categories, and the accounts Secon reported in each of them for 2025.
/// Copied from "Kategorisering tjänster och varor från 2025.xlsx". Added from the Tjänstekonton page.
/// </summary>
public static class ServiceAccountDefaults
{
    public static readonly IReadOnlyList<DefaultServiceCategory> Categories =
    [
        new("Arkitektur och teknik", []),
        new("Bank och finans", ["6570"]),
        new("Bar och restaurang", ["6072", "7631", "7632"]),
        new("Bygg- och anläggningsarbeten", []),
        new("Ekonomi och juridik", ["6310", "6320", "6420", "6530"]),
        new("Fastighetstjänster", []),
        new("Forskning och utveckling", []),
        new("Förlagstjänster", ["6970"]),
        new("Grafik och design", []),
        new("Hälso- och sjukvård", ["7395", "7620"]),
        new("IT- och datakonsulttjänster", ["6540", "6546", "6550"]),
        new("Kultur, fritid och nöje", []),
        new("Legoarbeten och underentreprenad", ["4425", "4600"]),
        new("Media och produktion", []),
        new("Offentlig förvaltning mm.", []),
        new("Post och kurir", ["5710"]),
        new("Reklam och marknadsföring", ["5910", "5930"]),
        new("Rekrytering och bemanning", []),
        new("Service, installation och reparation", ["5500"]),
        new("Städning och fastighetsservice", ["5160", "5162"]),
        new("Stödtjänster till utvinning", []),
        new("Säkerhetstjänster", ["6370"]),
        new("Telekommunikation", ["6212"]),
        new("Utbildning", ["7610"]),
        new("Vatten och avlopp", ["5140"]),
        new("Övriga tjänster", ["6150", "6590", "6981", "6982", "6991", "6992"]),
    ];
}

public record DefaultServiceCategory(string Name, string[] Accounts);
