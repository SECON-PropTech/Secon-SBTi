using FluentAssertions;
using NSubstitute;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Services;

namespace tests.ServicesTests;

public class AtmozExportServiceTests
{
    [Fact]
    public async Task GetPurchasedGoodsAsync_Escapes_formula_category_and_keeps_regular_text()
    {
        var formulaSupplierId = Guid.NewGuid();
        var regularSupplierId = Guid.NewGuid();
        var goodsService = Substitute.For<IPurchasedGoodsService>();
        var supplierService = Substitute.For<ISupplierCategoryAllocationService>();


        goodsService.GetAllAsync(2026, null, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(PurchasedGoodsResult<List<PurchasedGoodResponse>>.Success(
            [
                Good(formulaSupplierId, "=SUM(A1)"),
                Good(regularSupplierId, "Ashell/Något Annat()")
            ])));
        supplierService.GetSuppliersAsync(null, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new List<SupplierResponse>
            {
                new(formulaSupplierId, "Formula supplier"),
                new(regularSupplierId, "Regular supplier")
            }));


        var sut = new AtmozExportService(goodsService, supplierService);
        var result = await sut.GetPurchasedGoodsAsync(2026, CancellationToken.None);

        result.Rows.Should().ContainSingle(row => row.Supplier == "Formula supplier")
            .Which.Category.Should().Be("'=SUM(A1)");
        result.Rows.Should().ContainSingle(row => row.Supplier == "Regular supplier")
            .Which.Category.Should().Be("Ashell/Något Annat()");
    }


    private static PurchasedGoodResponse Good(Guid supplierId, string category) => new()
    {
        Id = Guid.NewGuid(),
        SupplierId = supplierId,
        Categories =
        [
            new PurchasedGoodCategoryResponse
            {
                PurchaseCategoryId = Guid.NewGuid(),
                Name = category,
                Share = 1m
            }
        ],
        TransactionDate = new DateOnly(2026, 1, 1),
        Value = 100m,
        Unit = "sek",
        MeasurementQuality = "measured"
    };
}
