using Microsoft.EntityFrameworkCore;

using TaskSync.Domain.Shared;
using TaskSync.Domain.Workspace;
using TaskSync.Domain.Workspace.CreateWorkspace;
using TaskSync.Domain.Workspace.DeleteWorkspace;
using TaskSync.Infrastructure.Entities;

namespace TaskSync.Infrastructure.Repositories;

public class WorkspaceRepository : IWorkspaceRepository
{
    private readonly DatabaseContext _dbContext;

    public WorkspaceRepository(DatabaseContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task<WorkspaceModel> CreateWorkspaceAsync(CreateWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var entity = new WorkspaceEntity { Name = command.Name };
        await _dbContext.Workspaces.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new WorkspaceModel { Id = entity.Id, Name = entity.Name };
    }

    public async Task<Result<bool>> AddWorkspaceMembershipAsync(int workspaceId, string userId, WorkspaceRole role,
        CancellationToken cancellationToken)
    {
        var workspaceExists = await _dbContext.Workspaces
            .AnyAsync(i => i.Id == workspaceId, cancellationToken);
        if (!workspaceExists)
        {
            return Result<bool>.Fail(ResultCodes.ResultCodeResourceNotFound);
        }
        
        var alreadyMember = await _dbContext.WorkspaceMemberships
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);
        if (alreadyMember)
        {
            return Result<bool>.Fail(ResultCodes.ResultCodeDuplicate);
        } 
        
        var membership = new WorkspaceMembershipEntity
        {
            WorkspaceId = workspaceId, UserId = userId, WorkspaceRole = role
        };
        await _dbContext.WorkspaceMemberships.AddAsync(membership, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result<bool>.Ok(true);
    }

    public async Task<IList<WorkspaceModel>> GetUserWorkspacesAsync(string userId, CancellationToken cancellationToken)
    {
        return await _dbContext.WorkspaceMemberships
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.Workspace.Name)
            .Select(m => new WorkspaceModel
            {
                Id = m.Workspace.Id,
                Name = m.Workspace.Name
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkspaceModel?> GetWorkspaceByIdAsync(int workspaceId, CancellationToken cancellationToken)
    {
        var workspace = await _dbContext.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == workspaceId)
            .Select(w => new WorkspaceModel
            {
                Id = w.Id,
                Name = w.Name,
                CreatedBy = w.CreatedBy
            })
            .SingleOrDefaultAsync(cancellationToken);

        return workspace;
    }

    public async Task<int> DeleteWorkspaceAsync(DeleteWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var deletedCount = await _dbContext.Workspaces
            .Where(w => w.Id == command.Id)
            .ExecuteDeleteAsync(cancellationToken);
        return deletedCount;
    }
}