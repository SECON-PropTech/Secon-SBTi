using System.Threading.RateLimiting;

namespace SeconSbtiBackend.Services;

/// <summary>
/// Limits login attempts per email, so one account can't be guessed from many IP addresses.
/// </summary>
public sealed class LoginAccountLimiter(IConfiguration configuration) : IDisposable
{
    private readonly PartitionedRateLimiter<string> limiter =
        PartitionedRateLimiter.Create<string, string>(email =>
            RateLimitPartition.GetFixedWindowLimiter(email, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = configuration.GetValue("RateLimiting:LoginPerAccountPermitLimit", 10),
                Window = TimeSpan.FromMinutes(5)
            }));

    public bool TryAcquire(string email)
    {
        using var lease = limiter.AttemptAcquire(email);
        return lease.IsAcquired;
    }

    public void Dispose() => limiter.Dispose();
}