using System.Net.Http.Json;

using Microsoft.AspNetCore.Identity;

using TaskSync.Controllers.Response;

namespace TaskSync.Tests.IntegrationTests.User;

public class GetCurrentUserTest : BaseIntegrationTest
{
    private const string CurrentUserEndpoint = "/api/v1/users/current-user";

    public GetCurrentUserTest(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturn401_WhenNoAuthProvided()
    {
        await AssertEndpointsReturnUnauthorized([
            (CurrentUserEndpoint, HttpMethod.Get, null)
        ]);
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturnCurrentUser_WhenAuthenticated()
    {
        await SeedAsync(new IdentityUserRole<string> { RoleId = Constants.RoleIdAdmin, UserId = "6" });
        SetAuthenticatedUser();

        var result = await _client.GetFromJsonAsync<UserResponse>(CurrentUserEndpoint);

        Assert.NotNull(result);
        Assert.Equal("6", result.Id);
        Assert.Equal("IntegrationTests.User1@tasksync.test", result.Email);
        Assert.Equal("Test User1", result.Username);
        Assert.Equal("admin", Assert.Single(result.Roles ?? []));
    }

}