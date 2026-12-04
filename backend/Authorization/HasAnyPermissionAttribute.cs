using Microsoft.AspNetCore.Authorization;

namespace SeconSbtiBackend.Authorization;

/// <summary>
/// Lets the user through if they have at least one of the permissions.
/// Several [HasPermission] on the same endpoint require all of them instead.
/// </summary>
public class HasAnyPermissionAttribute(params Permission[] permissions)
    : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public IReadOnlyList<Permission> Permissions { get; } = permissions;

    public IEnumerable<IAuthorizationRequirement> GetRequirements()
    {
        yield return this;
    }
}
