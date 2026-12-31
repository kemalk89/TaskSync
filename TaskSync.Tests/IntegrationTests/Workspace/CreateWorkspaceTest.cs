using System.Net;
using System.Net.Http.Json;

using TaskSync.Domain.Shared;
using TaskSync.Domain.Workspace;
using TaskSync.Domain.Workspace.CreateWorkspace;

namespace TaskSync.Tests.IntegrationTests.Workspace;

public class CreateWorkspaceTest : BaseIntegrationTest
{
    public CreateWorkspaceTest(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }
    
    [Fact]
    public async Task ShouldReturn_Unauthorized_WhenNoAuthProvided()
    {
        await AssertEndpointsReturnUnauthorized([
            ("/api/v1/workspace", HttpMethod.Post, null)
        ]);
    }
    
    [Fact]
    public async Task ShouldReturn_BadRequest_OnInvalidParams()
    {
        SetAuthenticatedUser();
        
        var response = await _client.PostAsJsonAsync(
            "/api/v1/workspace", new CreateWorkspaceCommand { Name = string.Empty });
        
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    
    [Fact]
    public async Task SuccessCase()
    {
        SetAuthenticatedUser();
        
        var cmd = new CreateWorkspaceCommand { Name = "Integration Test Workspace" };
        var responseCreate = await _client.PostAsJsonAsync("/api/v1/workspace", cmd);
        
        Assert.Equal(HttpStatusCode.Created, responseCreate.StatusCode);
        
        var responseGet = await _client.GetAsync("/api/v1/workspace");
        Assert.Equal(HttpStatusCode.OK, responseGet.StatusCode);

        var list = await responseGet.Content.ReadFromJsonAsync<Result<IList<WorkspaceModel>>>();
        Assert.NotNull(list?.Value);
        Assert.Single(list.Value);
    }
}