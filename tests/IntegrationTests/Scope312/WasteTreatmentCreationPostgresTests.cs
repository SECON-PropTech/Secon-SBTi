using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.DTOs.Scope312;
using tests.IntegrationTests.PostgresTests.Infrastructure;
using Xunit;

namespace tests.IntegrationTests.Scope312;

/// <summary>
/// Verifies persistence and concurrent duplicate handling against PostgreSQL.
/// Each test uses an isolated database in the existing test container.
/// Authorization and request validation are covered by the HTTP tests.
/// </summary>
[Collection("db")]
public class WasteTreatmentCreationPostgresTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Create_persists_trimmed_treatment_without_creating_materials()
    {
        var connectionString = await CreateDatabaseAsync();

        WasteTreatmentResponse created;

        await using (var db = CreateContext(connectionString))
        {
            var controller = new WasteTreatmentsController(db);

            var result = await controller.Create(
                new CreateWasteTreatmentRequest
                {
                    Name = "  Testbehandling  "
                },
                CancellationToken.None);

            var response = Assert.IsType<ObjectResult>(result);

            Assert.Equal(201, response.StatusCode);

            created = Assert.IsType<WasteTreatmentResponse>(
                response.Value);

            Assert.NotEqual(Guid.Empty, created.Id);
            Assert.Equal("Testbehandling", created.Name);
        }

        // Read through a new context to verify database persistence.
        await using var verificationDb = CreateContext(connectionString);

        var saved = Assert.Single(
            await verificationDb.WasteTreatments
                .AsNoTracking()
                .ToListAsync());

        Assert.Equal(created.Id, saved.Id);
        Assert.Equal("Testbehandling", saved.Name);

        Assert.Empty(await verificationDb.Materials.ToListAsync());
        Assert.Empty(
            await verificationDb.SoldProductMaterials.ToListAsync());
    }

    [Fact]
    public async Task Concurrent_creates_return_201_and_400_for_same_name()
    {
        var connectionString = await CreateDatabaseAsync();
        var interceptor = new ConcurrentSaveInterceptor();

        await using var firstDb = CreateContext(
            connectionString,
            interceptor);

        await using var secondDb = CreateContext(
            connectionString,
            interceptor);

        var firstController = new WasteTreatmentsController(firstDb);
        var secondController = new WasteTreatmentsController(secondDb);

        var firstRequest = firstController.Create(
            new CreateWasteTreatmentRequest
            {
                Name = "  Testbehandling  "
            },
            CancellationToken.None);

        var secondRequest = secondController.Create(
            new CreateWasteTreatmentRequest
            {
                Name = "Testbehandling"
            },
            CancellationToken.None);

        var results = await Task.WhenAll(firstRequest, secondRequest);

        // Both requests must reach SaveChanges before either INSERT runs.
        Assert.Equal(2, interceptor.SaveAttempts);

        var createdResult = Assert.IsAssignableFrom<ObjectResult>(
            Assert.Single(
                results,
                result => result is ObjectResult { StatusCode: 201 }));

        var created = Assert.IsType<WasteTreatmentResponse>(
            createdResult.Value);

        var rejectedResult = Assert.IsAssignableFrom<ObjectResult>(
            Assert.Single(
                results,
                result => result is ObjectResult { StatusCode: 400 }));

        var problem = Assert.IsType<ValidationProblemDetails>(
            rejectedResult.Value);

        Assert.Contains("name", problem.Errors.Keys);
        Assert.Equal(
            new[]
            {
                "Det finns redan en slutbehandling med det namnet."
            },
            problem.Errors["name"]);

        await using var verificationDb = CreateContext(connectionString);

        var saved = Assert.Single(
            await verificationDb.WasteTreatments
                .AsNoTracking()
                .ToListAsync());

        Assert.Equal(created.Id, saved.Id);
        Assert.Equal("Testbehandling", saved.Name);
    }

    private async Task<string> CreateDatabaseAsync()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await PostgresFixture.ApplyMigrationsAsync(connectionString);

        return connectionString;
    }

    private static ApplicationDbContext CreateContext(
        string connectionString,
        SaveChangesInterceptor? interceptor = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString);

        if (interceptor is not null)
        {
            options.AddInterceptors(interceptor);
        }

        return new ApplicationDbContext(options.Options);
    }

    /// <summary>
    /// Holds the first save until both requests have passed the name lookup.
    /// PostgreSQL then enforces the real unique constraint during INSERT.
    /// </summary>
    private sealed class ConcurrentSaveInterceptor : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource<bool> bothReady =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private int saveAttempts;

        public int SaveAttempts => Volatile.Read(ref saveAttempts);

        public override async ValueTask<InterceptionResult<int>>
            SavingChangesAsync(
                DbContextEventData eventData,
                InterceptionResult<int> result,
                CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref saveAttempts) == 2)
            {
                bothReady.TrySetResult(true);
            }

            await bothReady.Task.WaitAsync(
                TimeSpan.FromSeconds(15),
                cancellationToken);

            return result;
        }
    }
}