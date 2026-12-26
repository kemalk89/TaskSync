using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using TaskSync.Controllers.Onboarding;
using TaskSync.Domain.Onboarding.StartOnboarding;
using TaskSync.Infrastructure;
using TaskSync.Infrastructure.Entities;

namespace TaskSync.Tests.IntegrationTests.Auth;

/// <summary>
/// Integration tests for the "POST /register" identity endpoint (mapped via <c>MapIdentityApi</c>).
/// </summary>
public class RegisterTest : BaseIntegrationTest
{
    private const string StrongPassword = "Str0ng-P4ssw0rd!42";

    public RegisterTest(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    /// <summary>
    /// The /register endpoint provided by ASP.NET Core Identity has been replaced by a custom one.
    /// </summary>
    [Fact]
    public async Task RegisterEndpointProvidedByIdentity_ShouldBeDisabled()
    {
        var email = UniqueEmail();

        var response = await _client.PostAsJsonAsync("/register", new { Email = email, Password = StrongPassword });
        
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Register_ShouldCreateNewUser()
    {
        var email = UniqueEmail();
        
        // Start onboarding to receive an email verification code
        var responseStartOnboarding = await _client.PostAsJsonAsync("/api/v1/onboarding", new
        {
            Email = email
        });
        
        Assert.Equal(HttpStatusCode.NoContent, responseStartOnboarding.StatusCode);

        // Grab the email verification code
        var responseCode = await _client.GetFromJsonAsync<EmailVerificationCodeResponse>("/api/v1/onboarding/verification-code");
        
        // Verify the code
        var responseVerifyCode = await _client.PostAsJsonAsync("/api/v1/onboarding/code-verification", new
        {
            Email = email, responseCode?.Code
        });
        
        Assert.Equal(HttpStatusCode.NoContent, responseVerifyCode.StatusCode);
        
        // Interim check: Login should fail at this moment because registration not completed yet
        var responseLogin = await _client.PostAsJsonAsync("/login", new
        {
            Email = email, Password = StrongPassword
        });
        Assert.Equal(HttpStatusCode.Unauthorized, responseLogin.StatusCode);
        
        // Now complete registration
        var response = await _client.PostAsJsonAsync("/api/v1/register", new
        {
            Email = email, Password = StrongPassword, VerificationCode = responseCode?.Code
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var user = await FindUserByEmailAsync(email);
        Assert.NotNull(user);
        Assert.Equal(email, user.Email);
        // the identity API uses the email address as username
        Assert.Equal(email, user.UserName);
        Assert.False(user.EmailConfirmed);
        // the password must never be stored in plain text
        Assert.False(string.IsNullOrEmpty(user.PasswordHash));
        
        // Now try to login again -> this time it should work
        responseLogin = await _client.PostAsJsonAsync("/login", new
        {
            Email = email, Password = StrongPassword
        });
        Assert.Equal(HttpStatusCode.OK, responseLogin.StatusCode);
    }

    [Fact]
    public async Task Register_ShouldReturnValidationProblem_WhenEmailIsMalformed()
    {
        const string email = "not-an-email-address";

        var response = await _client.PostAsJsonAsync("/api/v1/register", new
        {
            Email = email,
            Password = StrongPassword,
            VerificationCode = "not-used"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("InvalidEmail", await GetValidationErrorCodesAsync(response));
        Assert.Null(await FindUserByEmailAsync(email));
    }

    [Fact]
    public async Task Register_ShouldReturnValidationProblem_WhenPasswordIsTooShort()
    {
        var email = UniqueEmail();

        var response = await _client.PostAsJsonAsync("/api/v1/register", new
        {
            Email = email,
            Password = "123",
            VerificationCode = "not-used"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("PasswordTooShort", await GetValidationErrorCodesAsync(response));

        // a rejected registration must not persist any user
        Assert.Null(await FindUserByEmailAsync(email));
    }

    [Fact]
    public async Task Register_ShouldReturnValidationProblem_WhenEmailIsAlreadyRegistered()
    {
        var email = UniqueEmail();
        var firstVerificationCode = await CreateVerifiedEmailVerificationCodeAsync(email);

        var firstRegistration = await _client.PostAsJsonAsync("/api/v1/register", new
        {
            Email = email,
            Password = StrongPassword,
            VerificationCode = firstVerificationCode
        });
        Assert.Equal(HttpStatusCode.Created, firstRegistration.StatusCode);

        var secondVerificationCode = await CreateVerifiedEmailVerificationCodeAsync(email);
        var secondRegistration = await _client.PostAsJsonAsync("/api/v1/register", new
        {
            Email = email,
            Password = StrongPassword,
            VerificationCode = secondVerificationCode
        });

        Assert.Equal(HttpStatusCode.BadRequest, secondRegistration.StatusCode);
        Assert.Contains("DuplicateEmail", await GetValidationErrorCodesAsync(secondRegistration));

        // the user must not have been registered a second time
        Assert.Equal(1, await CountUsersByEmailAsync(email));
    }

    //////////////////////////////////////////////////////////////////////////////////////////////////////////////
    // Helpers
    //////////////////////////////////////////////////////////////////////////////////////////////////////////////

    private static string UniqueEmail()
    {
        return $"register.test+{Guid.NewGuid():N}@tasksync.test";
    }

    private static async Task<string[]> GetValidationErrorCodesAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            return [.. document.RootElement.EnumerateArray().Select(error => error.GetProperty("code").GetString()!)];
        }

        return [.. document.RootElement.GetProperty("errors").EnumerateObject().Select(property => property.Name)];
    }

    private async Task<string> CreateVerifiedEmailVerificationCodeAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEmailVerificationCodeRepository>();
        var code = await repository.GenerateCodeAsync(email, CancellationToken.None);
        var lastCode = (await repository.FindVerificationCodesAsync(email, CancellationToken.None)).Last();

        Assert.Equal(1, await repository.VerifyCode(lastCode.Id, CancellationToken.None));
        return code;
    }

    private async Task<UserEntity?> FindUserByEmailAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

        return await dbContext.Users.SingleOrDefaultAsync(u => u.Email!.ToLower() == email.ToLower());
    }

    private async Task<int> CountUsersByEmailAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

        return await dbContext.Users.CountAsync(u => u.Email!.ToLower() == email.ToLower());
    }
}
