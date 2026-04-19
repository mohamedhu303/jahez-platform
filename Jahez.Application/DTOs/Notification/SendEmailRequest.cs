using System.ComponentModel.DataAnnotations;

namespace Jahez.Application.DTOs.Notification;

/// <summary>
/// Request to send email (manual trigger by admin)
/// </summary>
public class SendEmailRequest
{
    /// <summary>
    /// Event ID (optional - for event-specific emails)
    /// </summary>
    public string? EventId { get; set; }

    /// <summary>
    /// Recipient email addresses
    /// </summary>
    [Required]
    public List<string> Recipients { get; set; } = new();

    /// <summary>
    /// Email subject
    /// </summary>
    [Required]
    [StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// Email body (HTML supported)
    /// </summary>
    [Required]
    public string Body { get; set; } = string.Empty;

    /// <summary>
    /// Send to all registered users for event?
    /// </summary>
    public bool SendToAllRegistered { get; set; } = false;
}