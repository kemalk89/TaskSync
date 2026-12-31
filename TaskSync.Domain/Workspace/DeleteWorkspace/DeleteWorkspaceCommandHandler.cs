using FluentValidation;

using Microsoft.Extensions.Logging;

using TaskSync.Domain.Shared;
using TaskSync.Domain.User;

namespace TaskSync.Domain.Workspace.DeleteWorkspace;

public class DeleteWorkspaceCommandHandler : ICommandHandler
{
    private readonly IValidator<DeleteWorkspaceCommand> _commandValidator;
    private readonly IWorkspaceRepository _repository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<DeleteWorkspaceCommandHandler> _logger;

    public DeleteWorkspaceCommandHandler(
        IValidator<DeleteWorkspaceCommand> commandValidator, 
        IWorkspaceRepository repository, 
        ICurrentUserService currentUserService, 
        ILogger<DeleteWorkspaceCommandHandler> logger)
    {
        _commandValidator = commandValidator;
        _repository = repository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(DeleteWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var result = await _commandValidator.ValidateAsync(command, cancellationToken);
        if (!result.IsValid)
        {
            return Result<bool>.Fail(ResultCodes.ResultCodeValidationFailed, result);
        }

        var workspace = await _repository.GetWorkspaceByIdAsync(command.Id, cancellationToken);
        if (workspace == null)
        {
            return Result<bool>.Fail(ResultCodes.ResultCodeResourceNotFound); 
        }
        
        var currentUser = await _currentUserService.GetCurrentUserWithRolesAsync();
        var isCurrentUserOwner = workspace.CreatedBy == currentUser.Value?.Id;
        if (isCurrentUserOwner)
        {
            _logger.LogInformation("User {userId} is deleting workspace {workspaceId} ({workspaceName}) as workspace owner", 
                currentUser.Value!.Id, workspace.Id, workspace.Name);

            await _repository.DeleteWorkspaceAsync(command, cancellationToken);
            
            return Result<bool>.Ok(true); 
        }

        var isCurrentUserSystemAdmin = currentUser.Value?.Roles?.Any(x => x == Constants.Roles.RoleAdmin) ?? false;
        if (isCurrentUserSystemAdmin)
        {
            _logger.LogInformation("User {userId} is deleting workspace {workspaceId} ({workspaceName}) as system admin", 
                currentUser.Value!.Id, workspace.Id, workspace.Name);
            
            await _repository.DeleteWorkspaceAsync(command, cancellationToken);
            
            return Result<bool>.Ok(true); 
        }
        
        return Result<bool>.Fail(ResultCodes.ResultCodeNoPermissions); 
        
    }
}

public class DeleteWorkspaceCommand
{
    public int Id { get; set; }
}

public class DeleteWorkspaceCommandValidator : AbstractValidator<DeleteWorkspaceCommand>
{
    public DeleteWorkspaceCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}