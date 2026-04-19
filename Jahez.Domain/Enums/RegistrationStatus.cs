namespace Jahez.Domain.Enums;

/// <summary>
/// Participant registration status
/// </summary>
public enum RegistrationStatus
{
    /// Pending confirmation
    Pending = 0,

    /// Confirmed
    Confirmed = 1,

    /// Paid (for paid events)
    Paid = 2,

    /// Attended the event
    Attended = 3,

    /// Cancelled
    Cancelled = 4
}