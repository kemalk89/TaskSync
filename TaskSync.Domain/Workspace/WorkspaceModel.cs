namespace TaskSync.Domain.Workspace;

public class WorkspaceModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
}