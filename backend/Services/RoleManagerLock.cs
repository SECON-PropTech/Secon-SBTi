using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SeconSbtiBackend.Data;

namespace SeconSbtiBackend.Services;

internal static class RoleManagerLock
{
    public static async Task<IDbContextTransaction?> AcquireAsync(ApplicationDbContext dbContext)
    {
        if (!dbContext.Database.IsNpgsql())
        return null;

        var transaction = await dbContext.Database.BeginTransactionAsync();
        try
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(17482, 1)");
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}