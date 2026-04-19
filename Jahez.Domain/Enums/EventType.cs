namespace Jahez.Domain.Enums;

/// Event type: Online (virtual) or Offline (in-person)
public enum EventType
{
    /// Online event (Zoom, Google Meet...)
    Online = 0,

    /// In-person event (at specific location)
    Offline = 1
}