using FluentValidation;

using Microsoft.Extensions.Configuration;

using TaskSync.Domain.Onboarding.StartOnboarding;
using TaskSync.Domain.Shared;

namespace TaskSync.Domain.Onboarding.CodeVerification;

public class CodeVerificationCommandHandler : ICommandHandler
{
    private readonly IValidator<CodeVerificationCommand> _validator;
    private readonly IEmailVerificationCodeRepository _emailVerificationCodeRepository;
    private readonly IConfiguration _config;

    public CodeVerificationCommandHandler(
        IValidator<CodeVerificationCommand> validator, 
        IEmailVerificationCodeRepository emailVerificationCodeRepository, 
        IConfiguration config)
    {
        _validator = validator;
        _emailVerificationCodeRepository = emailVerificationCodeRepository;
        _config = config;
    }

    public async Task<Result<bool>> HandleAsync(CodeVerificationCommand command, CancellationToken cancellationToken)
    {
        // Validate command
        var result = await _validator.ValidateAsync(command, cancellationToken);
        if (!result.IsValid)
        {
            return Result<bool>.Fail(ResultCodes.ResultCodeValidationFailed, result);
        }
        
        // Validate data
        var codes = await _emailVerificationCodeRepository.FindVerificationCodesAsync(command.Email!, cancellationToken);
        if (codes.Count == 0)
        {
            return Result<bool>.Fail(OnboardingConstants.ResultCodeNoCodesFound);
        }

        var lastSentCode = codes.Last();
        if (lastSentCode.IsVerified)
        {
            return Result<bool>.Fail(OnboardingConstants.ResultCodeEmailVerificationCodeAlreadyVerified);
        }

        if (lastSentCode.HasExpired(DateTime.UtcNow))
        {
            return Result<bool>.Fail(OnboardingConstants.ResultCodeEmailVerificationCodeAlreadyExpired);
        }
        
        var isValidCode = lastSentCode.CodeHash == _emailVerificationCodeRepository.HashCode(command.Code!);
        if (isValidCode)
        {
            await _emailVerificationCodeRepository.VerifyCode(lastSentCode.Id, cancellationToken);
            return Result<bool>.Ok(true);
        }
        
        await _emailVerificationCodeRepository.IncreaseFailedAttemptAsync(lastSentCode.Id, cancellationToken);
        if (lastSentCode.FailedAttempts >= _config.GetValue<int>("Email:MaxNumberOfFailedCodeVerificationAttempts"))
        {
            return Result<bool>.Fail(OnboardingConstants.ResultCodeTooManyFailedCodeVerifications);
        }
        return Result<bool>.Fail(OnboardingConstants.ResultCodeInvalidCode);
    }
}

public class CodeVerificationCommand
{
    public string? Code { get; set; }
    public string? Email { get; set; }
}

public class StartOnboardingCommandValidator :  AbstractValidator<CodeVerificationCommand>
{
    public StartOnboardingCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}