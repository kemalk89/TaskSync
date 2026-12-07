using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.Onboarding.StartOnboarding;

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
        await _commandHandler.HandleAsync(command, cancellationToken);

        return NoContent();
    }
}