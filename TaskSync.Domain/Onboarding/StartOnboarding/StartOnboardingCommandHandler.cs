using FluentValidation;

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
    
    public StartOnboardingCommandHandler(
        IValidator<StartOnboardingCommand> validator,
        IEmailSender emailSender,
        IUserRepository userRepository,
        IEmailVerificationCodeRepository emailVerificationCodeRepository
    )
    {
        _validator = validator;
        _emailSender = emailSender;
        _userRepository = userRepository;
        _emailVerificationCodeRepository = emailVerificationCodeRepository;
    }

    public async Task<Result<bool>> HandleAsync(StartOnboardingCommand command, CancellationToken cancellationToken)
    {
        // Validate command
        var result = await _validator.ValidateAsync(command);
        if (!result.IsValid)
        {
            return Result<bool>.Fail(ResultCodes.ResultCodeValidationFailed, result);
        }
    
        // Validate data
        var foundUser = await _userRepository.FindUserByEmailAsync(command.Email);
        if (foundUser != null)
        {
            return Result<bool>.Fail("USER_ALREADY_EXISTS");
        }

        // Send email
        var verificationCode = await _emailVerificationCodeRepository
            .GenerateCodeAsync(command.Email!, cancellationToken);
        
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

internal class StartOnboardingCommandValidator :  AbstractValidator<StartOnboardingCommand>
{
    public StartOnboardingCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}