using System.Collections.Concurrent;
using System.Security.Claims;
using CentralAnalytics.SDK.Abstractions;
using Microsoft.AspNetCore.Mvc;
using UserSampleApi.Middleware;

namespace UserSampleApi.Controllers
{
    [ApiController]
    [Route("User")]
    public class UsersController : Controller
    {
        private static readonly ConcurrentDictionary<Guid, UserDto> Users = new();

        private readonly IAppLogService _logger;

        public UsersController(IAppLogService logger) => _logger = logger;

        private string CorrelationId => HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var val) && val is string s
            ? s
            : HttpContext.TraceIdentifier;

        [HttpGet]
        public ActionResult<IEnumerable<UserDto>> GetAll()
        {
            _logger.Log("Information", "UserController.GetAll", "Listed users", correlationId: CorrelationId);
            return Ok(Users.Values.OrderBy(u => u.Name));
        }

        [HttpPost]
        public ActionResult<UserDto> Create([FromBody] CreateUserRequest request)
        {
            var id = Guid.NewGuid();
            var user = new UserDto(id, request.Name, request.Email, request.Role ?? "User");
            Users[id] = user;

            _logger.LogCrud("User", CrudOperation.Create, id.ToString(), actorId: "api-caller", changes: user, correlationId: CorrelationId);
            _logger.Log("Information", "UserController.Create", $"Created user {id}", new {id,request.Email},CorrelationId);
            _logger.TrackEvent("user_created", category: "Users", entityType: "User", entityId: id.ToString(), path: "/User", httpMethod: "POST", statusCode: 201, correlationId: CorrelationId);

            return CreatedAtAction(nameof(GetById), new { id }, user);
        }

        [HttpGet("{id:guid}")]
        public ActionResult<UserDto> GetById(Guid id)
        {
            if(!Users.TryGetValue(id, out var user))
            {
                _logger.Log("Warning", "UserController.GetById", $"User {id} not found", correlationId: CorrelationId);
                return NotFound();
            }

            _logger.LogCrud("User",CrudOperation.Read, id.ToString(), actorId: "api-caller", correlationId:CorrelationId);
            return Ok(user);
        }

        [HttpPut("{id:guid}")]
        public ActionResult<UserDto> Replace(Guid id, [FromBody] CreateUserRequest request)
        {
            if (!Users.TryGetValue(id, out var existing))
                return NotFound();

            var updated = new UserDto(id, request.Name, request.Email, request.Role ?? "User");
            Users[id] = updated;

            _logger.LogCrud("User", CrudOperation.Update, id.ToString(), actorId: "api-caller",
                changes: new {Before = existing, After = updated}, correlationId:CorrelationId);

            return Ok(updated);
        }

        [HttpPatch("{id:guid}")]
        public ActionResult<UserDto> Patch(Guid id, [FromBody] PatchUserRequest request)
        {
            if (!Users.TryGetValue(id, out var existing))
                return NotFound();
            var updated = existing with
            {
                Name = request.Name ?? existing.Name,
                Email = request.Email ?? existing.Email,
                Role = request.Role ?? existing.Role
            };

            Users[id] = updated;

            _logger.LogCrud("User", CrudOperation.Update, id.ToString(), actorId: "api-caller", changes: new { Before = existing, After = updated }, correlationId: CorrelationId);
            return Ok(updated);
        }

        [HttpDelete("{id:guid}")]
        public IActionResult Delete(Guid id)
        {
            if (!Users.TryRemove(id, out var removed))
                return NotFound();
            _logger.LogCrud("User", CrudOperation.Delete, id.ToString(), actorId: "api-caller", changes: removed, correlationId: CorrelationId);
            return NoContent();
        }
    }

    public sealed record CreateUserRequest(string Name, string Email, string? Role);
    public sealed record PatchUserRequest(string? Name, string? Email, string? Role);
    public sealed record UserDto(Guid Id, string Name, string Email, string Role);
}
