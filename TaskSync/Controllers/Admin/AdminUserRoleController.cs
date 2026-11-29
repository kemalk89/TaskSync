using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using TaskSync.Domain.User;
using TaskSync.Infrastructure.Entities;

namespace TaskSync.Controllers.Admin;

[Authorize(Roles = Constants.Roles.RoleAdmin)]
[ApiController]
[Route("/api/v1/admin/users/{userId}/roles")]
public class AdminUserRoleController : ControllerBase
{
    private readonly UserManager<UserEntity> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ILogger<AdminUserRoleController> _logger;
    private readonly ICurrentUserService _currentUserService;
    
    public AdminUserRoleController(
        UserManager<UserEntity> userManager, 
        RoleManager<IdentityRole> roleManager, 
        ILogger<AdminUserRoleController> logger, 
        ICurrentUserService currentUserService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    public async Task<IActionResult> AssignRoleToUser(
        [FromRoute] string userId,
        [FromBody] UserRoleRequest request)
    {
        // Input validation
        if (string.IsNullOrWhiteSpace(userId))
        {
            return BadRequest("No userId provided");
        }

        var distinctRoles = request.Roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (distinctRoles.Length == 0)
        {
            return BadRequest("No roles provided");
        }

        // Data validation
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return NotFound("User does not exist");
        }

        foreach (var roleName in distinctRoles)
        {
            var role = await _roleManager.RoleExistsAsync(roleName);
            if (!role)
            {
                return BadRequest($"Role {roleName} does not exist");
            }
        }

        // Run role assignments
        var currentRoles = await _userManager.GetRolesAsync(user);
        var rolesToAdd = distinctRoles
            .Except(currentRoles, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        
        if (rolesToAdd.Length == 0)
        {
            return NoContent();
        }
        
        var adminUserId = (await _currentUserService.GetCurrentUserAsync()).Value?.Id;
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            return Problem("No current user (admin user) found");
        }
        
        _logger.LogInformation("Admin {AdminId} is assigning roles {Roles} to user {UserId}", 
            adminUserId,
            string.Join(", ", rolesToAdd),
            userId);
        
        var result = await _userManager.AddToRolesAsync(user, rolesToAdd);
        if (!result.Succeeded)
        {
            _logger.LogError(
                "Failed to assign roles {RoleNames} to user {UserId} (Admin: {AdminId}). No changes were made. Errors: {Errors}.",
                string.Join(", ", rolesToAdd),
                userId,
                adminUserId,
                string.Join("; ", result.Errors.Select(e => $"{e.Code}")));
                
            return Problem("Failed to assign roles.");
        }
        
        _logger.LogInformation("Admin {AdminId} has assigned roles {RoleNames} to user {UserId}", 
            adminUserId,             
            string.Join(", ", rolesToAdd),
            userId);
        
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> UnassignRoleToUser([FromRoute] string userId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}

public class UserRoleRequest
{
    public string[] Roles { get; set; } = [];
}
