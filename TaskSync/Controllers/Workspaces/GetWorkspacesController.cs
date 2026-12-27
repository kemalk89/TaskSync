using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.Workspace.GetWorkspaces;

namespace TaskSync.Controllers.Workspaces;

[Authorize]
[ApiController]
[Route("/api/v1/workspace")]
public class GetWorkspacesController : ControllerBase
{
    private readonly GetWorkspacesCommandHandler _commandHandler;

    public GetWorkspacesController(GetWorkspacesCommandHandler commandHandler)
    {
        _commandHandler = commandHandler;
    }

    [HttpGet]
    public async Task<ActionResult> Get(CancellationToken cancellationToken)
    {
        var list = await _commandHandler.HandleAsync(cancellationToken);
        return Ok(list);
    }
}