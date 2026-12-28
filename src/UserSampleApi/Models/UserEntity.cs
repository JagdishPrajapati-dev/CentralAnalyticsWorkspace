using System.ComponentModel.DataAnnotations;

namespace UserSampleApi.Models;

public sealed class UserEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public DateTimeOffset CreatedAt{ get; set; } = DateTime.Now;
}