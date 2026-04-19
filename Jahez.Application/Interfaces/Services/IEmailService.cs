using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Notification;
using System.Threading.Tasks;

namespace Jahez.Application.Interfaces.Services;

/// <summary>
/// Email service interface
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Send email to recipients (admin triggered)
    /// </summary>
    Task<ApiResponse<NotificationResultDto>> SendEmailAsync(SendEmailRequest request);

    /// <summary>
    /// Send registration confirmation email
    /// </summary>
    Task<ApiResponse<bool>> SendRegistrationConfirmationAsync(string registrationId, string recipientEmail);

    /// <summary>
    /// Send event reminder email
    /// </summary>
    Task<ApiResponse<bool>> SendEventReminderAsync(string eventId, string recipientEmail);

    /// <summary>
    /// Send meeting link email
    /// </summary>
    Task<ApiResponse<bool>> SendMeetingLinkAsync(string eventId, string recipientEmail, string meetingLink);

    /// <summary>
    /// Send certificate ready notification
    /// </summary>
    Task<ApiResponse<bool>> SendCertificateReadyAsync(string certificateId, string recipientEmail);

    /// <summary>
    /// Send certificate emails to all attendees of an event
    /// </summary>
    Task<ApiResponse<NotificationResultDto>> SendAllCertificateEmailsAsync(string eventId);
}