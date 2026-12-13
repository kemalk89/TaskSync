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
    [HttpPost]
    [ProducesResponseType<EmailVerificationCodeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmailVerificationCodeResponse>> Get([FromBody] EmailVerificationCodeRequest request)
    {
        if (_environment.IsDevelopment())
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest();
            }

            var dummyEmailSender = new DummyEmailSender();
            var code = await dummyEmailSender.GetLatestVerificationCodeAsync();
            return string.IsNullOrWhiteSpace(code)
                ? NotFound()
                : Ok(new EmailVerificationCodeResponse(code));
        }

        return NotFound();
    }
}

public sealed record EmailVerificationCodeRequest(string? Email);

public sealed record EmailVerificationCodeResponse(string Code);