using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Services;
using tests.IntegrationTests.PostgresTests.Infrastructure;

namespace tests.IntegrationTests.PostgresTests;


[Collection("db")]
public sealed class RoleManagerConcurrencyTests(PostgresFixture fixture) : DbTestBase(fixture)
{
    [Fact]
    public async Task Concurrently_removing_role_access_keeps_one_active_role_manager()
    {
        var roleId = await InsertRoleAsync();
        var firstUserId = await InsertActiveUserAsync(roleId);
        var secondUserId = await InsertActiveUserAsync(roleId);

        var results = await Task.WhenAll(
            RemoveRoleAccessAsync(firstUserId),
            RemoveRoleAccessAsync(secondUserId));

        Assert.Contains(RoleOutcome.Ok, results);
        Assert.Contains(RoleOutcome.LastRoleManager, results);


        var activeRoleManagers = await ScalarAsync<long>("""
            SELECT count(DISTINCT app_user.id)
            FROM app_user
            JOIN user_role ON user_role.user_id = app_user.id
            JOIN role_permission ON role_permission.role_id = user_role.role_id
            WHERE app_user.password_hash IS NOT NULL
              AND role_permission.permission = 'ManageRoles'
            """);

        Assert.Equal(1, activeRoleManagers);
    }

    private async Task<Guid> InsertActiveUserAsync(Guid roleId)
    {
        var userId = await InsertUserAsync();
        await ExecAsync("UPDATE app_user SET password_hash = 'test-hash' WHERE id = $1", userId);
        await ExecAsync(
            "INSERT INTO user_role(user_id, role_id) VALUES($1, $2)",
            userId,
            roleId);

        if (await ScalarAsync<long>(
                "SELECT count(*) FROM role_permission WHERE role_id = $1 AND permission = 'ManageRoles'",
                roleId) == 0)
        {
            await ExecAsync(
                "INSERT INTO role_permission(role_id, permission) VALUES($1, 'ManageRoles')",
                roleId);
        }
        return userId;
    }

    private async Task<RoleOutcome> RemoveRoleAccessAsync(Guid userId)
    {
        await using var context = CreateContext();
        var service = new RoleService(context);

        return await service.SetUserRolesAsync(userId, new UserRolesRequest
        {
            RoleIds = []
        });
    }
}
