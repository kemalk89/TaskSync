using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Infrastructure.Email;

namespace TaskSync.Controllers.Onboarding;

/// <summary>
/// This endpoint is only for development environment.
/// </summary>
[AllowAnonymous]
[ApiController]
[Route("/api/v1/onboarding/verification-code")]
[ApiExplorerSettings(IgnoreApi = true)]
public class DevEmailVerificationCodeController : ControllerBase
{
    private readonly IHostEnvironment _environment;

    public DevEmailVerificationCodeController(IHostEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// Available only in Development: Gets the latest email verification code for a user.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<EmailVerificationCodeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmailVerificationCodeResponse>> Get()
    {
        if (_environment.IsDevelopment())
        {
            var dummyEmailSender = new DummyEmailSender();
            var code = await dummyEmailSender.GetLatestVerificationCodeAsync();
            return string.IsNullOrWhiteSpace(code)
                ? NotFound()
                : Ok(new EmailVerificationCodeResponse(code));
        }

        return NotFound();
    }
}

public sealed record EmailVerificationCodeResponse(string Code);