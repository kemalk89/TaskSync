using TaskSync.Domain.Shared;
using TaskSync.Domain.Workspace.CreateWorkspace;
using TaskSync.Domain.Workspace.DeleteWorkspace;

namespace TaskSync.Domain.Workspace;

public interface IWorkspaceRepository
{
    Task<WorkspaceModel> CreateWorkspaceAsync(CreateWorkspaceCommand command, CancellationToken cancellationToken);
    Task<Result<bool>> AddWorkspaceMembershipAsync(int workspaceId, string userId, WorkspaceRole role, CancellationToken cancellationToken);
    Task<IList<WorkspaceModel>> GetUserWorkspacesAsync(string userId, CancellationToken cancellationToken);
    Task<WorkspaceModel?> GetWorkspaceByIdAsync(int workspaceId, CancellationToken cancellationToken);
    Task<int> DeleteWorkspaceAsync(DeleteWorkspaceCommand command, CancellationToken cancellationToken);
}