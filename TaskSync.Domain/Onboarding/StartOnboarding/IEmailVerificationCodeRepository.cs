namespace TaskSync.Domain.Onboarding.StartOnboarding;

public interface IEmailVerificationCodeRepository
{
    Task<string> GenerateCodeAsync(string email, CancellationToken cancellationToken);
}