using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.Onboarding;
using TaskSync.Domain.Onboarding.StartOnboarding;
using TaskSync.Domain.Shared;

namespace TaskSync.Controllers.Onboarding;

[AllowAnonymous]
[ApiController]
[Route("/api/v1/onboarding")]
public class StartOnboardingController : ControllerBase
{
    private readonly StartOnboardingCommandHandler _commandHandler;

    public StartOnboardingController(StartOnboardingCommandHandler commandHandler)
    {
        _commandHandler = commandHandler;
    }

    [HttpPost]
    public async Task<ActionResult> Start([FromBody] StartOnboardingCommand command, CancellationToken cancellationToken)
    {
        var result = await _commandHandler.HandleAsync(command, cancellationToken);
        if (result.Success)
        {
            return NoContent();
        }
        
        return result.Error switch
        {
            ResultCodes.ResultCodeValidationFailed => BadRequest(result),
            OnboardingConstants.ResultCodeUserAlreadyExists => BadRequest(result),
            OnboardingConstants.ResultCodeTooManyCodesRequested => BadRequest(result),
            _ => Problem("Unexpected problem")
        };
    }
}