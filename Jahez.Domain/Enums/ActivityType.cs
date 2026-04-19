namespace Jahez.Domain.Enums;

/// <summary>
/// Activity types for agenda items
/// </summary>
public enum ActivityType
{
    /// Keynote presentation
    Keynote = 0,

    /// Standard talk/presentation
    Talk = 1,

    /// Hands-on workshop
    Workshop = 2,

    /// Panel discussion
    Panel = 3,

    /// Networking session
    Networking = 4,

    /// Q&A session
    QAndA = 5,

    /// Break (coffee, lunch, etc.)
    Break = 6,

    /// Demo/Exhibition
    Demo = 7,

    /// Fireside chat
    FiresideChat = 8,

    /// Lightning talk (short presentation)
    LightningTalk = 9,

    /// Other/Custom activity
    Other = 99
}