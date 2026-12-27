using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TaskSync.Domain.Workspace;

namespace TaskSync.Infrastructure.Entities;


public class WorkspaceMembershipEntity
{
    public string UserId { get; set; } = string.Empty;
    public int WorkspaceId { get; set; }
    public WorkspaceRole WorkspaceRole { get; set; }
    
    public UserEntity User { get; set; } = null!;
    public WorkspaceEntity Workspace { get; set; } = null!;
}

public class WorkspaceMembershipEntityConfiguration : IEntityTypeConfiguration<WorkspaceMembershipEntity>
{
    public void Configure(EntityTypeBuilder<WorkspaceMembershipEntity> builder)
    {
        // set primary key
        builder.HasKey(i => new { i.UserId, i.WorkspaceId });
        
        builder
            .Property(i => i.WorkspaceRole)
            .HasConversion<string>()
            .IsRequired();
        
        builder
            .Property(i => i.UserId)
            .IsRequired();
        
        builder
            .Property(i => i.WorkspaceId)
            .IsRequired();
        
        // setup navigation
        builder.HasOne(i => i.User)
            .WithMany()
            .HasForeignKey(i => i.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Workspace)
            .WithMany()
            .HasForeignKey(i => i.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

