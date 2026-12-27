namespace TaskSync.Domain.Onboarding.StartOnboarding;

public class EmailVerificationCode
{
    public int Id { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public int FailedAttempts { get; set; }
    public bool IsVerified { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }

    public bool HasExpired(DateTimeOffset now)
    {
        return now >= ExpiresAtUtc;
    }
}