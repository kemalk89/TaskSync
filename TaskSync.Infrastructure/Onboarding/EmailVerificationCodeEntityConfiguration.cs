using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskSync.Infrastructure.Onboarding;

public class EmailVerificationCodeEntityConfiguration : IEntityTypeConfiguration<EmailVerificationCodeEntity>
{
    public void Configure(EntityTypeBuilder<EmailVerificationCodeEntity> builder)
    {
        // Property CodeHash
        builder
            .Property(i => i.CodeHash)
            .IsRequired();

        builder
            .HasIndex(i => i.CodeHash)
            .IsUnique();
        
        // Property NormalizedEmail
        builder
            .Property(i => i.NormalizedEmail)
            .IsRequired();
    }
}