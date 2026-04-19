namespace Jahez.Domain.Enums;

/// Event status (draft, published, cancelled...)
public enum EventStatus
{
    /// Draft (not published yet)
    Draft = 0,

    /// Published (visible to public)
    Published = 1,

    /// Completed (event finished)
    Completed = 2,

    /// Cancelled
    Cancelled = 3
}