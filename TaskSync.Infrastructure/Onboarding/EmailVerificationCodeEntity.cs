namespace TaskSync.Infrastructure.Onboarding;

public class EmailVerificationCodeEntity
{
    public Guid Id { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public int FailedAttempts { get; set; }
    public bool IsUsed { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}