using FluentValidation;

using Microsoft.Extensions.Logging;

using TaskSync.Domain.Email;
using TaskSync.Domain.Shared;
using TaskSync.Domain.User;

namespace TaskSync.Domain.Onboarding.StartOnboarding;

public class StartOnboardingCommandHandler : ICommandHandler
{
    private readonly IValidator<StartOnboardingCommand> _validator;
    private readonly IEmailSender _emailSender;
    private readonly IUserRepository _userRepository;
    private readonly IEmailVerificationCodeRepository _emailVerificationCodeRepository;
    private readonly ILogger<StartOnboardingCommandHandler> _logger;

    
    public StartOnboardingCommandHandler(
        IValidator<StartOnboardingCommand> validator,
        IEmailSender emailSender,
        IUserRepository userRepository,
        IEmailVerificationCodeRepository emailVerificationCodeRepository,
        ILogger<StartOnboardingCommandHandler> logger
    )
    {
        _validator = validator;
        _emailSender = emailSender;
        _userRepository = userRepository;
        _emailVerificationCodeRepository = emailVerificationCodeRepository;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(StartOnboardingCommand command, CancellationToken cancellationToken)
    {
        // Validate command
        var result = await _validator.ValidateAsync(command, cancellationToken);
        if (!result.IsValid)
        {
            return Result<bool>.Fail(ResultCodes.ResultCodeValidationFailed, result);
        }
    
        // Validate data
        var foundUser = await _userRepository.FindUserByEmailAsync(command.Email);
        if (foundUser != null)
        {
            return Result<bool>.Fail(OnboardingConstants.ResultCodeUserAlreadyExists);
        }
        
        var existingCodes = await _emailVerificationCodeRepository
            .FindVerificationCodesAsync(command.Email!, cancellationToken);
        
        if (existingCodes.Count >= 3)
        {
            _logger.LogInformation("Too many email verification codes requested. Await expiration time.");
            return Result<bool>.Fail(OnboardingConstants.ResultCodeTooManyCodesRequested);
        }
        
        // Generate New Verification Code
        var verificationCode = await _emailVerificationCodeRepository
            .GenerateCodeAsync(command.Email!, cancellationToken);
        
        // Send email
        await _emailSender.SendAsync(new EmailMessage
        {
            To = command.Email!,
            Subject = "Your verification code",
            Body = "Your verification code is: " + verificationCode
        });
        
        return Result<bool>.Ok(true);
    }
}

public class StartOnboardingCommand
{
    public string? Email { get; set; }
    
}

public class StartOnboardingCommandValidator :  AbstractValidator<StartOnboardingCommand>
{
    public StartOnboardingCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}