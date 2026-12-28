using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using UserSampleApi.Middleware;
using UserSampleApi.Services;

namespace UserSampleApi.Controllers;

[ApiController]
[Route("User")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService) => _userService = userService;

    private string CorrelationId =>
        HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var val) && val is string s
            ? s
            : HttpContext.TraceIdentifier;

    private string ActorId =>
        Request.Headers.TryGetValue("X-Actor-Id", out var header) && !string.IsNullOrWhiteSpace(header)
            ? header.ToString()
            : User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "api-caller";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetAll(CancellationToken ct) =>
        Ok(await _userService.GetAllAsync(CorrelationId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserDto>> GetById(Guid id, CancellationToken ct)
    {
        var user = await _userService.GetByIdAsync(id, CorrelationId, ActorId, ct);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _userService.CreateAsync(request, CorrelationId, ActorId, ct);
            return CreatedAtAction(
                nameof(GetById),
                new { id = created.Id },
                new
                {
                    message = "User created successfully.",
                    data = created
                });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "A user with this email already exists." });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserDto>> Replace(Guid id, [FromBody] CreateUserRequest request, CancellationToken ct)
    {
        try
        {
            var updated = await _userService.ReplaceAsync(id, request, CorrelationId, ActorId, ct);
            return updated is null
            ? NotFound(new { message = "User not found." })
            : Ok(new
            {
                message = "User updated successfully.",
                data = updated
            });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "A user with this email already exists." });
        }
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<UserDto>> Patch(Guid id, [FromBody] PatchUserRequest request, CancellationToken ct)
    {
        try
        {
            var updated = await _userService.PatchAsync(id, request, CorrelationId, ActorId, ct);
            return updated is null
            ? NotFound(new { message = "User not found." })
            : Ok(new
            {
                message = "User partially updated successfully.",
                data = updated
            });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "A user with this email already exists." });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _userService.DeleteAsync(id, CorrelationId, ActorId, ct);

        if (!deleted)
            return NotFound(new { message = "User not found." });

        return Ok(new { message = "User deleted successfully." });
    }
}