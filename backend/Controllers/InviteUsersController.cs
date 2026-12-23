using backend.Auth;
using backend.DTOs.Invites;
using backend.Services.Invites;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/invite")]
public class InviteUsersController : ControllerBase
{
    private readonly IInviteService _service;

    public InviteUsersController(IInviteService inviteService) => _service = inviteService;

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<InviteUserResponse>> Register(
        InviteUserRequest request,
        CancellationToken ct
    )
    {
        var caller = User.ToCallerContext();

        return Ok(await _service.CreateAsync(request, caller, ct));
    }

    [AllowAnonymous]
    [HttpPost("check")]
    public async Task<ActionResult<InviteInfoResponse>> Check(
        InviteTokenRequest request,
        CancellationToken ct
    )
    {
        return Ok(await _service.GetInfoAsync(request, ct));
    }
}
