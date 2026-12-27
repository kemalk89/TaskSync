using System.Net;
using System.Net.Http.Json;

using TaskSync.Controllers.Onboarding;

namespace TaskSync.Tests.IntegrationTests.Auth;

public class RegisterUserCommand
{
    public async Task RegisterAsync(HttpClient client, string email, string password)
    {
        // Start onboarding to receive an email verification code
        var responseStartOnboarding = await client.PostAsJsonAsync("/api/v1/onboarding", new
        {
            Email = email
        });
        
        Assert.Equal(HttpStatusCode.NoContent, responseStartOnboarding.StatusCode);

        // Grab the email verification code
        var responseCode = await client.GetFromJsonAsync<EmailVerificationCodeResponse>("/api/v1/onboarding/verification-code");
        
        // Verify the code
        var responseVerifyCode = await client.PostAsJsonAsync("/api/v1/onboarding/code-verification", new
        {
            Email = email, responseCode?.Code
        });
        
        Assert.Equal(HttpStatusCode.NoContent, responseVerifyCode.StatusCode);
        
        // Interim check: Login should fail at this moment because registration not completed yet
        var responseLogin = await client.PostAsJsonAsync("/login", new
        {
            Email = email, Password = password
        });
        Assert.Equal(HttpStatusCode.Unauthorized, responseLogin.StatusCode);
        
        // Now complete registration
        var response = await client.PostAsJsonAsync("/api/v1/register", new
        {
            Email = email, Password = password, VerificationCode = responseCode?.Code
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}