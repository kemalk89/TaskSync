using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.Onboarding;
using TaskSync.Domain.Onboarding.CodeVerification;
using TaskSync.Domain.Shared;

namespace TaskSync.Controllers.Onboarding;

[Tags("Onboarding")]
[AllowAnonymous]
[ApiController]
[Route("/api/v1/onboarding/code-verification")]
public class VerifyCodeController : ControllerBase
{
    private readonly CodeVerificationCommandHandler _commandHandler;

    public VerifyCodeController(CodeVerificationCommandHandler commandHandler)
    {
        _commandHandler = commandHandler;
    }

    /// <summary>
    /// Verifies email verification code
    /// </summary>
    [HttpPost]
    public async Task<ActionResult> Start([FromBody] CodeVerificationCommand command, CancellationToken cancellationToken)
    {
        var result = await _commandHandler.HandleAsync(command, cancellationToken);
        if (result.Success)
        {
            return NoContent();
        }
        
        return result.Error switch
        {
            ResultCodes.ResultCodeValidationFailed => BadRequest(result),
            OnboardingConstants.ResultCodeNoCodesFound => BadRequest(result),
            OnboardingConstants.ResultCodeInvalidCode => BadRequest(result),
            OnboardingConstants.ResultCodeTooManyFailedCodeVerifications => BadRequest(result),
            OnboardingConstants.ResultCodeEmailVerificationCodeAlreadyVerified => BadRequest(result),
            _ => Problem("Unexpected problem")
        };
    } 
}