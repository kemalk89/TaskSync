namespace TaskSync.Infrastructure.Entities;

public class WorkspaceEntity : AuditedEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}