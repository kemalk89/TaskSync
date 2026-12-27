using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.Onboarding.StartOnboarding;
using TaskSync.Infrastructure.Entities;

namespace TaskSync.Controllers.Onboarding;

[AllowAnonymous]
[ApiController]
[Route("/api/v1/register")]
[ApiExplorerSettings(IgnoreApi = true)]
public class RegisterController : ControllerBase
{
    private readonly IEmailVerificationCodeRepository _emailVerificationCodeRepository;
    private readonly UserManager<UserEntity> _userManager;
    
    public RegisterController(
        IEmailVerificationCodeRepository emailVerificationCodeRepository, 
        UserManager<UserEntity> userManager
    )
    {
        _emailVerificationCodeRepository = emailVerificationCodeRepository;
        _userManager = userManager;
    }

    /// <summary>
    /// Before a user can register the email verification code must be verified.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult> Start([FromBody] RegisterRequest command,
        CancellationToken cancellationToken)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(command.Email) 
            || string.IsNullOrWhiteSpace(command.Password) 
            || string.IsNullOrWhiteSpace(command.VerificationCode))
        {
            return BadRequest($"Cannot register user. The {nameof(command.Email)}, {nameof(command.Password)}, or {nameof(command.VerificationCode)} is missing.");
        }

        if (!new EmailAddressAttribute().IsValid(command.Email))
        {
            return BadRequest(new[]
            {
                new IdentityError
                {
                    Code = "InvalidEmail",
                    Description = "Email is invalid."
                }
            });
        }

        var userEntity = new UserEntity
        {
            Email = command.Email,
            UserName = command.Email
        };

        var passwordValidationErrors = new List<IdentityError>();
        foreach (var passwordValidator in _userManager.PasswordValidators)
        {
            var validationResult = await passwordValidator.ValidateAsync(_userManager, userEntity, command.Password);
            if (!validationResult.Succeeded)
            {
                passwordValidationErrors.AddRange(validationResult.Errors);
            }
        }

        if (passwordValidationErrors.Count > 0)
        {
            return BadRequest(passwordValidationErrors);
        }
        
        var codes = await _emailVerificationCodeRepository.FindVerificationCodesAsync(command.Email, cancellationToken);
        if (codes.Count == 0)
        {
            return BadRequest("Cannot register user. First, email address must be verified using a code.");
        }
        
        var lastCode = codes.Last();
        if (lastCode.CodeHash != _emailVerificationCodeRepository.HashCode(command.VerificationCode))
        {
            return BadRequest("Cannot register user. The given code does not match the code used to verify email address.");
        }
        
        if (lastCode.HasExpired(DateTime.UtcNow))
        {
            return BadRequest("Cannot register user. The given code has expired.");
        }

        if (!lastCode.IsVerified)
        {
            return BadRequest("Cannot register user. The given code is not verified.");
        }
        
        var user = await _userManager.FindByEmailAsync(command.Email);
        if (user != null)
        {
            return BadRequest(new[]
            {
                new IdentityError
                {
                    Code = "DuplicateEmail",
                    Description = "User already exists."
                }
            });
        }
        
        // Cleanup email verification codes
        await _emailVerificationCodeRepository.DeleteVerificationCodesAsync(command.Email,  cancellationToken);

        userEntity.PasswordHash = _userManager.PasswordHasher.HashPassword(userEntity, command.Password);
        var createUserResult = await _userManager.CreateAsync(userEntity);
        if (createUserResult.Succeeded)
        {
            return Created();
        }

        return BadRequest(createUserResult.Errors);
    }
}

public class RegisterRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    /// <summary>
    /// Security check: Last verified code in database must match this value.
    /// </summary>
    public string VerificationCode { get; set; } = string.Empty;
}