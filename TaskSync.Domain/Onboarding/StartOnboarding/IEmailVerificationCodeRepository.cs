namespace TaskSync.Domain.Onboarding.StartOnboarding;

public interface IEmailVerificationCodeRepository
{
    Task<string> GenerateCodeAsync(string email, CancellationToken cancellationToken);
    
    /// <summary>
    /// Returns all email verification codes for a specific email address.
    /// The list will be sorted by date in ascending order (earliest first). Example:
    /// <code>
    /// [0] = 2026-12-07
    /// [1] = 2026-12-08
    /// [2] = 2026-12-09
    /// </code>
    ///
    /// This method will normalize the passed email.
    /// </summary>
    Task<IList<EmailVerificationCode>> FindVerificationCodesAsync(string email, CancellationToken cancellationToken);

    Task<int> DeleteVerificationCodesAsync(string email, CancellationToken cancellationToken);
    
    /// <summary>
    /// Increase the counter of failed attempts for an email verification code.
    /// </summary>
    /// <param name="id">The id of the email verification code</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Returns 1 if the counter is updated.</returns>
    Task<int> IncreaseFailedAttemptAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Marks an email verification code as verified.
    /// </summary>
    /// <param name="id">The id of the email verification code</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Returns 1 if the code was marked as verified, 0 if it was not found or already verified.</returns>
    Task<int> VerifyCode(int id, CancellationToken cancellationToken);
    
    /// <summary>
    /// Will hash passed email verification code.
    /// <code>
    /// // Example:
    /// // Caller pass 344867
    /// // The hash is  
    /// </code>
    /// </summary>
    /// <param name="code"></param>
    /// <returns></returns>
    string HashCode(string code);
}