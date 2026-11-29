using System.Net;

namespace TaskSync.Tests.IntegrationTests.User;

public class GetUserListTest : BaseIntegrationTest
{
    private const string Endpoint = "/api/user";

    public GetUserListTest(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetCurrentUser_ShouldReturn401_WhenNoAuthProvided()
    {
        await AssertEndpointsReturnUnauthorized([
            (Endpoint, HttpMethod.Get, null)
        ]);
    }

    [Fact]
    public async Task GetCurrentUser_ShouldBeOk_WhenAuthenticated()
    {
        SetAuthenticatedUser();

        var response = await _client.GetAsync(Endpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
