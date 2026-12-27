using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.Workspace.CreateWorkspace;

namespace TaskSync.Controllers.Onboarding;

[Authorize]
[ApiController]
[Route("/api/v1/workspace")]
public class CreateWorkspaceController : ControllerBase
{
    private readonly CreateWorkspaceCommandHandler _commandHandler;

    public CreateWorkspaceController(CreateWorkspaceCommandHandler commandHandler)
    {
        _commandHandler = commandHandler;
    }

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] CreateWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var result = await _commandHandler.HandleAsync(command, cancellationToken);
        if (result.Success)
        {
            return Created("", result);
        }

        return Problem("Unexpected problem");
    }
}