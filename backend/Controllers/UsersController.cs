using Microsoft.AspNetCore.Mvc;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using SeconSbtiBackend.Validation;

namespace SeconSbtiBackend.Controllers;

/// <summary>
/// Users are created by admins (ManageUsers). Role assignment is done by role managers (ManageRoles).
/// </summary>
[ApiController]
[Route("api/users")]
public class UsersController(IRoleService roleService, IUserService userService) : ControllerBase
{
    private const string EmailTakenMessage = "Det finns redan en användare med den e-postadressen.";
    private const string LastUserManagerMessage = "Minst en användare som kan logga in måste kunna hantera användare.";

    [HttpGet]
    [HasAnyPermission(Permission.ManageUsers, Permission.ManageRoles)]
    public async Task<List<UserWithRolesResponse>> GetAll() => await roleService.GetUsersAsync();

    [HttpPost]
    [HasPermission(Permission.ManageUsers)]
    [ProducesResponseType(typeof(UserDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDTO>> Create(CreateUserRequest request)
    {
        var user = await userService.CreateAsync(request);

        if (user is null)
            return Conflict(new { message = EmailTakenMessage });

        return StatusCode(StatusCodes.Status201Created, user);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permission.ManageUsers)]
    public async Task<IActionResult> Update(Guid id, UpdateUserRequest request)
    {
        var outcome = await userService.UpdateAsync(id, request);

        return outcome switch
        {
            UserOutcome.Ok => NoContent(),
            UserOutcome.NotFound => NotFound(),
            UserOutcome.EmailTaken => Conflict(new { message = EmailTakenMessage }),
            _ => throw new InvalidOperationException($"Unexpected outcome: {outcome}")
        };
    }

    /// <summary>
    /// Sets or replaces the user's password, which also activates the user.
    /// </summary>
    [HttpPut("{id:guid}/password")]
    [HasPermission(Permission.ManageUsers)]
    public async Task<IActionResult> SetPassword(Guid id, SetPasswordRequest request)
    {
        var outcome = await userService.SetPasswordAsync(id, request);

        return outcome switch
        {
            UserOutcome.Ok => NoContent(),
            UserOutcome.NotFound => NotFound(),
            _ => throw new InvalidOperationException($"Unexpected outcome: {outcome}")
        };
    }

    /// <summary>
    /// Removes the user's password. The user can no longer log in and is logged out right away.
    /// </summary>
    [HttpDelete("{id:guid}/password")]
    [HasPermission(Permission.ManageUsers)]
    public async Task<IActionResult> RemovePassword(Guid id)
    {
        var outcome = await userService.RemovePasswordAsync(id);

        return outcome switch
        {
            UserOutcome.Ok => NoContent(),
            UserOutcome.NotFound => NotFound(),
            UserOutcome.LastUserManager => Conflict(new { message = LastUserManagerMessage }),
            _ => throw new InvalidOperationException($"Unexpected outcome: {outcome}")
        };
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permission.ManageUsers)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var outcome = await userService.DeleteAsync(id);

        return outcome switch
        {
            UserOutcome.Ok => NoContent(),
            UserOutcome.NotFound => NotFound(),
            UserOutcome.HasData => Conflict(new
            {
                message = "Användaren är kopplad till sparade uppgifter, till exempel importer, och kan inte tas bort. " +
                          "Ta bort lösenordet i stället så kan användaren inte logga in."
            }),
            UserOutcome.LastUserManager => Conflict(new { message = LastUserManagerMessage }),
            _ => throw new InvalidOperationException($"Unexpected outcome: {outcome}")
        };
    }

    [HttpPut("{id:guid}/roles")]
    [HasPermission(Permission.ManageRoles)]
    public async Task<IActionResult> SetRoles(Guid id, UserRolesRequest request)
    {
        var outcome = await roleService.SetUserRolesAsync(id, request);

        return outcome switch
        {
            RoleOutcome.Ok => NoContent(),
            RoleOutcome.NotFound => NotFound(),
            RoleOutcome.UnknownRole => this.FieldValidationProblem("roleIds", "En eller flera roller finns inte."),
            RoleOutcome.LastRoleManager => Conflict(new { message = "Minst en användare måste kunna hantera roller." }),
            _ => throw new InvalidOperationException($"Unexpected outcome: {outcome}")
        };
    }
}
