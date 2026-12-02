using System.Security.Claims;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Importing.Mobigo;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.PostgresTests;

public sealed class MobigoImportRollbackTests(PostgresFixture fixture) : DbTestBase(fixture)
{
    [Fact]
    public async Task Failure_after_the_first_material_line_rolls_back_everything_and_allows_a_retry()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var connectionString = await Fixture.CreateDatabaseAsync();
        await PostgresFixture.ApplyMigrationsAsync(connectionString);
        var userId = await ScalarOnAsync<Guid>(connectionString,
            "INSERT INTO app_user(first_name,last_name) VALUES('Import','Tester') RETURNING id");
        var existingProduct = await ScalarOnAsync<Guid>(connectionString,
            "INSERT INTO sold_product(article_no,name,measurement_quality) VALUES('existing','Existing product','estimated') RETURNING id");
        await ExecOnAsync(connectionString, """
            INSERT INTO mobigo_material_line(product_id,date,quantity,measurement_quality)
            VALUES($1, DATE '2026-01-01', 10, 'measured')
            """, existingProduct);
        var before = await ReadSnapshotAsync(connectionString);

        // Sequences survive rollback, so this also proves that saving reached the second material line.
        await ExecOnAsync(connectionString, """
            CREATE SEQUENCE import_test_inserts;
            CREATE FUNCTION fail_second_import_line() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF nextval('import_test_inserts') = 2 THEN
                    RAISE EXCEPTION 'Forced import test failure';
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER fail_import_line BEFORE INSERT ON mobigo_material_line
            FOR EACH ROW EXECUTE FUNCTION fail_second_import_line();
            """);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString).Options;
        using var services = new ServiceCollection().AddLogging().AddControllers().Services.BuildServiceProvider();
        using var fileStream = CreateFile();
        var file = new FormFile(fileStream, 0, fileStream.Length, "file", "test.xlsx");

        await using (var context = new ApplicationDbContext(options))
        {
            var controller = CreateController(context, services, userId);
            var response = await controller.Import(file, CancellationToken.None);
            var result = Assert.IsType<ObjectResult>(response.Result);
            var problem = Assert.IsType<ProblemDetails>(result.Value);

            Assert.Equal(StatusCodes.Status500InternalServerError, result.StatusCode);
            Assert.Contains("Förhandsgranska filen igen", problem.Detail!);
            Assert.DoesNotContain("Forced import test failure", problem.Detail!);
        }

        Assert.Equal(2L, await ScalarOnAsync<long>(connectionString, "SELECT last_value FROM import_test_inserts"));
        Assert.Equal(before, await ReadSnapshotAsync(connectionString));

        await ExecOnAsync(connectionString, "DROP TRIGGER fail_import_line ON mobigo_material_line");
        fileStream.Position = 0;

        await using (var context = new ApplicationDbContext(options))
        {
            var controller = CreateController(context, services, userId);
            var response = await controller.Import(file, CancellationToken.None);
            var result = Assert.IsType<ObjectResult>(response.Result);
            var imported = Assert.IsType<MobigoImportResponse>(result.Value);

            Assert.Equal(StatusCodes.Status201Created, result.StatusCode);
            Assert.NotNull(imported.ImportBatchId);
            Assert.Equal(2, imported.ToImport.Lines);
            Assert.Equal(3m, imported.ToImport.Quantity);
        }

        var after = await ReadSnapshotAsync(connectionString);
        Assert.Equal(before.Batches + 1, after.Batches);
        Assert.Equal(before.Files + 1, after.Files);
        Assert.Equal(before.Products + 2, after.Products);
        Assert.Equal(before.Lines + 2, after.Lines);
        Assert.Equal(before.Quantity + 3m, after.Quantity);

        fileStream.Position = 0;
        await using (var context = new ApplicationDbContext(options))
        {
            var controller = CreateController(context, services, userId);
            var response = await controller.Import(file, CancellationToken.None);
            var result = Assert.IsType<ConflictObjectResult>(response.Result);
            var blocked = Assert.IsType<MobigoImportResponse>(result.Value);
            Assert.Contains(MobigoBlockers.FileAlreadyImported, blocked.Blockers);
        }

        Assert.Equal(after, await ReadSnapshotAsync(connectionString));
    }

    private static MobigoImportsController CreateController(
        ApplicationDbContext context, IServiceProvider services, Guid userId)
    {
        var controller = ActivatorUtilities.CreateInstance<MobigoImportsController>(
            services, new MobigoImportService(context));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                RequestServices = services,
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"))
            }
        };
        return controller;
    }

    private static async Task<(long Batches, long Files, long Products, long Lines, decimal Quantity)>
        ReadSnapshotAsync(string connectionString) =>
        (
            await ScalarOnAsync<long>(connectionString, "SELECT count(*) FROM import_batch"),
            await ScalarOnAsync<long>(connectionString, "SELECT count(*) FROM import_batch_file"),
            await ScalarOnAsync<long>(connectionString, "SELECT count(*) FROM sold_product"),
            await ScalarOnAsync<long>(connectionString, "SELECT count(*) FROM mobigo_material_line"),
            await ScalarOnAsync<decimal>(connectionString, "SELECT coalesce(sum(quantity),0) FROM mobigo_material_line")
        );

    // Synthetic data keeps the test independent of Secon's exports.
    private static MemoryStream CreateFile()
    {
        object?[][] rows =
        [
            ["Uppdrag", "Task", "Kund", "Nr", "Namn", "Leveransdatum", "Antal", "Enhet", "Fakturerad", "Á-pris", "", "Summa"],
            ["WO41", "Klart", "Test customer", "410001", "New product one", new DateTime(2026, 1, 10), 1m, "st", "Ja", 100m, 0m, 100m],
            ["WO41", "Arkiverat", "Test customer", "410002", "New product two", new DateTime(2026, 1, 11), 2m, "st", "Nej", 100m, 0m, 200m],
            ["SUMMA:", 300m]
        ];
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Uppdragsrader");
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < rows[row].Length; column++)
            {
                sheet.Cell(row + 1, column + 1).Value = XLCellValue.FromObject(rows[row][column]);
            }
        }
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}
