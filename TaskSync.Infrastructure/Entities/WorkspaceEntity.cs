using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskSync.Infrastructure.Entities;

public class WorkspaceEntity : AuditedEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class WorkspaceEntityConfiguration : IEntityTypeConfiguration<WorkspaceEntity>
{
    public void Configure(EntityTypeBuilder<WorkspaceEntity> builder)
    {
        builder
            .Property(i => i.Name)
            .IsRequired();
        
        builder
            .Property(i => i.Name)
            .HasMaxLength(Constants.MaxLengthName);
    }
}