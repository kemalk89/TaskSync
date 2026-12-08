namespace TaskSync.Domain.Onboarding.StartOnboarding;

public interface IEmailVerificationCodeRepository
{
    Task<string> GenerateCodeAsync(string email, CancellationToken cancellationToken);
    
    /// <summary>
    /// Deletes all email verification codes and returns the number of records deleted.
    /// The list will be sorted by date in ascending order (earliest first). Example:
    /// <code>
    /// [0] = 2026-12-07
    /// [1] = 2026-12-08
    /// [2] = 2026-12-09
    /// </code>
    /// </summary>
    Task<IList<EmailVerificationCode>> FindVerificationCodesAsync(string email, CancellationToken cancellationToken);
}