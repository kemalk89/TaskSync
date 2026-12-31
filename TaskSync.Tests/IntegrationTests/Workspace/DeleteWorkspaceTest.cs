using System.Net;
using System.Net.Http.Json;

using TaskSync.Domain.Shared;
using TaskSync.Domain.Workspace;
using TaskSync.Domain.Workspace.CreateWorkspace;

namespace TaskSync.Tests.IntegrationTests.Workspace;

public class DeleteWorkspaceTest : BaseIntegrationTest
{
    public DeleteWorkspaceTest(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ShouldReturn_Unauthorized_WhenNoAuthProvided()
    {
        await AssertEndpointsReturnUnauthorized([
            ("/api/v1/workspace/100", HttpMethod.Delete, null)
        ]);
    }
    
    [Fact]
    public async Task ShouldReturn_BadRequest_OnInvalidParams()
    {
        SetAuthenticatedUser();
        
        var response = await _client.DeleteAsync("/api/v1/workspace/0");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var response2 = await _client.DeleteAsync("/api/v1/workspace/-1");
        Assert.Equal(HttpStatusCode.BadRequest, response2.StatusCode);
    }
    
    [Fact]
    public async Task ShouldReturn_NotFound_WhenWorkspaceNotExists()
    {
        SetAuthenticatedUser();
        
        var response = await _client.DeleteAsync("/api/v1/workspace/10000");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
    
    [Fact]
    public async Task SuccessCase()
    {
        SetAuthenticatedUser();
       
        // first create a workspace
        var cmd = new CreateWorkspaceCommand { Name = "Integration Test " + nameof(DeleteWorkspaceTest) };
        var responseCreate = await _client.PostAsJsonAsync("/api/v1/workspace", cmd);
        Assert.Equal(HttpStatusCode.Created, responseCreate.StatusCode);
        
        // Read the workspace id
        var workspaceResult = await responseCreate.Content.ReadFromJsonAsync<Result<WorkspaceModel>>();
        Assert.NotNull(workspaceResult?.Value);
        
        var workspaceId = workspaceResult.Value.Id;
        
        // now delete it
        var response = await _client.DeleteAsync("/api/v1/workspace/" + workspaceId);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        
        // read current users workspaces to confirm it is really deleted 
        var responseGet = await _client.GetAsync("/api/v1/workspace");
        Assert.Equal(HttpStatusCode.OK, responseGet.StatusCode);
        
        var list = await responseGet.Content.ReadFromJsonAsync<Result<IList<WorkspaceModel>>>();
        Assert.NotNull(list?.Value);
        Assert.Empty(list.Value);
    }
}