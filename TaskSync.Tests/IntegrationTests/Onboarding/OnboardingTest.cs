using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

using TaskSync.Domain.Onboarding.CodeVerification;
using TaskSync.Domain.Onboarding.StartOnboarding;

namespace TaskSync.Tests.IntegrationTests.Onboarding;

public class OnboardingTest : BaseIntegrationTest
{
    public OnboardingTest(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }
    
    [Fact]
    public async Task EmailCodeVerification_SuccessCase()
    {
        const string email = "any-user@tasksync.test";
        var response = await StartOnboardingProcessAsync(email);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        
        var code = await GetLatestVerificationCodeAsync();
        Assert.NotEmpty(code);

        var responseCodeVerification = await VerifyCodeAsync(email, code);
        Assert.Equal(HttpStatusCode.NoContent, responseCodeVerification.StatusCode);
    }

    [Fact]
    public async Task EmailCodeVerification_Fails_TooManyRequests()
    {
        const string email = "any-user-2@tasksync.test";
        await StartOnboardingProcessAsync(email);
        await StartOnboardingProcessAsync(email);
        await StartOnboardingProcessAsync(email);
        var response = await StartOnboardingProcessAsync(email);
        var result = await response.Content.ReadAsStringAsync();
        
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("TOO_MANY_CODES_REQUESTED", result);
    }
    
    [Fact]
    public async Task EmailCodeVerification_Fails_WhenSubmittingVerifiedCodeAgain()
    {
        const string email = "any-user-10@tasksync.test";
        var response = await StartOnboardingProcessAsync(email);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        
        var code = await GetLatestVerificationCodeAsync();
        Assert.NotEmpty(code);

        var responseCodeVerification = await VerifyCodeAsync(email, code);
        Assert.Equal(HttpStatusCode.NoContent, responseCodeVerification.StatusCode);
        
        // Now submit already verified code again
        var responseCodeVerification2 = await VerifyCodeAsync(email, code);
        Assert.Equal(HttpStatusCode.BadRequest, responseCodeVerification2.StatusCode);
        
        var result = await responseCodeVerification.Content.ReadAsStringAsync();
        Assert.Contains("EMAIL_VERIFICATION_CODE_ALREADY_VERIFIED", result);
    }
    
    [Fact]
    public async Task EmailCodeVerification_Fails_WhenOldCodeIsUsed()
    {
        const string email = "any-user-3@tasksync.test";
        await StartOnboardingProcessAsync(email);
        
        var oldCode = await GetLatestVerificationCodeAsync();
        Assert.NotEmpty(oldCode);

        // Trigger new onboarding so new code generated
        await StartOnboardingProcessAsync(email);

        // Now code verification with old code        
        var responseCodeVerification = await VerifyCodeAsync(email, oldCode);
        Assert.Equal(HttpStatusCode.BadRequest, responseCodeVerification.StatusCode);
        
        var result = await responseCodeVerification.Content.ReadAsStringAsync();
        Assert.Contains("EMAIL_VERIFICATION_CODE_INVALID", result);
    }
    
    [Fact]
    public async Task EmailCodeVerification_Fails_WhenCodeVerificationCalledTooOftenUsingWrongCode()
    {
        const string email = "any-user-4@tasksync.test";
        await StartOnboardingProcessAsync(email);

        await VerifyCodeAsync(email, "00000");
        await VerifyCodeAsync(email, "00000");
        var responseBefore = await VerifyCodeAsync(email, "00000");
        var resultBefore = await responseBefore.Content.ReadAsStringAsync();
        Assert.Contains("EMAIL_VERIFICATION_CODE_INVALID", resultBefore);

        var responseAfter = await VerifyCodeAsync(email, "00000");
        var resultAfter = await responseAfter.Content.ReadAsStringAsync();
        Assert.Contains("TOO_MANY_FAILED_CODE_VERIFICATIONS", resultAfter);
    }

    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    // Helpers
    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    
    private async Task<HttpResponseMessage> StartOnboardingProcessAsync(string email)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/onboarding", 
            new StartOnboardingCommand
            {
                Email = email
            });
        return response;
    }
    
    private async Task<HttpResponseMessage> VerifyCodeAsync(string email, string code)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/onboarding/code-verification", 
            new CodeVerificationCommand
            {
                Email = email,
                Code = code
            });
        return response;
    }

    private async Task<string> GetLatestVerificationCodeAsync()
    {
        // in tests, we don't have access to email -> reading the verification code hash from database
        var emailsDirectory = AppContext.BaseDirectory + "../emails";
        var latestFile = new DirectoryInfo(emailsDirectory)
                             .EnumerateFiles("*", SearchOption.TopDirectoryOnly)
                             .OrderByDescending(f => f.LastWriteTimeUtc)
                             .FirstOrDefault()
                         ?? throw new FileNotFoundException("No files found in the solution root directory.");

        string content = await File.ReadAllTextAsync(latestFile.FullName);
        
       return ExtractVerificationCode(content);
    }
    
    private string ExtractVerificationCode(string htmlBody)
    {
        var match = Regex.Match(
            htmlBody,
            @"<code\b[^>]*>\s*(?<code>[^<]+?)\s*</code>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        if (!match.Success)
        {
            throw new InvalidOperationException("Verification code element not found.");
        }

        return WebUtility.HtmlDecode(match.Groups["code"].Value).Trim();
    }
}