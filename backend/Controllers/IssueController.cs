using backend.Auth;
using backend.DTOs.Issues;
using backend.Services.Issues;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IssueController : ControllerBase
{
    private readonly IIssueService _service;

    public IssueController(IIssueService service) => _service = service;

    [Authorize]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IssueResponse>>> GetAll(CancellationToken ct)
    {
        var caller = User.ToCallerContext();

        return Ok(await _service.GetAllAsync(caller, ct));
    }

    [Authorize]
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<IssueResponse>>> GetUserIssues(
        CancellationToken ct
    )
    {
        var caller = User.ToCallerContext();

        return Ok(await _service.GetUserIssuesAsync(caller, ct));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<IssueResponse>> Create(
        IssueRequest request,
        CancellationToken ct
    )
    {
        var caller = User.ToCallerContext();

        return Ok(await _service.CreateAsync(request, caller, ct));
    }
}
