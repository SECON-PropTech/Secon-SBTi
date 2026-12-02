using System.Text.Json;
using FluentAssertions;
using SeconSbtiBackend.DTOs.Scope312;
using Xunit;

namespace tests.DTOsTests;

public class ProductMaterialDtosTests
{
    private static ProductMaterialResponse CreateMaterial(string name = "Plast", decimal weightKg = 2.5m) =>
        new(Guid.NewGuid(), name, weightKg, Guid.NewGuid(), "Materialåtervinning");

    /*********************ProductMaterialResponse*********************/
    [Fact]
    public void ProductMaterialResponse_ExposesAllValues()
    {
        var materialId = Guid.NewGuid();
        var treatmentId = Guid.NewGuid();

        var response = new ProductMaterialResponse(materialId, "Plast", 2.5m, treatmentId, "Materialåtervinning");
        response.MaterialId.Should().Be(materialId);
        response.MaterialName.Should().Be("Plast");
        response.WeightKg.Should().Be(2.5m);
        response.TreatmentId.Should().Be(treatmentId);
        response.TreatmentName.Should().Be("Materialåtervinning");
    }

    [Fact]
    public void ProductMaterialResponse_RecordMembers_Work()
    {
        var materialId = Guid.NewGuid();
        var treatmentId = Guid.NewGuid();
        var response = new ProductMaterialResponse(materialId, "Plast", 2.5m, treatmentId, "Deponi");
        var same = new ProductMaterialResponse(materialId, "Plast", 2.5m, treatmentId, "Deponi");
        var changed = response with { WeightKg = 10m };
        var (deconstructedMaterialId, name, weight, deconstructedTreatmentId, treatmentName) = response;

        response.Should().Be(same);
        response.GetHashCode().Should().Be(same.GetHashCode());
        changed.Should().NotBe(response);
        changed.WeightKg.Should().Be(10m);
        response.ToString().Should().Contain("Plast");
        (deconstructedMaterialId, name, weight, deconstructedTreatmentId, treatmentName)
            .Should().Be((materialId, "Plast", 2.5m, treatmentId, "Deponi"));
    }

    [Fact]
    public void ProductMaterialResponse_ZeroWeight_IsKeptAsZero()
    {
        // 0 kg is an accepted value
        CreateMaterial(weightKg: 0m).WeightKg.Should().Be(0m);
    }

    /******************ProductMaterialsResponse*******************/
    [Fact]
    public void ProductMaterialsResponse_ExposesAllValues()
    {
        var productId = Guid.NewGuid();
        var materials = new List<ProductMaterialResponse> { CreateMaterial("Plast"), CreateMaterial("Stål", 10m) };

        var response = new ProductMaterialsResponse(productId, "Fläkt A", "ART-1", materials);
        response.ProductId.Should().Be(productId);
        response.ProductName.Should().Be("Fläkt A");
        response.ArticleNo.Should().Be("ART-1");
        response.Materials.Should().Equal(materials);
    }

    [Fact]
    public void ProductMaterialsResponse_ArticleNoCanBeNull()
    {
        var response = new ProductMaterialsResponse(Guid.NewGuid(), "Fläkt A", null, []);
        response.ArticleNo.Should().BeNull();
    }

    [Fact]
    public void ProductMaterialsResponse_ProductWithoutMaterials_HasEmptyList()
    {
        var response = new ProductMaterialsResponse(Guid.NewGuid(), "Fläkt A", null, []);
        response.Materials.Should().NotBeNull();
        response.Materials.Should().BeEmpty();
    }

    [Fact]
    public void ProductMaterialsResponse_RecordMembers_Work()
    {
        var productId = Guid.NewGuid();
        // Samma listinstans, eftersom records jämför listor på referens.
        IReadOnlyList<ProductMaterialResponse> materials = [CreateMaterial()];
        var response = new ProductMaterialsResponse(productId, "Fläkt A", "ART-1", materials);
        var same = new ProductMaterialsResponse(productId, "Fläkt A", "ART-1", materials);
        var changed = response with { ProductName = "Fläkt B" };
        var (deconstructedId, name, articleNo, deconstructedMaterials) = response;

        response.Should().Be(same);
        response.GetHashCode().Should().Be(same.GetHashCode());
        changed.Should().NotBe(response);
        changed.ProductName.Should().Be("Fläkt B");
        response.ToString().Should().Contain("Fläkt A");
        deconstructedId.Should().Be(productId);
        name.Should().Be("Fläkt A");
        articleNo.Should().Be("ART-1");
        deconstructedMaterials.Should().BeSameAs(materials);
    }

    /*************************JSON*********************************/
    [Fact]
    public void ProductMaterialsResponse_SerializesWithCamelCaseNames()
    {
        var productId = Guid.NewGuid();
        var material = CreateMaterial("Plast", 2.5m);
        var response = new ProductMaterialsResponse(productId, "Fläkt A", null, [material]);

        var json = JsonSerializer.Serialize(response, JsonSerializerOptions.Web);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.GetProperty("productId").GetGuid().Should().Be(productId);
        root.GetProperty("productName").GetString().Should().Be("Fläkt A");
        root.GetProperty("articleNo").ValueKind.Should().Be(JsonValueKind.Null);

        var materialJson = root.GetProperty("materials").EnumerateArray().Single();
        materialJson.GetProperty("materialId").GetGuid().Should().Be(material.MaterialId);
        materialJson.GetProperty("materialName").GetString().Should().Be("Plast");
        materialJson.GetProperty("weightKg").GetDecimal().Should().Be(2.5m);
        materialJson.GetProperty("treatmentId").GetGuid().Should().Be(material.TreatmentId);
        materialJson.GetProperty("treatmentName").GetString().Should().Be("Materialåtervinning");
    }
}