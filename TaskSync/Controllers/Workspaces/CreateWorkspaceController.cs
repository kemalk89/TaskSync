using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.Shared;
using TaskSync.Domain.Workspace.CreateWorkspace;

namespace TaskSync.Controllers.Workspaces;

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
        
        return result switch
        {
            { Success: false, Error: ResultCodes.ResultCodeValidationFailed } => BadRequest(result),
            { Success: true } => Created("", result),
            _ => Problem("Unexpected problem")
        };
    }
}