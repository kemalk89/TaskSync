using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TaskSync.Domain.Onboarding.StartOnboarding;

namespace TaskSync.Infrastructure.Onboarding;

public class EmailVerificationCodeEntity
{
    public int Id { get; set; }
    public string NormalizedEmail { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    public int FailedAttempts { get; set; }
    public bool IsVerified { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public EmailVerificationCode ToDomainModel()
    {
        return new EmailVerificationCode
        {
            Id = Id,
            CodeHash  = CodeHash,
            FailedAttempts = FailedAttempts,
            IsVerified = IsVerified,
            ExpiresAtUtc = ExpiresAtUtc
        };
    }
}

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
            .HasMaxLength(Constants.MaxLengthEmail)
            .IsRequired();
    }
}