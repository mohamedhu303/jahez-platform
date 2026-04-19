namespace Jahez.Domain.Entities;

/// Base class for all entities
/// Contains shared properties (ID, CreatedAt, UpdatedAt)
public abstract class BaseEntity
{
    /// Unique identifier for each entity (UUID)
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// Entity creation timestamp
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// Last update timestamp
    public DateTime? UpdatedAt { get; set; }
}