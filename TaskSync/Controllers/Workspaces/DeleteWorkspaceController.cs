using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.Shared;
using TaskSync.Domain.Workspace.DeleteWorkspace;

namespace TaskSync.Controllers.Workspaces;

[Authorize]
[ApiController]
[Route("/api/v1/workspace")]
public class DeleteWorkspaceController : ControllerBase
{
    private readonly DeleteWorkspaceCommandHandler _commandHandler;

    public DeleteWorkspaceController(DeleteWorkspaceCommandHandler commandHandler)
    {
        _commandHandler = commandHandler;
    }
    
    [HttpDelete]
    [Route("{id:int}")]
    public async Task<ActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var cmd = new DeleteWorkspaceCommand { Id = id };
        var result = await _commandHandler.HandleAsync(cmd, cancellationToken);
        
        return result switch
        {
            { Success: false, Error: ResultCodes.ResultCodeResourceNotFound } => NotFound(result),
            { Success: false, Error: ResultCodes.ResultCodeValidationFailed } => BadRequest(result),
            { Success: false, Error: ResultCodes.ResultCodeNoPermissions } => Unauthorized(result),
            { Success: true } => NoContent(),
            _ => Problem("Unexpected problem")

        };
    }
}