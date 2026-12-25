using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NSubstitute;
using SeconSbtiBackend.Authorization;
using SeconSbtiBackend.Controllers;
using SeconSbtiBackend.DTOs;
using SeconSbtiBackend.Interfaces;
using Xunit;
using System.Reflection;
using System.Security.Claims;

namespace tests.ControllersTests;

public class UsersControllerTests
{
    private const string LastRoleManagerMessage = "Minst en användare måste kunna hantera roller.";
    private const string EmailTakenMessage = "Det finns redan en användare med den e-postadressen.";
    private const string LastUserManagerMessage = "Minst en användare som kan logga in måste kunna hantera användare.";

    private readonly IRoleService _roleService = Substitute.For<IRoleService>();
    private readonly IUserService _userService = Substitute.For<IUserService>();
    private readonly IPermissionService _permissionService = Substitute.For<IPermissionService>();
    private readonly UsersController _controller;

    public UsersControllerTests()
    {
        _controller = new UsersController(_roleService, _userService, _permissionService)
        {
            //A simple stand-in to control both error message and field name "roleIds"
            ProblemDetailsFactory = CreateProblemDetailsFactory()
        };
    }

    private static ProblemDetailsFactory CreateProblemDetailsFactory()
    {
        var factory = Substitute.For<ProblemDetailsFactory>();
        factory
            .CreateValidationProblemDetails(
                Arg.Any<HttpContext>(),
                Arg.Any<ModelStateDictionary>(),
                Arg.Any<int?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>())
            .Returns(call => new ValidationProblemDetails(call.ArgAt<ModelStateDictionary>(1))
            {
                Status = call.ArgAt<int?>(2) ?? StatusCodes.Status400BadRequest,
                Title = call.ArgAt<string?>(3)
            });

        return factory;
    }

    private static UserRolesRequest CreateRequest() => new() { RoleIds = [Guid.NewGuid(), Guid.NewGuid()] };
    private static CreateUserRequest CreateUserRequest() => new()
    {
        FirstName = "Anna",
        LastName = "Testsson",
        Email = "anna@secon.se",
        Password = "password111"
    };

    private static UpdateUserRequest CreateUpdateRequest() => new()
    {
        FirstName = "Anna",
        LastName = "Testsson",
        Email = "anna@secon.se"
    };

    private static SetPasswordRequest CreatePasswordRequest() => new() { Password = "password111" };
    private static MethodInfo Method(string name) => typeof(UsersController).GetMethod(name)!;

    /**********************GetAll Users*************************/
    [Fact]
    public async Task GetAll_ReturnsUsersFromService()
    {
        var users = new List<UserWithRolesResponse>
        {
            new(Guid.NewGuid(), "Anna", "Testsson", "anna@secon.com", true, [Guid.NewGuid()]),
            new(Guid.NewGuid(), "Ben", "Testsson", null, false, [])
        };

        _roleService.GetUsersAsync().Returns(users);
        var result = await _controller.GetAll();
        result.Should().BeSameAs(users);
    }

    [Fact]
    public async Task GetAll_WhenNoUsers_ReturnsEmptyList()
    {
        _roleService.GetUsersAsync().Returns(new List<UserWithRolesResponse>());
        var result = await _controller.GetAll();
        result.Should().BeEmpty();
    }

