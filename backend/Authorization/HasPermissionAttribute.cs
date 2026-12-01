using Microsoft.AspNetCore.Authorization;

namespace SeconSbtiBackend.Authorization;

/// <summary>
/// The user needs at least one of the given permissions.
/// Several [HasPermission] on the same endpoint must all be met.
/// </summary>
public class HasPermissionAttribute(Permission permission, params Permission[] alternatives)
    : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public Permission Permission { get; } = permission;

    public IReadOnlyList<Permission> Permissions { get; } = [permission, .. alternatives];

    public IEnumerable<IAuthorizationRequirement> GetRequirements()
    {
        yield return this;
    }
}
