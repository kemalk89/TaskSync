using TaskSync.Domain.Shared;
using TaskSync.Domain.User;

namespace TaskSync.Domain.Workspace.GetWorkspaces;

public class GetWorkspacesCommandHandler : ICommandHandler
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IWorkspaceRepository _workspaceRepository;

    public GetWorkspacesCommandHandler(ICurrentUserService currentUserService, IWorkspaceRepository workspaceRepository)
    {
        _currentUserService = currentUserService;
        _workspaceRepository = workspaceRepository;
    }

    public async Task<Result<IList<WorkspaceModel>>> HandleAsync(CancellationToken cancellationToken)
    {
        var currentUser = await _currentUserService.GetCurrentUserAsync();
        if (currentUser.Value == null)
        {
            return Result<IList<WorkspaceModel>>.Fail(ResultCodes.ResultCodeNoCurrentUser);
        }

        var list = await _workspaceRepository.GetUserWorkspacesAsync(currentUser.Value.Id, cancellationToken);
        return Result<IList<WorkspaceModel>>.Ok(list);
    }
    
}