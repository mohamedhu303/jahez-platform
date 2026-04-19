using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Notification;
using Jahez.Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;

namespace Jahez.Infrastructure.Services;

/// <summary>
/// SMS service implementation
/// Manual notifications only (admin triggered)
/// Uses Twilio/other SMS provider
/// </summary>
public class SmsService : ISmsService
{
    private readonly IConfiguration _configuration;
    private readonly IRegistrationService _registrationService;

    public SmsService(
        IConfiguration configuration,
        IRegistrationService registrationService)
    {
        _configuration = configuration;
        _registrationService = registrationService;
    }

    /// <summary>
    /// Send SMS to recipients (admin triggered)
    /// </summary>
    public async Task<ApiResponse<NotificationResultDto>> SendSmsAsync(SendSmsRequest request)
    {
        try
        {
            var result = new NotificationResultDto
            {
                TotalRecipients = request.PhoneNumbers.Count
            };

            // If send to all registered for event
            if (request.SendToAllRegistered && !string.IsNullOrEmpty(request.EventId))
            {
                var registrations = await _registrationService.GetEventRegistrationsAsync(
                    request.EventId, 1, int.MaxValue);

                if (registrations.Success)
                {
                    request.PhoneNumbers = registrations.Data!.Items
                        .Select(r => r.PhoneNumber)
                        .ToList();
                    result.TotalRecipients = request.PhoneNumbers.Count;
                }
            }

            // Send to each recipient
            foreach (var phoneNumber in request.PhoneNumbers)
            {
                try
                {
                    await SendSmsInternalAsync(phoneNumber, request.Message);
                    result.SuccessCount++;
                }
                catch
                {
                    result.FailureCount++;
                    result.FailedRecipients.Add(phoneNumber);
                }
            }

            result.Message = $"Sent {result.SuccessCount} out of {result.TotalRecipients} SMS successfully";

            return ApiResponse<NotificationResultDto>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<NotificationResultDto>.ErrorResponse(
                $"Error sending SMS: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Send registration confirmation SMS
    /// </summary>
    public async Task<ApiResponse<bool>> SendRegistrationConfirmationSmsAsync(
        string phoneNumber,
        string eventTitle)
    {
        try
        {
            var message = $"Registration confirmed for {eventTitle}! We look forward to seeing you. - Jahez Platform";
            await SendSmsInternalAsync(phoneNumber, message);

            return ApiResponse<bool>.SuccessResponse(true, "Confirmation SMS sent");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error sending SMS: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Send event reminder SMS
    /// </summary>
    public async Task<ApiResponse<bool>> SendEventReminderSmsAsync(
        string phoneNumber,
        string eventTitle,
        DateTime eventDate)
    {
        try
        {
            var message = $"Reminder: {eventTitle} is tomorrow ({eventDate:MMM dd})! Don't forget to attend. - Jahez";
            await SendSmsInternalAsync(phoneNumber, message);

            return ApiResponse<bool>.SuccessResponse(true, "Reminder SMS sent");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error sending SMS: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Internal method to send SMS
    /// TODO: Integrate with actual SMS provider (Twilio, Nexmo, etc.)
    /// </summary>
    private async Task SendSmsInternalAsync(string phoneNumber, string message)
    {
        // Placeholder - integrate with your SMS provider
        // Example: Twilio, Vonage (Nexmo), AWS SNS, etc.

        await Task.Delay(100); // Simulate API call

        // TODO: Implement actual SMS sending
        // var accountSid = _configuration["Sms:AccountSid"];
        // var authToken = _configuration["Sms:AuthToken"];
        // var fromNumber = _configuration["Sms:FromNumber"];

        Console.WriteLine($"[SMS] To: {phoneNumber} | Message: {message}");
    }
}