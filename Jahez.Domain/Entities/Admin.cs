namespace Jahez.Domain.Entities;

/// Admin user entity
public class Admin : BaseEntity
{
    /// Username
    public string Username { get; set; } = string.Empty;

    /// Email
    public string Email { get; set; } = string.Empty;

    /// Password hash (BCrypt)
    public string PasswordHash { get; set; } = string.Empty;

    /// Full name
    public string FullName { get; set; } = string.Empty;

    /// Is active?
    public bool IsActive { get; set; } = true;

    /// Last login timestamp
    public DateTime? LastLogin { get; set; }
}