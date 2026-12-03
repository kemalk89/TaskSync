using System.Net;
using System.Net.Http.Json;
using System.Text;

using Microsoft.AspNetCore.Identity;

using TaskSync.Controllers.Admin;
using TaskSync.Infrastructure.Entities;

namespace TaskSync.Tests.IntegrationTests.Admin.UserRoles;

public class AssignUserRolesTest : BaseIntegrationTest
{
    public AssignUserRolesTest(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task AssignUserRole_ShouldFail_WhenUnauthorized()
    {
        await AssertEndpointsReturnUnauthorized([
            ("/api/v1/admin/users/123/roles", HttpMethod.Post, new UserRoleRequest())
        ]);
    }

    [Fact]
    public async Task AssignUserRole_ShouldFail_WhenNotAdmin()
    {
        SetAuthenticatedUser();

        var response = await _client.PostAsJsonAsync("/api/v1/admin/users/123/roles", new UserRoleRequest());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AssignUserRole_ShouldFail()
    {
        const string externalUserId = "idp|123";
        const string userEmail = "admin-01@tasksync.test";

        var adminUser = new UserEntity { ExternalUserId = externalUserId, Email = userEmail };

        await SeedAsync(adminUser);
        await SeedAsync(new IdentityUserRole<string> { RoleId = Constants.RoleIdAdmin, UserId = adminUser.Id });

        SetAuthenticatedUser(null, externalUserId, userEmail);

        // Case: No roles provided
        {
            var response = await _client.PostAsJsonAsync("/api/v1/admin/users/123/roles", new UserRoleRequest());
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var responseText = await response.Content.ReadAsStringAsync();
            Assert.Equal("No roles provided", responseText);
        }

        // Case: Roles are null
        {
            const string jsonBody = "{\"roles\": null}";
            using var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            var response = await _client.PostAsync("/api/v1/admin/users/123/roles", content);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var responseText = await response.Content.ReadAsStringAsync();
            Assert.Contains("The Roles field is required", responseText);
        }

        // Case: User does not exist
        {
            var response = await _client.PostAsJsonAsync("/api/v1/admin/users/123/roles", new UserRoleRequest
            {
                Roles = ["admin"]
            });
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            var responseText = await response.Content.ReadAsStringAsync();
            Assert.Equal("User does not exist", responseText);
        }

        // Case: Role admin123 does not exist
        {
            var response = await _client.PostAsJsonAsync(
                "/api/v1/admin/users/" + adminUser.Id + "/roles",
                new UserRoleRequest
                {
                    Roles = ["admin123"]
                });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var responseText = await response.Content.ReadAsStringAsync();
            Assert.Equal("Role admin123 does not exist", responseText);
        }
    }

    [Fact]
    public async Task AssignUserRole_ShouldOk()
    {
        const string externalUserId = "idp|1234";
        const string userEmail = "admin-02@tasksync.test";

        var adminUser = new UserEntity { ExternalUserId = externalUserId, Email = userEmail };

        await SeedAsync(adminUser);
        await SeedAsync(new IdentityUserRole<string> { RoleId = Constants.RoleIdAdmin, UserId = adminUser.Id });

        SetAuthenticatedUser(null, externalUserId, userEmail);

        // Case 1: Default case
        {
            var response = await _client.PostAsJsonAsync(
                "/api/v1/admin/users/" + adminUser.Id + "/roles",
                new UserRoleRequest
                {
                    Roles = ["admin"]
                });

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        // Case 2: Assign same role again
        {
            var response = await _client.PostAsJsonAsync(
                "/api/v1/admin/users/" + adminUser.Id + "/roles",
                new UserRoleRequest
                {
                    Roles = ["admin"]
                });

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        // Case 3: Upper/lower case shouldn't matter
        {
            var response = await _client.PostAsJsonAsync(
                "/api/v1/admin/users/" + adminUser.Id + "/roles",
                new UserRoleRequest
                {
                    Roles = ["Admin"]
                });

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        // Case 4: Surrounding whitespaces should not matter
        {
            var response = await _client.PostAsJsonAsync(
                "/api/v1/admin/users/" + adminUser.Id + "/roles",
                new UserRoleRequest
                {
                    Roles = ["  Admin "]
                });

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        // Case 5: Duplications are ignored
        {
            var response = await _client.PostAsJsonAsync(
                "/api/v1/admin/users/" + adminUser.Id + "/roles",
                new UserRoleRequest
                {
                    Roles = ["admin", "admin"]
                });

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
    }
}