    /*************************Create****************************/
    [Fact]
    public async Task Create_WhenSuccessful_Returns201WithUser()
    {
        var request = CreateUserRequest();
        var user = new UserDTO { Id = Guid.NewGuid(), FirstName = "Anna", LastName = "Testsson", Email = "anna@secon.se" };
        _userService.CreateAsync(request).Returns(user);

        var result = await _controller.Create(request);

        var objectResult = result.Result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status201Created);
        objectResult.Value.Should().BeSameAs(user);
    }

    [Fact]
    public async Task Create_PassesRequestToService()
    {
        var request = CreateUserRequest();
        _userService.CreateAsync(request).Returns(new UserDTO());
        await _controller.Create(request);
        await _userService.Received(1).CreateAsync(request);
    }

    [Fact]
    public async Task Create_WhenEmailIsTaken_ReturnsConflictWithMessage()
    {
        var request = CreateUserRequest();
        _userService.CreateAsync(request).Returns(Task.FromResult<UserDTO?>(null));
        var result = await _controller.Create(request);
        var conflict = result.Result.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new { message = EmailTakenMessage });
    }

    /*************************Update****************************/
    [Fact]
    public async Task Update_WhenOk_ReturnsNoContent()
    {
        var id = Guid.NewGuid();
        var request = CreateUpdateRequest();
        _userService.UpdateAsync(id, request).Returns(UserOutcome.Ok);

        var result = await _controller.Update(id, request);
        result.Should().BeOfType<NoContentResult>();
        await _userService.Received(1).UpdateAsync(id, request);
    }

    [Fact]
    public async Task Update_WhenNotFound_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        var request = CreateUpdateRequest();
        _userService.UpdateAsync(id, request).Returns(UserOutcome.NotFound);

        var result = await _controller.Update(id, request);
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Update_WhenEmailTaken_ReturnsConflictWithMessage()
    {
        var id = Guid.NewGuid();
        var request = CreateUpdateRequest();
        _userService.UpdateAsync(id, request).Returns(UserOutcome.EmailTaken);

        var result = await _controller.Update(id, request);
        var conflict = result.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new { message = EmailTakenMessage });
    }

    [Theory]
    [InlineData(UserOutcome.HasData)]
    [InlineData(UserOutcome.LastUserManager)]
    public async Task Update_WhenOutcomeIsUnexpected_Throws(UserOutcome outcome)
    {
        var id = Guid.NewGuid();
        var request = CreateUpdateRequest();
        _userService.UpdateAsync(id, request).Returns(outcome);
        var act = () => _controller.Update(id, request);
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage($"*{outcome}*");
    }

    [Fact]
    public async Task ManageUsersWithoutManageRoles_CannotManageUserWithManageRoles()
    {
        var actorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, actorId.ToString())], "test"))
            }
        };

        _permissionService.HasPermissionAsync(targetId, Permission.ManageRoles).Returns(Task.FromResult(true));
        _permissionService.HasPermissionAsync(actorId, Permission.ManageRoles).Returns(Task.FromResult(false));

        var updateRequest = CreateUpdateRequest();
        var passwordRequest = CreatePasswordRequest();

        (await _controller.Update(targetId, updateRequest)).Should().BeOfType<ForbidResult>();
        (await _controller.SetPassword(targetId, passwordRequest)).Should().BeOfType<ForbidResult>();
        (await _controller.RemovePassword(targetId)).Should().BeOfType<ForbidResult>();
        (await _controller.Delete(targetId)).Should().BeOfType<ForbidResult>();
        await _userService.DidNotReceive().UpdateAsync(targetId, updateRequest);
        await _userService.DidNotReceive().SetPasswordAsync(targetId, passwordRequest);
        await _userService.DidNotReceive().RemovePasswordAsync(targetId);
        await _userService.DidNotReceive().DeleteAsync(targetId);
    }

    /*************************SetPassword****************************/
    [Fact]
    public async Task SetPassword_WhenOk_ReturnsNoContent()
    {
        var id = Guid.NewGuid();
        var request = CreatePasswordRequest();
        _userService.SetPasswordAsync(id, request).Returns(UserOutcome.Ok);

        var result = await _controller.SetPassword(id, request);
        result.Should().BeOfType<NoContentResult>();
        await _userService.Received(1).SetPasswordAsync(id, request);
    }

    [Fact]
    public async Task SetPassword_WhenNotFound_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        var request = CreatePasswordRequest();
        _userService.SetPasswordAsync(id, request).Returns(UserOutcome.NotFound);
        var result = await _controller.SetPassword(id, request);
        result.Should().BeOfType<NotFoundResult>();
    }

    [Theory]
    [InlineData(UserOutcome.EmailTaken)]
    [InlineData(UserOutcome.HasData)]
    [InlineData(UserOutcome.LastUserManager)]
    public async Task SetPassword_WhenOutcomeIsUnexpected_Throws(UserOutcome outcome)
    {
        var id = Guid.NewGuid();
        var request = CreatePasswordRequest();
        _userService.SetPasswordAsync(id, request).Returns(outcome);
        var act = () => _controller.SetPassword(id, request);
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage($"*{outcome}*");
    }

    /*************************RemovePassword****************************/
    [Fact]
    public async Task RemovePassword_WhenOk_ReturnsNoContent()
    {
        var id = Guid.NewGuid();
        _userService.RemovePasswordAsync(id).Returns(UserOutcome.Ok);
        var result = await _controller.RemovePassword(id);
        result.Should().BeOfType<NoContentResult>();
        await _userService.Received(1).RemovePasswordAsync(id);
    }

    [Fact]
    public async Task RemovePassword_WhenNotFound_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        _userService.RemovePasswordAsync(id).Returns(UserOutcome.NotFound);
        var result = await _controller.RemovePassword(id);
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task RemovePassword_WhenLastUserManager_ReturnsConflictWithMessage()
    {
        var id = Guid.NewGuid();
        _userService.RemovePasswordAsync(id).Returns(UserOutcome.LastUserManager);
        var result = await _controller.RemovePassword(id);
        var conflict = result.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new { message = LastUserManagerMessage });
    }

    [Theory]
    [InlineData(UserOutcome.EmailTaken)]
    [InlineData(UserOutcome.HasData)]
    public async Task RemovePassword_WhenOutcomeIsUnexpected_Throws(UserOutcome outcome)
    {
        var id = Guid.NewGuid();
        _userService.RemovePasswordAsync(id).Returns(outcome);
        var act = () => _controller.RemovePassword(id);
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage($"*{outcome}*");
    }

    /*************************Delete****************************/
    [Fact]
    public async Task Delete_WhenOk_ReturnsNoContent()
    {
        var id = Guid.NewGuid();
        _userService.DeleteAsync(id).Returns(UserOutcome.Ok);
        var result = await _controller.Delete(id);
        result.Should().BeOfType<NoContentResult>();
        await _userService.Received(1).DeleteAsync(id);
    }

    [Fact]
    public async Task Delete_WhenNotFound_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        _userService.DeleteAsync(id).Returns(UserOutcome.NotFound);
        var result = await _controller.Delete(id);
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Delete_WhenUserHasData_ReturnsConflictSuggestingPasswordRemoval()
    {
        var id = Guid.NewGuid();
        _userService.DeleteAsync(id).Returns(UserOutcome.HasData);

        var result = await _controller.Delete(id);

        var conflict = result.Should().BeOfType<ConflictObjectResult>().Subject;
        var message = conflict.Value!.GetType().GetProperty("message")!.GetValue(conflict.Value) as string;
        message.Should().Contain("kan inte tas bort");
        message.Should().Contain("Ta bort lösenordet");
    }

    [Fact]
    public async Task Delete_WhenLastUserManager_ReturnsConflictWithMessage()
    {
        var id = Guid.NewGuid();
        _userService.DeleteAsync(id).Returns(UserOutcome.LastUserManager);
        var result = await _controller.Delete(id);
        var conflict = result.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new { message = LastUserManagerMessage });
    }

    [Fact]
    public async Task Delete_WhenOutcomeIsUnexpected_Throws()
    {
        var id = Guid.NewGuid();
        _userService.DeleteAsync(id).Returns(UserOutcome.EmailTaken);
        var act = () => _controller.Delete(id);
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*EmailTaken*");
    }

    /*************************SetRoles****************************/
    [Fact]
    public async Task SetRoles_WhenOk_ReturnsNoContent()
    {
        var id = Guid.NewGuid();
        var request = CreateRequest();
        _roleService.SetUserRolesAsync(id, request).Returns(RoleOutcome.Ok);
        var result = await _controller.SetRoles(id, request);
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task SetRoles_PassesIdAndRequestToService()
    {
        var id = Guid.NewGuid();
        var request = CreateRequest();
        _roleService.SetUserRolesAsync(id, request).Returns(RoleOutcome.Ok);
        await _controller.SetRoles(id, request);
        await _roleService.Received(1).SetUserRolesAsync(id, request);
    }

    [Fact]
    public async Task SetRoles_WhenUserNotFound_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        var request = CreateRequest();
        _roleService.SetUserRolesAsync(id, request).Returns(RoleOutcome.NotFound);
        var result = await _controller.SetRoles(id, request);
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task SetRoles_WhenRoleIsUnknown_ReturnsValidationProblemOnRoleIds()
    {
        var id = Guid.NewGuid();
        var request = CreateRequest();
        _roleService.SetUserRolesAsync(id, request).Returns(RoleOutcome.UnknownRole);
        var result = await _controller.SetRoles(id, request);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var problem = badRequest.Value.Should().BeOfType<ValidationProblemDetails>().Subject;
        problem.Title.Should().Be("En eller flera uppgifter behöver rättas.");
        problem.Errors.Should().ContainKey("roleIds");
        problem.Errors["roleIds"].Should().Contain("En eller flera roller finns inte.");
    }

    [Fact]
    public async Task SetRoles_WhenLastRoleManager_ReturnsConflictWithMessage()
    {
        var id = Guid.NewGuid();
        var request = CreateRequest();
        _roleService.SetUserRolesAsync(id, request).Returns(RoleOutcome.LastRoleManager);
        var result = await _controller.SetRoles(id, request);
        var conflict = result.Should().BeOfType<ConflictObjectResult>().Subject;
        conflict.Value.Should().BeEquivalentTo(new { message = LastRoleManagerMessage });
    }

    [Fact]
    public async Task SetRoles_WhenOutcomeIsUnexpected_Throws()
    {
        var id = Guid.NewGuid();
        var request = CreateRequest();
        _roleService.SetUserRolesAsync(id, request).Returns(RoleOutcome.NameTaken);
        var act = () => _controller.SetRoles(id, request);
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*NameTaken*");
    }

    /**************************Routing and permissions**************************/
    [Fact]
    public void Controller_IsApiControllerWithExpectedRoute()
    {
        var type = typeof(UsersController);
        type.Should().BeDecoratedWith<ApiControllerAttribute>();
        type.Should().BeDecoratedWith<RouteAttribute>(attribute => attribute.Template == "api/users");
    }

    [Fact]
    public void GetAll_IsHttpGetAndRequiresManageUsersOrManageRoles()
    {
        var method = Method(nameof(UsersController.GetAll));

        method.Should().BeDecoratedWith<HttpGetAttribute>();
        method.Should().BeDecoratedWith<HasAnyPermissionAttribute>(attribute =>
            attribute.Permissions.Count == 2
            && attribute.Permissions.Contains(Permission.ManageUsers)
            && attribute.Permissions.Contains(Permission.ManageRoles));
    }

    [Theory]
    [InlineData(nameof(UsersController.Create))]
    [InlineData(nameof(UsersController.Update))]
    [InlineData(nameof(UsersController.SetPassword))]
    [InlineData(nameof(UsersController.RemovePassword))]
    [InlineData(nameof(UsersController.Delete))]
    public void UserManagementEndpoints_RequireManageUsersPermission(string methodName)
    {
        Method(methodName).Should().BeDecoratedWith<HasPermissionAttribute>(
            attribute => attribute.Permission == Permission.ManageUsers);
    }

    [Fact]
    public void SetRoles_RequiresManageRolesPermission()
    {
        Method(nameof(UsersController.SetRoles)).Should().BeDecoratedWith<HasPermissionAttribute>(
            attribute => attribute.Permission == Permission.ManageRoles);
    }

    [Fact]
    public void Create_IsHttpPostWithoutTemplate()
    {
        Method(nameof(UsersController.Create)).Should().BeDecoratedWith<HttpPostAttribute>(
            attribute => attribute.Template == null);
    }

    [Theory]
    [InlineData(nameof(UsersController.Update), "{id:guid}")]
    [InlineData(nameof(UsersController.SetPassword), "{id:guid}/password")]
    [InlineData(nameof(UsersController.SetRoles), "{id:guid}/roles")]
    public void PutEndpoints_HaveExpectedRoutes(string methodName, string template)
    {
        Method(methodName).Should().BeDecoratedWith<HttpPutAttribute>(
            attribute => attribute.Template == template);
    }

    [Theory]
    [InlineData(nameof(UsersController.RemovePassword), "{id:guid}/password")]
    [InlineData(nameof(UsersController.Delete), "{id:guid}")]
    public void DeleteEndpoints_HaveExpectedRoutes(string methodName, string template)
    {
        Method(methodName).Should().BeDecoratedWith<HttpDeleteAttribute>(
            attribute => attribute.Template == template);
    }
}