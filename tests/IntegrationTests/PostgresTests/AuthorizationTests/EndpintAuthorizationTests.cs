using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SeconSbtiBackend.Authorization;
using Xunit;

namespace tests.IntegrationTests.AuthorizationTests;
public class EndpointAuthorizationTests
{
    [Fact]
    public void Every_endpoint_requires_a_permission()
    {
        using var factory = new WebApplicationFactory<Program>();
        string[] exceptions = ["Auth", "PermissionDemo"];

        var unprotected = factory.Services.GetRequiredService<EndpointDataSource>()
            .Endpoints
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is { } action
                && !exceptions.Contains(action.ControllerName))
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null
                || !e.Metadata.Any(m => m is HasPermissionAttribute or HasAnyPermissionAttribute))
            .Select(e => e.DisplayName)
            .ToList();

        Assert.Empty(unprotected);
    }
}