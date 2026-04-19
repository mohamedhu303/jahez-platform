using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Notification;

namespace Jahez.Application.Interfaces.Services;

/// <summary>
/// SMS service interface (manual notifications only)
/// </summary>
public interface ISmsService
{
    /// <summary>
    /// Send SMS to recipients (admin triggered)
    /// </summary>
    Task<ApiResponse<NotificationResultDto>> SendSmsAsync(SendSmsRequest request);

    /// <summary>
    /// Send registration confirmation SMS
    /// </summary>
    Task<ApiResponse<bool>> SendRegistrationConfirmationSmsAsync(
        string phoneNumber,
        string eventTitle);

    /// <summary>
    /// Send event reminder SMS
    /// </summary>
    Task<ApiResponse<bool>> SendEventReminderSmsAsync(
        string phoneNumber,
        string eventTitle,
        DateTime eventDate);
}