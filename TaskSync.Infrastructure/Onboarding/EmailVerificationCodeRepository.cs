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

    public async Task<string> GenerateCodeAsync(string email, CancellationToken cancellationToken)
    {
        int code = RandomNumberGenerator.GetInt32(0, 1_000_000);
        var verificationCode = code.ToString("D6");

        // hash code
        var normalizedEmail = NormalizeEmail(email);
        var hashCode = HashCode(normalizedEmail, verificationCode);
        
        // persist
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var entity = new EmailVerificationCodeEntity
        {
            CodeHash = hashCode,
            NormalizedEmail = normalizedEmail,
            CreatedAtUtc = now, 
            ExpiresAtUtc = now.AddMinutes(_configuration.GetValue<int>("Email:EmailVerificationCodeTtlInMins"))
        };
        await _dbContext.EmailVerificationCodes.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        
        return verificationCode;
    }

    private string NormalizeEmail(string email)
    {
        return email.Trim().ToUpperInvariant();
    }
    
    private string HashCode(string email, string code)
    {
        byte[] data = Encoding.UTF8.GetBytes($"{email}:{code}");
        byte[] hashBytes = SHA256.HashData(data);
        return Convert.ToHexString(hashBytes);
    }
}