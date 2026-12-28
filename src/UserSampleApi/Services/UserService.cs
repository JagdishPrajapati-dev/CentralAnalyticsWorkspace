using CentralAnalytics.SDK.Abstractions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using UserSampleApi.Data;
using UserSampleApi.Models;

namespace UserSampleApi.Services;

public sealed record CreateUserRequest([Required] string Name, [Required][RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Please enter a valid email address.")] string Email, [Required] string? Role);
public sealed record PatchUserRequest(string? Name, string? Email, string? Role);
public sealed record UserDto(Guid Id, string Name, string Email, string Role);

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetAllAsync(string? correlationId, CancellationToken ct = default);
    Task<UserDto?> GetByIdAsync(Guid id, string? correlationId, string? actorId, CancellationToken ct = default);
    Task<UserDto> CreateAsync(CreateUserRequest request, string? correlationId, string? actorId, CancellationToken ct = default);
    Task<UserDto?> ReplaceAsync(Guid id, CreateUserRequest request, string? correlationId, string? actorId, CancellationToken ct = default);
    Task<UserDto?> PatchAsync(Guid id, PatchUserRequest request, string? correlationId, string? actorId, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, string? correlationId, string? actorId, CancellationToken ct = default);
}

public sealed class UserService : IUserService
{
    private readonly AppDbContext _dbContext;
    private readonly IAppLogService _logger;

    public UserService(AppDbContext dbContext, IAppLogService logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<UserDto>> GetAllAsync(string? correlationId, CancellationToken ct = default)
    {
        _logger.Log("Information", "UserService.GetAll", "Listed users", correlationId: correlationId);

        return await _dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.Name)
            .Select(u => new UserDto(u.Id, u.Name, u.Email, u.Role))
            .ToListAsync(ct);
    }

    public async Task<UserDto?> GetByIdAsync(Guid id, string? correlationId, string? actorId, CancellationToken ct = default)
    {
        var entity = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, ct);

        if (entity is null)
        {
            _logger.Log("Warning", "UserService.GetById", $"User {id} not found", correlationId: correlationId);
            return null;
        }

        _logger.LogCrud("User", CrudOperation.Read, id.ToString(), actorId: actorId, correlationId: correlationId);
        return ToDto(entity);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, string? correlationId, string? actorId, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var entity = new UserEntity
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Email = normalizedEmail,
            Role = string.IsNullOrWhiteSpace(request.Role) ? "User" : request.Role.Trim(),
            CreatedAt = DateTime.Now
        };

        _dbContext.Users.Add(entity);
        await _dbContext.SaveChangesAsync(ct);

        var dto = ToDto(entity);
        _logger.LogCrud("User", CrudOperation.Create, entity.Id.ToString(), actorId: actorId, changes: dto, correlationId: correlationId);
        _logger.Log("Information", "UserService.Create", $"Created user {entity.Id}", metadata: new { entity.Id, entity.Email }, correlationId: correlationId);

        return dto;
    }

    public async Task<UserDto?> ReplaceAsync(Guid id, CreateUserRequest request, string? correlationId, string? actorId, CancellationToken ct = default)
    {
        var entity = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (entity is null)
            return null;

        var before = ToDto(entity);
        entity.Name = request.Name.Trim();
        entity.Email = request.Email.Trim().ToLowerInvariant();
        entity.Role = string.IsNullOrWhiteSpace(request.Role) ? "User" : request.Role.Trim();

        await _dbContext.SaveChangesAsync(ct);

        var after = ToDto(entity);
        _logger.LogCrud("User", CrudOperation.Update, id.ToString(), actorId: actorId, changes: new { Before = before, After = after }, correlationId: correlationId);

        return after;
    }

    public async Task<UserDto?> PatchAsync(Guid id, PatchUserRequest request, string? correlationId, string? actorId, CancellationToken ct = default)
    {
        var entity = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (entity is null)
            return null;

        var before = ToDto(entity);
        if (request.Name is not null) entity.Name = request.Name.Trim();
        if (request.Email is not null) entity.Email = request.Email.Trim().ToLowerInvariant();
        if (request.Role is not null) entity.Role = request.Role.Trim();

        await _dbContext.SaveChangesAsync(ct);

        var after = ToDto(entity);
        _logger.LogCrud("User", CrudOperation.Update, id.ToString(), actorId: actorId, changes: new { Before = before, After = after }, correlationId: correlationId);

        return after;
    }

    public async Task<bool> DeleteAsync(Guid id, string? correlationId, string? actorId, CancellationToken ct = default)
    {
        var entity = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (entity is null)
            return false;

        var snapshot = ToDto(entity);
        _dbContext.Users.Remove(entity);
        await _dbContext.SaveChangesAsync(ct);

        _logger.LogCrud("User", CrudOperation.Delete, id.ToString(), actorId: actorId, changes: snapshot, correlationId: correlationId);
        return true;
    }

    private static UserDto ToDto(UserEntity entity) =>
        new(entity.Id, entity.Name, entity.Email, entity.Role);
}