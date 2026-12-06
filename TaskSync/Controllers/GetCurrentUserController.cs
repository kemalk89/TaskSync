using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;

using TaskSync.Controllers.Response;
using TaskSync.Domain.User;

namespace TaskSync.Controllers;

[Authorize]
[ApiController]
[Route("/api/v1/users")]
public class GetCurrentUserController : ControllerBase
{
    private readonly ICurrentUserService _currentUserService;

    public GetCurrentUserController(ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [Route("current-user")]
    public async Task<ActionResult<UserResponse>> Get()
    {
        var currentUser = await _currentUserService.GetCurrentUserWithRolesAsync();
        if (currentUser.Value == null)
        {
            return Unauthorized("Current user not found");
        }

        return Ok(new UserResponse(currentUser.Value));
    }
}
