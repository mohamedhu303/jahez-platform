using Jahez.Application.DTOs.Certificate;
using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Notification;
using Jahez.Application.Interfaces.Services;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;

namespace Jahez.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public EmailService(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    private IRegistrationService RegistrationService
        => _serviceProvider.GetRequiredService<IRegistrationService>();

    private IEventService EventService
        => _serviceProvider.GetRequiredService<IEventService>();

    private ICertificateService CertificateService
        => _serviceProvider.GetRequiredService<ICertificateService>();

    // ══════════════════════════════════════════════════════════════════
    //  CONFIG
    // ══════════════════════════════════════════════════════════════════

    private string LogoUrl
        => _configuration["AppSettings:LogoUrl"] ?? "https://res.cloudinary.com/dc3y1iya5/image/upload/v1776627512/WhatsApp_Image_2026-01-24_at_18.41.46-removebg-preview_v7sq2y.png";

    private string FrontendUrl
        => _configuration["AppSettings:FrontendUrl"] ?? "https://jahez-eg.vercel.app";

    private string BaseUrl
        => _configuration["AppSettings:BaseUrl"] ?? "https://jahez-eg.vercel.app";

    private int CurrentYear => DateTime.UtcNow.Year;

    // ══════════════════════════════════════════════════════════════════
    //  ICON SYSTEM
    // ══════════════════════════════════════════════════════════════════

    private static string BuildHeroIcon(string symbol) => $@"
        <table role='presentation' border='0' cellpadding='0' cellspacing='0'
               align='center' style='margin:0 auto 20px;'>
          <tr>
            <td align='center' valign='middle'
                style='width:80px;height:80px;background-color:#1e1e1e;
                       border:2px solid #96f911;border-radius:50%;
                       font-size:32px;font-weight:700;color:#96f911;
                       font-family:Arial,sans-serif;line-height:80px;
                       text-align:center;'>
              {symbol}
            </td>
          </tr>
        </table>";

    // ══════════════════════════════════════════════════════════════════
    //  SHARED BUILDERS
    // ══════════════════════════════════════════════════════════════════

    private string BuildLogo()
    {
        // ✅ Logo image — fallback to styled text if no URL
        var logoHtml = !string.IsNullOrWhiteSpace(LogoUrl)
            ? $@"<img src='{LogoUrl}' alt='Jahez' width='130'
                      style='display:block;border:0;outline:none;
                              text-decoration:none;max-width:130px;
                              height:auto;margin:0 auto;'/>"
            : $@"<p style='margin:0;color:#111111;font-family:Arial,sans-serif;
                           font-size:28px;font-weight:800;letter-spacing:3px;'>
                   JAHEZ
                 </p>";

        return $@"
        <tr>
          <td align='center'
              style='background-color:#ffffff;padding:24px 40px;
                     border-bottom:3px solid #96f911;'>
            {logoHtml}
          </td>
        </tr>";
    }

    private string BuildHeader(string iconSymbol, string title, string subtitle) => $@"
        {BuildLogo()}
        <tr>
          <td align='center' style='background-color:#0f0f0f;padding:44px 40px 36px;'>
            {BuildHeroIcon(iconSymbol)}
            <h1 style='margin:0 0 12px;color:#ffffff;font-family:Arial,sans-serif;
                        font-size:28px;font-weight:800;line-height:1.2;'>
              {title}
            </h1>
            <div style='width:48px;height:3px;background-color:#96f911;
                         margin:0 auto 16px;border-radius:2px;'></div>
            <p style='margin:0;color:#a0a0a0;font-family:Arial,sans-serif;
                       font-size:15px;line-height:1.6;'>
              {subtitle}
            </p>
          </td>
        </tr>
        <tr>
          <td style='background-color:#96f911;height:4px;font-size:0;
                      line-height:0;'>&nbsp;</td>
        </tr>";

    /// <summary>
    /// Footer — Clean: Social links + copyright only
    /// </summary>
    private string BuildFooter() => $@"
        <tr>
          <td align='center' style='background-color:#0a0a0a;padding:28px 40px;
                                     border-top:1px solid #1f1f1f;'>

            <!-- Social Links -->
            <p style='margin:0 0 16px;'>
              <a href='https://www.linkedin.com/company/jahez-eg'
                 style='color:#96f911;font-family:Arial,sans-serif;
                         font-size:12px;text-decoration:none;margin:0 8px;'>
                LinkedIn
              </a>
              <span style='color:#333333;'>|</span>
              <a href='https://www.instagram.com/jahez.eg'
                 style='color:#96f911;font-family:Arial,sans-serif;
                         font-size:12px;text-decoration:none;margin:0 8px;'>
                Instagram
              </a>
              <span style='color:#333333;'>|</span>
              <a href='https://www.facebook.com/jahez.eg'
                 style='color:#96f911;font-family:Arial,sans-serif;
                         font-size:12px;text-decoration:none;margin:0 8px;'>
                Facebook
              </a>
              <span style='color:#333333;'>|</span>
              <a href='https://jahez-eg.vercel.app'
                 style='color:#96f911;font-family:Arial,sans-serif;
                         font-size:12px;text-decoration:none;margin:0 8px;'>
                Website
              </a>
            </p>

            <!-- Copyright -->
            <p style='margin:0;color:#444444;font-family:Arial,sans-serif;
                       font-size:11px;'>
              &copy; {CurrentYear} Jahez. All rights reserved.
            </p>
          </td>
        </tr>";

    private string WrapEmail(string preheader, string content) => $@"<!DOCTYPE html>
<html lang='en'>
<head>
  <meta charset='UTF-8'/>
  <meta name='viewport' content='width=device-width, initial-scale=1.0'/>
  <meta http-equiv='X-UA-Compatible' content='IE=edge'/>
  <title>Jahez</title>
</head>
<div style='display:none;max-height:0;overflow:hidden;mso-hide:all;
            opacity:0;font-size:1px;color:#f0f0f0;'>
  {preheader} &#847; &zwnj; &nbsp;
</div>
<body style='margin:0;padding:0;background-color:#f0f0f0;
             -webkit-text-size-adjust:100%;-ms-text-size-adjust:100%;
             font-family:Arial,Helvetica,sans-serif;'>
<table role='presentation' width='100%' cellpadding='0' cellspacing='0'
       style='background-color:#f0f0f0;'>
  <tr>
    <td align='center' style='padding:40px 16px;'>
      <table role='presentation' width='600' cellpadding='0' cellspacing='0'
             style='max-width:600px;width:100%;background-color:#111111;
                    border-radius:20px;overflow:hidden;'>
        {content}
      </table>
    </td>
  </tr>
</table>
</body>
</html>";

    private static string BuildButton(string url, string label) => $@"
        <table role='presentation' border='0' cellpadding='0' cellspacing='0'
               align='center' style='margin:0 auto;'>
          <tr>
            <td style='background-color:#96f911;border-radius:10px;'>
              <a href='{url}'
                 style='display:inline-block;color:#000000;font-family:Arial,sans-serif;
                         font-size:16px;font-weight:700;text-decoration:none;
                         padding:15px 48px;border-radius:10px;min-width:200px;
                         text-align:center;letter-spacing:0.3px;'>
                {label}
              </a>
            </td>
          </tr>
        </table>";

    private static string BuildGhostButton(string url, string label) => $@"
        <table role='presentation' border='0' cellpadding='0' cellspacing='0'
               align='center' style='margin:0 auto;'>
          <tr>
            <td style='border:1px solid #333333;border-radius:10px;'>
              <a href='{url}'
                 style='display:inline-block;color:#b0b0b0;font-family:Arial,sans-serif;
                         font-size:14px;font-weight:600;text-decoration:none;
                         padding:13px 40px;border-radius:10px;min-width:200px;
                         text-align:center;'>
                {label}
              </a>
            </td>
          </tr>
        </table>";

    private static string BuildInfoBox(string title, string content) => $@"
        <table role='presentation' width='100%' cellpadding='0' cellspacing='0'
               style='background-color:#1a1a1a;border-radius:10px;
                       border-left:4px solid #96f911;'>
          <tr>
            <td style='padding:18px 20px;'>
              <p style='margin:0 0 8px;color:#ffffff;font-family:Arial,sans-serif;
                         font-size:13px;font-weight:700;'>
                {title}
              </p>
              <p style='margin:0;color:#a0a0a0;font-family:Arial,sans-serif;
                         font-size:13px;line-height:1.7;'>
                {content}
              </p>
            </td>
          </tr>
        </table>";

    private static string BuildWarningBox(string content) => $@"
        <table role='presentation' width='100%' cellpadding='0' cellspacing='0'
               style='background-color:#1a1a1a;border-radius:10px;
                       border-left:4px solid #f59e0b;'>
          <tr>
            <td style='padding:16px 20px;'>
              <p style='margin:0;color:#fbbf24;font-family:Arial,sans-serif;
                         font-size:13px;line-height:1.7;'>
                {content}
              </p>
            </td>
          </tr>
        </table>";

    private static string BuildDetailRow(
        string label, string value, bool alt = false,
        bool isLast = false, string valueColor = "#ffffff") => $@"
        <tr>
          <td style='padding:12px 16px;
                      background-color:{(alt ? "#1a1a1a" : "#111111")};
                      color:#888888;font-family:Arial,sans-serif;font-size:13px;
                      width:35%;{(isLast ? "" : "border-bottom:1px solid #2a2a2a;")}'>
            {label}
          </td>
          <td style='padding:12px 16px;
                      background-color:{(alt ? "#1a1a1a" : "#111111")};
                      color:{valueColor};font-family:Arial,sans-serif;font-size:13px;
                      {(isLast ? "" : "border-bottom:1px solid #2a2a2a;")}
                      {(valueColor == "#96f911" ? "font-weight:700;" : "")}'>
            {value}
          </td>
        </tr>";

    private static string BuildDetailsTable(string rows) => $@"
        <table role='presentation' width='100%' cellpadding='0' cellspacing='0'
               style='border-radius:10px;overflow:hidden;border:1px solid #2a2a2a;'>
          {rows}
        </table>";

    // ══════════════════════════════════════════════════════════════════
    //  1. Admin Bulk Email
    // ══════════════════════════════════════════════════════════════════
    public async Task<ApiResponse<NotificationResultDto>> SendEmailAsync(
        SendEmailRequest request)
    {
        try
        {
            var result = new NotificationResultDto
            {
                TotalRecipients = request.Recipients.Count
            };

            if (request.SendToAllRegistered && !string.IsNullOrEmpty(request.EventId))
            {
                var registrations = await RegistrationService
                    .GetEventRegistrationsAsync(request.EventId, 1, int.MaxValue);

                if (registrations.Success)
                {
                    request.Recipients = registrations.Data!.Items
                        .Select(r => r.Email).ToList();
                    result.TotalRecipients = request.Recipients.Count;
                }
            }

            foreach (var recipient in request.Recipients)
            {
                try
                {
                    await SendEmailInternalAsync(recipient, request.Subject, request.Body);
                    result.SuccessCount++;
                }
                catch
                {
                    result.FailureCount++;
                    result.FailedRecipients.Add(recipient);
                }
            }

            result.Message =
                $"Sent {result.SuccessCount}/{result.TotalRecipients} emails";

            return ApiResponse<NotificationResultDto>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<NotificationResultDto>.ErrorResponse(
                $"Error sending emails: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  2. Registration Confirmation
    // ══════════════════════════════════════════════════════════════════
    public async Task<ApiResponse<bool>> SendRegistrationConfirmationAsync(
        string registrationId, string recipientEmail)
    {
        try
        {
            var registration = await RegistrationService
                .GetRegistrationByIdAsync(registrationId);

            if (!registration.Success || registration.Data == null)
                return ApiResponse<bool>.ErrorResponse("Registration not found", 404);

            var reg = registration.Data;
            var emailTo = string.IsNullOrEmpty(recipientEmail) ? reg.Email : recipientEmail;

            if (string.IsNullOrEmpty(emailTo))
                return ApiResponse<bool>.ErrorResponse("No email address found", 400);

            var qrData = $"{FrontendUrl}/checkin?registrationId={reg.Id}";
            var qrUrl = $"https://api.qrserver.com/v1/create-qr-code/" +
                         $"?size=200x200&data={Uri.EscapeDataString(qrData)}";

            var subject = $"Registration Confirmed - {reg.EventTitle}";
            var ticket = reg.Id.Split('-')[0].ToUpper();

            var detailRows =
                BuildDetailRow("Event", reg.EventTitle ?? "—", true) +
                BuildDetailRow("Date",
                    reg.EventDate.HasValue
                        ? reg.EventDate.Value.ToString("MMMM dd, yyyy")
                        : "—") +
                BuildDetailRow("Status", "Confirmed", true, true, "#96f911");

            var content = $@"
                {BuildHeader("&#10003;", "Registration Confirmed!", "You are all set for the event")}

                <tr>
                  <td style='background-color:#111111;padding:36px 40px 24px;'>
                    <p style='margin:0 0 8px;color:#ffffff;font-family:Arial,sans-serif;
                               font-size:17px;'>
                      Dear <strong style='color:#96f911;'>{reg.FullName}</strong>,
                    </p>
                    <p style='margin:0;color:#b0b0b0;font-family:Arial,sans-serif;
                               font-size:15px;line-height:1.8;'>
                      Your registration for
                      <strong style='color:#ffffff;'>{reg.EventTitle}</strong>
                      has been confirmed. Show the QR code below at the event for check-in.
                    </p>
                  </td>
                </tr>

                <!-- QR Code -->
                <tr>
                  <td style='background-color:#111111;padding:0 40px 28px;'>
                    <table role='presentation' width='100%' cellpadding='0' cellspacing='0'
                           style='background-color:#1a1a1a;border-radius:14px;
                                   border:1px solid #2a2a2a;'>
                      <tr>
                        <td align='center' style='padding:32px 24px;'>
                          <img src='{qrUrl}' alt='QR Code'
                               width='180' height='180'
                               style='display:block;border-radius:10px;
                                       border:4px solid #96f911;'/>
                          <p style='margin:16px 0 6px;color:#888888;
                                     font-family:Arial,sans-serif;font-size:11px;
                                     letter-spacing:2px;text-transform:uppercase;'>
                            Ticket Number
                          </p>
                          <p style='margin:0;color:#96f911;font-size:22px;
                                     font-weight:700;font-family:Courier New,monospace;
                                     letter-spacing:4px;'>
                            #{ticket}
                          </p>
                          <p style='margin:12px 0 0;color:#666666;
                                     font-family:Arial,sans-serif;font-size:12px;'>
                            Scan at the event entrance
                          </p>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>

                <!-- Details -->
                <tr>
                  <td style='background-color:#111111;padding:0 40px 28px;'>
                    {BuildDetailsTable(detailRows)}
                  </td>
                </tr>

                <!-- CTA -->
                <tr>
                  <td align='center' style='background-color:#111111;padding:0 40px 36px;'>
                    {BuildButton($"{FrontendUrl}/events/{reg.EventId}", "View Event Details")}
                  </td>
                </tr>

                {BuildFooter()}";

            var body = WrapEmail(
                $"Your registration for {reg.EventTitle} is confirmed.",
                content);

            await SendEmailInternalAsync(emailTo, subject, body);
            return ApiResponse<bool>.SuccessResponse(true, "Confirmation email sent");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse($"Error: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  3. Event Reminder
    // ══════════════════════════════════════════════════════════════════
    public async Task<ApiResponse<bool>> SendEventReminderAsync(
        string eventId, string recipientEmail)
    {
        try
        {
            var eventResponse = await EventService.GetEventByIdAsync(eventId);
            if (!eventResponse.Success)
                return ApiResponse<bool>.ErrorResponse("Event not found", 404);

            var evt = eventResponse.Data!;
            var subject = $"Reminder: {evt.Title} is Tomorrow!";

            var isOffline = evt.Type == Domain.Enums.EventType.Offline;
            var locationRow = isOffline
                ? BuildDetailRow("Location", evt.Location ?? "—", true, true)
                : BuildDetailRow("Format", "Online Event", true, true, "#96f911");

            var checklist = isOffline
                ? "&#8226; Save the event location<br/>&#8226; Prepare your QR code<br/>&#8226; Arrive 10 minutes early"
                : "&#8226; Check your internet<br/>&#8226; Test audio and camera<br/>&#8226; Keep meeting link ready";

            var detailRows =
                BuildDetailRow("Event", evt.Title, true) +
                BuildDetailRow("Date", evt.EventDate.ToString("MMMM dd, yyyy")) +
                BuildDetailRow("Time", evt.StartTime?.ToString() ?? "—", true) +
                locationRow;

            var content = $@"
                {BuildHeader("!", "Event Tomorrow!", $"Don't miss {evt.Title}")}

                <tr>
                  <td style='background-color:#111111;padding:36px 40px 24px;'>
                    <p style='margin:0 0 8px;color:#ffffff;font-family:Arial,sans-serif;
                               font-size:17px;'>
                      Hey there,
                    </p>
                    <p style='margin:0 0 24px;color:#b0b0b0;font-family:Arial,sans-serif;
                               font-size:15px;line-height:1.8;'>
                      This is a friendly reminder that
                      <strong style='color:#ffffff;'>{evt.Title}</strong>
                      is happening <strong style='color:#96f911;'>tomorrow</strong>.
                      Make sure you are all set!
                    </p>

                    <div style='margin-bottom:24px;'>
                      {BuildDetailsTable(detailRows)}
                    </div>

                    {BuildInfoBox("Quick Checklist", checklist)}
                  </td>
                </tr>

                <tr>
                  <td align='center' style='background-color:#111111;padding:24px 40px 36px;'>
                    {BuildButton($"{FrontendUrl}/events/{eventId}", "View Event Details")}
                  </td>
                </tr>

                {BuildFooter()}";

            var body = WrapEmail(
                $"Reminder: {evt.Title} is tomorrow, {evt.EventDate:MMMM dd}.",
                content);

            await SendEmailInternalAsync(recipientEmail, subject, body);
            return ApiResponse<bool>.SuccessResponse(true, "Reminder sent");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse($"Error: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  4. Meeting Link
    // ══════════════════════════════════════════════════════════════════
    public async Task<ApiResponse<bool>> SendMeetingLinkAsync(
        string eventId, string recipientEmail, string meetingLink)
    {
        try
        {
            var eventResponse = await EventService.GetEventByIdAsync(eventId);
            if (!eventResponse.Success)
                return ApiResponse<bool>.ErrorResponse("Event not found", 404);

            var evt = eventResponse.Data!;
            var subject = $"Meeting Link - {evt.Title}";

            var detailRows =
                BuildDetailRow("Event", evt.Title, true) +
                BuildDetailRow("Date", evt.EventDate.ToString("MMMM dd, yyyy")) +
                BuildDetailRow("Time", evt.StartTime?.ToString() ?? "—", true, true);

            var content = $@"
                {BuildHeader("&#9741;", "Meeting Link Ready!", evt.Title)}

                <tr>
                  <td style='background-color:#111111;padding:36px 40px 24px;'>
                    <p style='margin:0 0 24px;color:#b0b0b0;font-family:Arial,sans-serif;
                               font-size:15px;line-height:1.8;'>
                      Here is your exclusive link to join
                      <strong style='color:#ffffff;'>{evt.Title}</strong>.
                      Please keep this link confidential.
                    </p>

                    <!-- Meeting Link -->
                    <table role='presentation' width='100%' cellpadding='0' cellspacing='0'
                           style='background-color:#1a1a1a;border-radius:12px;
                                   border:1px solid #2a2a2a;border-left:4px solid #96f911;
                                   margin-bottom:24px;'>
                      <tr>
                        <td style='padding:20px 24px;'>
                          <p style='margin:0 0 8px;color:#888888;font-family:Arial,sans-serif;
                                     font-size:11px;letter-spacing:2px;text-transform:uppercase;'>
                            Meeting Link
                          </p>
                          <a href='{meetingLink}'
                             style='color:#96f911;font-family:Arial,sans-serif;
                                     font-size:14px;word-break:break-all;
                                     text-decoration:none;font-weight:600;'>
                            {meetingLink}
                          </a>
                        </td>
                      </tr>
                    </table>

                    <div style='margin-bottom:24px;'>
                      {BuildDetailsTable(detailRows)}
                    </div>

                    {BuildWarningBox("<strong>Confidential:</strong> This meeting link is personal. Do not share it with others.")}
                  </td>
                </tr>

                <tr>
                  <td align='center' style='background-color:#111111;padding:24px 40px 36px;'>
                    {BuildButton(meetingLink, "Join Meeting Now")}
                  </td>
                </tr>

                {BuildFooter()}";

            var body = WrapEmail(
                $"Your meeting link for {evt.Title} on {evt.EventDate:MMMM dd} is ready.",
                content);

            await SendEmailInternalAsync(recipientEmail, subject, body);
            return ApiResponse<bool>.SuccessResponse(true, "Meeting link sent");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse($"Error: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  5. Certificate Ready — Entry point
    // ══════════════════════════════════════════════════════════════════
    public async Task<ApiResponse<bool>> SendCertificateReadyAsync(
        string certificateId, string recipientEmail)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(recipientEmail))
                return ApiResponse<bool>.ErrorResponse("Recipient email required", 400);

            var certResponse = await CertificateService
                .GetCertificateByIdAsync(certificateId);

            if (!certResponse.Success || certResponse.Data == null)
                return ApiResponse<bool>.ErrorResponse("Certificate not found", 404);

            var cert = certResponse.Data;
            var verifyUrl = $"{FrontendUrl}/verify/{cert.VerificationCode}";
            var downloadUrl = $"{BaseUrl}/api/certificates/{cert.Id}/download";

            return await SendCertificateEmailAsync(
                recipientEmail, cert, downloadUrl, verifyUrl);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse($"Error: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  6. Certificate Email — HTML (private)
    // ══════════════════════════════════════════════════════════════════
    private async Task<ApiResponse<bool>> SendCertificateEmailAsync(
        string recipientEmail,
        CertificateDto cert,
        string downloadUrl,
        string verifyUrl)
    {
        try
        {
            var subject = $"Your Certificate is Ready - {cert.EventTitle}";

            var content = $@"
                {BuildHeader("&#10003;", "Certificate Ready!", "Congratulations on your achievement")}

                <tr>
                  <td style='background-color:#111111;padding:36px 40px 0;'>
                    <p style='margin:0 0 10px;color:#ffffff;font-family:Arial,sans-serif;
                               font-size:17px;'>
                      Dear <strong style='color:#96f911;'>{cert.AttendeeName}</strong>,
                    </p>
                    <p style='margin:0;color:#b0b0b0;font-family:Arial,sans-serif;
                               font-size:15px;line-height:1.8;'>
                      Your certificate of completion for
                      <strong style='color:#ffffff;'>{cert.EventTitle}</strong>
                      is now available. We are proud to recognize your dedication!
                    </p>
                  </td>
                </tr>

                <!-- Certificate Card -->
                <tr>
                  <td style='background-color:#111111;padding:28px 40px;'>
                    <table role='presentation' width='100%' cellpadding='0' cellspacing='0'
                           style='background-color:#ffffff;border-radius:14px;overflow:hidden;'>
                      <tr>
                        <td style='background-color:#96f911;height:6px;
                                    font-size:0;line-height:0;padding:0;'></td>
                      </tr>
                      <tr>
                        <td align='center' style='padding:32px 24px;'>
                          <p style='margin:0 0 6px;color:#999999;font-family:Arial,sans-serif;
                                     font-size:11px;letter-spacing:2px;text-transform:uppercase;'>
                            Certificate of Completion
                          </p>
                          <div style='width:40px;height:1px;background-color:#e5e5e5;
                                       margin:10px auto 16px;'></div>
                          <p style='margin:0 0 6px;color:#111111;font-family:Arial,sans-serif;
                                     font-size:26px;font-weight:800;line-height:1.3;'>
                            {cert.AttendeeName}
                          </p>
                          <p style='margin:0 0 20px;color:#666666;font-family:Arial,sans-serif;
                                     font-size:14px;'>
                            has successfully completed
                          </p>
                          <p style='margin:0 0 24px;color:#111111;font-family:Arial,sans-serif;
                                     font-size:16px;font-weight:700;'>
                            {cert.EventTitle}
                          </p>
                          <table role='presentation' border='0' cellpadding='0' cellspacing='0'
                                 align='center' style='margin:0 auto;'>
                            <tr>
                              <td style='background-color:#111111;border-radius:24px;
                                          padding:8px 20px;'>
                                <span style='color:#96f911;
                                              font-family:Courier New,monospace;
                                              font-size:13px;letter-spacing:3px;
                                              font-weight:700;'>
                                  {cert.VerificationCode}
                                </span>
                              </td>
                            </tr>
                          </table>
                          <p style='margin:12px 0 0;color:#aaaaaa;font-family:Arial,sans-serif;
                                     font-size:11px;letter-spacing:1px;'>
                            VERIFICATION CODE
                          </p>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>

                <!-- Buttons -->
                <tr>
                  <td align='center' style='background-color:#111111;padding:4px 40px 16px;'>
                    {BuildButton(verifyUrl, "Download Certificate")}
                  </td>
                </tr>
                <tr>

                <!-- Verification -->
                <tr>
                  <td style='background-color:#111111;padding:0 40px 36px;'>
                    {BuildInfoBox(
                        "Certificate Verification",
                        $"Anyone can verify the authenticity of this certificate at:<br/><a href='{verifyUrl}' style='color:#96f911;text-decoration:none;word-break:break-all;'>{verifyUrl}</a>")}
                  </td>
                </tr>

                {BuildFooter()}";

            var body = WrapEmail(
                $"Your certificate for {cert.EventTitle} is ready!",
                content);

            await SendEmailInternalAsync(recipientEmail, subject, body);
            return ApiResponse<bool>.SuccessResponse(true, "Certificate email sent");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse($"Error: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  7. Bulk Certificate Emails
    // ══════════════════════════════════════════════════════════════════
    public async Task<ApiResponse<NotificationResultDto>> SendAllCertificateEmailsAsync(
        string eventId)
    {
        try
        {
            var certsResponse = await CertificateService
                .GetEventCertificatesAsync(eventId);

            if (!certsResponse.Success ||
                certsResponse.Data == null ||
                !certsResponse.Data.Any())
            {
                return ApiResponse<NotificationResultDto>.ErrorResponse(
                    "No certificates found. Generate them first.", 404);
            }

            var certs = certsResponse.Data;
            var result = new NotificationResultDto
            {
                TotalRecipients = certs.Count
            };

            foreach (var cert in certs)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(cert.RegistrationId))
                    {
                        result.FailureCount++;
                        result.FailedRecipients.Add(
                            $"No registration ID: {cert.AttendeeName}");
                        await CertificateService.UpdateEmailStatusAsync(
                            cert.Id, "Failed");
                        continue;
                    }

                    var regResponse = await RegistrationService
                        .GetRegistrationByIdAsync(cert.RegistrationId);

                    if (!regResponse.Success || regResponse.Data == null)
                    {
                        result.FailureCount++;
                        result.FailedRecipients.Add(
                            $"Registration not found: {cert.AttendeeName}");
                        await CertificateService.UpdateEmailStatusAsync(
                            cert.Id, "Failed");
                        continue;
                    }

                    var email = regResponse.Data.Email;

                    if (string.IsNullOrWhiteSpace(email))
                    {
                        result.FailureCount++;
                        result.FailedRecipients.Add(
                            $"No email: {cert.AttendeeName}");
                        await CertificateService.UpdateEmailStatusAsync(
                            cert.Id, "Failed");
                        continue;
                    }

                    var sendResult = await SendCertificateReadyAsync(cert.Id, email);

                    await CertificateService.UpdateEmailStatusAsync(
                        cert.Id, sendResult.Success ? "Sent" : "Failed");

                    if (sendResult.Success)
                        result.SuccessCount++;
                    else
                    {
                        result.FailureCount++;
                        result.FailedRecipients.Add(
                            $"{cert.AttendeeName} ({email})");
                    }

                    await Task.Delay(600);
                }
                catch (Exception ex)
                {
                    result.FailureCount++;
                    result.FailedRecipients.Add(
                        $"{cert.AttendeeName}: {ex.Message}");

                    if (!string.IsNullOrEmpty(cert.Id))
                        await CertificateService.UpdateEmailStatusAsync(
                            cert.Id, "Failed");
                }
            }

            result.Message =
                $"Sent {result.SuccessCount}/{result.TotalRecipients} certificate emails";

            return ApiResponse<NotificationResultDto>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            return ApiResponse<NotificationResultDto>.ErrorResponse(
                $"Error: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  8. SMTP Core
    // ══════════════════════════════════════════════════════════════════
    private async Task SendEmailInternalAsync(string to, string subject, string body)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(
            _configuration["Email:FromName"] ?? "Jahez Platform",
            _configuration["Email:FromAddress"] ?? "noreply@jahez.com"));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;

        var builder = new BodyBuilder { HtmlBody = body };
        message.Body = builder.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(
            _configuration["Email:SmtpHost"] ?? "smtp.gmail.com",
            int.Parse(_configuration["Email:SmtpPort"] ?? "587"),
            MailKit.Security.SecureSocketOptions.StartTls);

        await client.AuthenticateAsync(
            _configuration["Email:Username"],
            _configuration["Email:Password"]);

        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}