namespace Jahez.Application.DTOs.Notification;

/// <summary>
/// Result of email/SMS sending operation
/// </summary>
public class NotificationResultDto
{
    public int TotalRecipients { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<string> FailedRecipients { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}