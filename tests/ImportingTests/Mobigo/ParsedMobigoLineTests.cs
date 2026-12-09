
using FluentAssertions;
using SeconSbtiBackend.Importing.Mobigo;
using Xunit;

namespace tests.ImportingTests.Mobigo;

public class ParsedMobigoLineTests
{
    [Fact]
    public void Stores_all_properties()
    {
        var line = new ParsedMobigoLine
        {
            RowNumber = 5,
            WorkOrder = "U012460",
            Status = "Klart",
            Customer = "Acme AB",
            ArticleNumber = "700002115",
            Name = "Material",
            DeliveryDate = new DateOnly(2026, 1, 10),
            Quantity = 2m,
            Unit = "st",
            Invoiced = true,
            UnitPrice = 100m,
            Discount = -0.10m,
            Amount = 180m
        };

        line.RowNumber.Should().Be(5);
        line.WorkOrder.Should().Be("U012460");
        line.Status.Should().Be("Klart");
        line.Customer.Should().Be("Acme AB");
        line.ArticleNumber.Should().Be("700002115");
        line.Name.Should().Be("Material");
        line.DeliveryDate.Should().Be(new DateOnly(2026, 1, 10));
        line.Quantity.Should().Be(2m);
        line.Unit.Should().Be("st");
        line.Invoiced.Should().BeTrue();
        line.UnitPrice.Should().Be(100m);
        line.Discount.Should().Be(-0.10m);
        line.Amount.Should().Be(180m);
    }

    [Fact]
    public void Optional_properties_can_be_null()
    {
        var line = new ParsedMobigoLine
        {
            RowNumber = 5,
            WorkOrder = "AVT-0068-0015",
            Status = null,
            Customer = null,
            ArticleNumber = null,
            Name = null,
            DeliveryDate = null,
            Quantity = null,
            Unit = null,
            Invoiced = false,
            UnitPrice = null,
            Discount = null,
            Amount = null
        };

        line.Status.Should().BeNull();
        line.Customer.Should().BeNull();
        line.ArticleNumber.Should().BeNull();
        line.Name.Should().BeNull();
        line.DeliveryDate.Should().BeNull();
        line.Quantity.Should().BeNull();
        line.Unit.Should().BeNull();
        line.Invoiced.Should().BeFalse();
        line.UnitPrice.Should().BeNull();
        line.Discount.Should().BeNull();
        line.Amount.Should().BeNull();
    }
}
