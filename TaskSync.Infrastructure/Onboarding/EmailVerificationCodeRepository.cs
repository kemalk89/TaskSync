using System.Security.Cryptography;
using System.Text;

using TaskSync.Domain.Onboarding.StartOnboarding;

namespace TaskSync.Infrastructure.Onboarding;

public class EmailVerificationCodeRepository : IEmailVerificationCodeRepository
{
    private readonly DatabaseContext _dbContext;

    public EmailVerificationCodeRepository(DatabaseContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string> GenerateCodeAsync(string email, CancellationToken cancellationToken)
    {
        int code = RandomNumberGenerator.GetInt32(0, 1_000_000);
        var verificationCode = code.ToString("D6");

        // hash code
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var hashCode = HashCode(normalizedEmail, verificationCode);
        
        // persist
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var entity = new EmailVerificationCodeEntity
        {
            CodeHash = hashCode, 
            CreatedAtUtc = now, 
            ExpiresAtUtc = now.AddMinutes(5)
        };
        await _dbContext.EmailVerificationCodes.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        
        return verificationCode;
    }
    
    private string HashCode(string email, string code)
    {
        byte[] data = Encoding.UTF8.GetBytes($"{email}:{code}");
        byte[] hashBytes = SHA256.HashData(data);
        return Convert.ToHexString(hashBytes);
    }
}