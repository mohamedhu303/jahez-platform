using System.ComponentModel.DataAnnotations;

namespace Jahez.Application.DTOs.Notification;

/// <summary>
/// Request to send SMS (manual trigger by admin)
/// </summary>
public class SendSmsRequest
{
    /// <summary>
    /// Event ID (optional)
    /// </summary>
    public string? EventId { get; set; }

    /// <summary>
    /// Recipient phone numbers (with country code)
    /// </summary>
    [Required]
    public List<string> PhoneNumbers { get; set; } = new();

    /// <summary>
    /// SMS message body
    /// </summary>
    [Required]
    [StringLength(160)]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Send to all registered users for event?
    /// </summary>
    public bool SendToAllRegistered { get; set; } = false;
}