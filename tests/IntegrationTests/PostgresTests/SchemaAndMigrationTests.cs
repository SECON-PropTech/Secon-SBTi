using Microsoft.EntityFrameworkCore;
using Npgsql;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Data;
using SeconSbtiBackend.Services;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.PostgresTests;

public sealed class SchemaStructureTests(PostgresFixture fixture) : DbTestBase(fixture)
{
    [Theory]
    [InlineData("app_user")]
    [InlineData("user_role")]
    [InlineData("import_batch")]
    [InlineData("purchased_good")]
    [InlineData("facility_energy")]
    [InlineData("vehicle_usage")]
    [InlineData("waste")]
    [InlineData("business_travel_flight")]
    [InlineData("business_travel_ground")]
    [InlineData("attachment")]
    [InlineData("audit_log")]
    public async Task Required_table_exists(string table)
    {
        var exists = await ScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='public' AND table_name=$1)",
            table);
        Assert.True(exists, $"Expected public.{table} to exist.");
    }

    [Fact]
    public async Task V2_columns_exist()
    {
        foreach (var (table, column) in new[]
        {
            ("sold_product", "measurement_quality"), ("sold_product", "comment"),
            ("mobigo_material_line", "measurement_quality"), ("mobigo_material_line", "comment"),
            ("purchased_service", "measurement_quality"), ("purchased_service", "comment")
        })
        {
            var exists = await ScalarAsync<bool>("""
                SELECT EXISTS(SELECT 1 FROM information_schema.columns
                WHERE table_schema='public' AND table_name=$1 AND column_name=$2)
                """, table, column);
            Assert.True(exists, $"Expected {table}.{column}.");
        }
    }
}

[Collection("db")]
public sealed class MigrationUpgradeTests(PostgresFixture fixture) : DbTestBase(fixture)
{

    [Fact]
    public async Task V1_to_V2_upgrade_adds_manual_entry_support()
    {
        var cs = await Fixture.CreateDatabaseAsync();
        await PostgresFixture.ApplyMigrationsAsync(cs, toVersion: 1);

        await using (var connection = new NpgsqlConnection(cs))
        {
            await connection.OpenAsync();
            await using var check = new NpgsqlCommand("""
                SELECT count(*) FROM information_schema.columns
                WHERE table_schema='public' AND table_name='sold_product'
                  AND column_name='measurement_quality'
                """, connection);
            Assert.Equal(0L, (long)(await check.ExecuteScalarAsync())!);
        }

        await PostgresFixture.ApplyMigrationsAsync(cs, fromVersion: 2);

        await using (var connection = new NpgsqlConnection(cs))
        {
            await connection.OpenAsync();
            await using var check = new NpgsqlCommand("""
                SELECT is_nullable FROM information_schema.columns
                WHERE table_schema='public' AND table_name='service_spend_report'
                  AND column_name='import_batch_id'
                """, connection);
            Assert.Equal("YES", await check.ExecuteScalarAsync());
        }
    }

    [Fact]
    public async Task V2_to_V3_upgrade_preserves_role_permissions()
    {
        var cs = await Fixture.CreateDatabaseAsync();
        await PostgresFixture.ApplyMigrationsAsync(cs, toVersion: 2);

        var permissions = new (string Old, Permission New)[]
        {
            ("ReadScope31", Permission.ReadPurchasedGoodsAndServices),
            ("WriteScope31", Permission.WritePurchasedGoodsAndServices),
            ("ReadScope311", Permission.ReadSoldProductUsage),
            ("WriteScope311", Permission.WriteSoldProductUsage),
            ("ReadScope312", Permission.ReadSoldProductEndOfLife),
            ("WriteScope312", Permission.WriteSoldProductEndOfLife)
        };

        var editor = await ScalarOnAsync<Guid>(cs,
            "INSERT INTO role(name) VALUES('Editor') RETURNING id");
        var reader = await ScalarOnAsync<Guid>(cs,
            "INSERT INTO role(name) VALUES('Reader') RETURNING id");
        var user = await ScalarOnAsync<Guid>(cs,
            "INSERT INTO app_user(first_name,last_name) VALUES('Test','User') RETURNING id");

        foreach (var (oldPermission, _) in permissions)
            await ExecOnAsync(cs, "INSERT INTO role_permission(role_id,permission) VALUES($1,$2)",
                editor, oldPermission);

        await ExecOnAsync(cs, "INSERT INTO role_permission(role_id,permission) VALUES($1,$2),($3,$4)",
            editor, nameof(Permission.ManageUsers), reader, "ReadScope311");
        await ExecOnAsync(cs, "INSERT INTO user_role(user_id,role_id) VALUES($1,$2)", user, reader);

        await PostgresFixture.ApplyMigrationsAsync(cs, fromVersion: 3, toVersion: 3);

        var editorPermissions = await ScalarOnAsync<string[]>(cs,
            "SELECT ARRAY(SELECT permission FROM role_permission WHERE role_id=$1)", editor);
        Assert.Equal(permissions.Select(p => p.New.ToString()).Append(nameof(Permission.ManageUsers)).Order(),
            editorPermissions.Order());

        var readerPermissions = await ScalarOnAsync<string[]>(cs,
            "SELECT ARRAY(SELECT permission FROM role_permission WHERE role_id=$1)", reader);
        Assert.Equal(new[] { nameof(Permission.ReadSoldProductUsage) }, readerPermissions);
        Assert.Equal(1L, await ScalarOnAsync<long>(cs,
            "SELECT count(*) FROM user_role WHERE user_id=$1 AND role_id=$2", user, reader));

        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(cs).Options);
        var permissionService = new PermissionService(db);
        Assert.True(await permissionService.HasPermissionAsync(user, Permission.ReadSoldProductUsage));
        Assert.False(await permissionService.HasPermissionAsync(user, Permission.WriteSoldProductUsage));
    }

    [Fact]
    public async Task V2_to_V3_upgrade_rejects_existing_new_permission_names()
    {
        var cs = await Fixture.CreateDatabaseAsync();
        await PostgresFixture.ApplyMigrationsAsync(cs, toVersion: 2);

        var oldRole = await ScalarOnAsync<Guid>(cs,
            "INSERT INTO role(name) VALUES('Old role') RETURNING id");
        var newRole = await ScalarOnAsync<Guid>(cs,
            "INSERT INTO role(name) VALUES('New role') RETURNING id");
        await ExecOnAsync(cs, "INSERT INTO role_permission(role_id,permission) VALUES($1,$2),($3,$4)",
            oldRole, "ReadScope31", newRole, nameof(Permission.ReadPurchasedGoodsAndServices));

        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            PostgresFixture.ApplyMigrationsAsync(cs, fromVersion: 3, toVersion: 3));
        Assert.Equal("The new scope permission names already exist.", error.MessageText);

        Assert.Equal("ReadScope31", await ScalarOnAsync<string>(cs,
            "SELECT permission FROM role_permission WHERE role_id=$1", oldRole));
        Assert.Equal(nameof(Permission.ReadPurchasedGoodsAndServices), await ScalarOnAsync<string>(cs,
            "SELECT permission FROM role_permission WHERE role_id=$1", newRole));
    }
}
