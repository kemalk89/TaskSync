using FluentValidation;

using TaskSync.Domain.Shared;
using TaskSync.Domain.User;

namespace TaskSync.Domain.Workspace.CreateWorkspace;

public class CreateWorkspaceCommandHandler : ICommandHandler
{
    private readonly IValidator<CreateWorkspaceCommand> _commandValidator;
    private readonly IWorkspaceRepository _repository;
    private readonly ICurrentUserService _currentUserService;
    
    public CreateWorkspaceCommandHandler(
        IValidator<CreateWorkspaceCommand> commandValidator, IWorkspaceRepository repository, ICurrentUserService currentUserService)
    {
        _commandValidator = commandValidator;
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<WorkspaceModel>> HandleAsync(CreateWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var result = await _commandValidator.ValidateAsync(command, cancellationToken);
        if (!result.IsValid)
        {
            return Result<WorkspaceModel>.Fail(ResultCodes.ResultCodeValidationFailed, result);
        }

        var currentUser = await _currentUserService.GetCurrentUserAsync();
        if (currentUser.Value == null)
        {
            return Result<WorkspaceModel>.Fail(ResultCodes.ResultCodeNoCurrentUser);
        }
        
        var workspace = await _repository.CreateWorkspaceAsync(command, cancellationToken);
        // The user creating the workspace is the Admin in this workspace as well
        var writeResult = await _repository.AddWorkspaceMembershipAsync(
            workspace.Id, currentUser.Value.Id, WorkspaceRole.Admin, cancellationToken);
        if (writeResult.Success)
        {
            return Result<WorkspaceModel>.Ok(workspace);
        }

        return Result<WorkspaceModel>.Fail(writeResult.Error);
    }
}

public class CreateWorkspaceCommand
{
    public string Name { get; set; } = string.Empty;
}

public class CreateWorkspaceCommandValidator : AbstractValidator<CreateWorkspaceCommand>
{
    public CreateWorkspaceCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
    }
}