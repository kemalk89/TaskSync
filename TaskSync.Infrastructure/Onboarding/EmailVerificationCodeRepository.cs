using System.Security.Cryptography;
using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

using TaskSync.Domain.Onboarding.StartOnboarding;

namespace TaskSync.Infrastructure.Onboarding;

public class EmailVerificationCodeRepository : IEmailVerificationCodeRepository
{
    private readonly DatabaseContext _dbContext;
    private readonly IConfiguration _configuration;

    public EmailVerificationCodeRepository(DatabaseContext dbContext, IConfiguration configuration)
    {
        _dbContext = dbContext;
        _configuration = configuration;
    }

    public async Task<IList<EmailVerificationCode>> FindVerificationCodesAsync(string email, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return [];
        }
        
        var normalizedEmail = NormalizeEmail(email);
        var codes = await _dbContext.EmailVerificationCodes
            .Where(i => i.NormalizedEmail == normalizedEmail)
            .OrderBy(i => i.ExpiresAtUtc)
            .ToListAsync(cancellationToken);

        var mapped = codes.Select(code => code.ToDomainModel()).ToList();
        return mapped;
    }

    public async Task<int> DeleteVerificationCodesAsync(string email, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return 0;
        } 
        
        return await _dbContext.EmailVerificationCodes
            .Where(i => i.NormalizedEmail == NormalizeEmail(email))
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<string> GenerateCodeAsync(string email, CancellationToken cancellationToken)
    {
        int code = RandomNumberGenerator.GetInt32(0, 1_000_000);
        var verificationCode = code.ToString("D6");

        // hash code
        var hashCode = HashCode(verificationCode);
        
        // persist
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var entity = new EmailVerificationCodeEntity
        {
            CodeHash = hashCode,
            NormalizedEmail = NormalizeEmail(email),
            CreatedAtUtc = now, 
            ExpiresAtUtc = now.AddMinutes(_configuration.GetValue<int>("Email:EmailVerificationCodeTtlInMins"))
        };
        await _dbContext.EmailVerificationCodes.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        
        return verificationCode;
    }
    
    public string HashCode(string code)
    {
        byte[] data = Encoding.UTF8.GetBytes(code);
        byte[] hashBytes = SHA256.HashData(data);
        return Convert.ToHexString(hashBytes);
    }

    public async Task<int> IncreaseFailedAttemptAsync(int id, CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.EmailVerificationCodes
            .Where(i => i.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                code => code.FailedAttempts,
                code => code.FailedAttempts + 1
            ), cancellationToken);

        return updatedRows;
    }

    public async Task<int> VerifyCode(int id, CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.EmailVerificationCodes
            .Where(i => i.Id == id && !i.IsVerified)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                code => code.IsVerified,
                true
            ), cancellationToken);

        return updatedRows;
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToUpperInvariant();
    }
}