using System.Security.Claims;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using TaskSync.Domain.Shared;
using TaskSync.Domain.User;
using TaskSync.Infrastructure.Entities;

namespace TaskSync.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserService _userService;
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _config;
    private readonly ILogger<CurrentUserService> _logger;
    private readonly UserManager<UserEntity> _userManager;
    
    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor, 
        IUserService userService, 
        IUserRepository userRepository, 
        IConfiguration config,
        UserManager<UserEntity> userManager,
        ILogger<CurrentUserService> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _userService = userService;
        _userRepository = userRepository;
        _userManager = userManager;
        _config = config;
        _logger = logger;
    }

    public async Task<Result<User>> GetCurrentUserAsync(ClaimsPrincipal principal)
    {
        User? currentUser = null;
        if (_httpContextAccessor.HttpContext != null)
        {
            var authSchemeName = AuthSchemeNameService.GetAuthSchemeNameByRequest(_httpContextAccessor.HttpContext, _config);  
            if (authSchemeName == AuthSchemeNameService.AuthSchemeNameAuth0)
            {
                var externalUserId = principal.Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.NameIdentifier);
                if (externalUserId?.Value != null)
                {
                    currentUser = await _userService.FindByExternalUserIdAsync(externalUserId.Value);
                }
            } 
            else
            {
                var email = principal.Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.Email);
                if (string.IsNullOrWhiteSpace(email?.Value))
                {
                    return Result<User>.Fail(ResultCodes.ResultCodeGeneralProblem, "Claim 'email' not found");
                }

                currentUser = await _userRepository.FindUserByEmailAsync(email.Value);
            }
        }

        if (currentUser == null)
        {
            return Result<User>.Fail(ResultCodes.ResultCodeResourceNotFound, "Current user not found");
        }
        
        return Result<User>.Ok(currentUser);  
    }
    
    public async Task<Result<User>> GetCurrentUserAsync()
    {
        if (_httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true)
        {
            return await GetCurrentUserAsync(_httpContextAccessor.HttpContext.User);
        }

        return Result<User>.Fail(ResultCodes.ResultCodeNoPermissions, "Not authenticated or no HTTP Context");
    }

    public async Task<Result<User>> GetCurrentUserWithRolesAsync()
    {
        // load current user to get the ID
        var currentUser = await GetCurrentUserAsync();
        if (currentUser is { Value: not null, Success: false })
        {
            _logger.LogWarning("Current user not found by service although authorized");
            return Result<User>.Fail(
                ResultCodes.ResultCodeResourceNotFound, "Current user not found");
        }

        // read current user roles
        var currentUserFromUserManager = await _userManager.FindByIdAsync(currentUser.Value!.Id);
        if (currentUserFromUserManager == null)
        {
            _logger.LogWarning("Current user not found by user manager although authorized");
            return Result<User>.Fail(
                ResultCodes.ResultCodeResourceNotFound, "Current user not found");
        }
        
        var roles = await _userManager.GetRolesAsync(currentUserFromUserManager);
        currentUser.Value.Roles = roles;
        return Result<User>.Ok(currentUser.Value);
    }

    public async Task<Result<string>> ChangeLanguageAsync(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return Result<string>.Fail(ResultCodes.ResultCodeValidationFailed, "Invalid language given");
        }

        var currentUser = await GetCurrentUserAsync();

        var user = await _userRepository.FindUserByIdAsync(currentUser.Value!.Id);
        if (user == null)
        {
            return Result<string>.Fail(ResultCodes.ResultCodeResourceNotFound, "No current user found");
        }

        var oldLanguage = user.SelectedLanguage;
        
        user.SelectedLanguage = language;
        var userId = await _userRepository.UpdateUserAsync(user);
        if (string.IsNullOrWhiteSpace(userId))
        {
            _logger.LogWarning("Unable to change users language from '{OldLanguage}' to '{Language}'", oldLanguage, language);
            return Result<string>.Fail(
                ResultCodes.ResultCodeGeneralProblem, "Failed to update current users language");
        }
        
        _logger.LogInformation("Changed users language from '{OldLanguage}' to '{Language}'", oldLanguage, language);
        return Result<string>.Ok(language);
    }
}