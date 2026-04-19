using Jahez.Application.DTOs.Common;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Entities;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Options;
using QRCoder;
using Jahez.Application.DTOs.Certificate;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Jahez.Infrastructure.Services;

public class CertificateService : ICertificateService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly IRegistrationService _registrationService;
    private readonly IEventService _eventService;
    private readonly GoogleSheetsConfig _config;
    private readonly string _sheetName;
    private readonly string _baseUrl;
    private readonly string _attendanceSheetName = "Attendance";

    public CertificateService(
        IGoogleSheetsService sheetsService,
        IRegistrationService registrationService,
        IEventService eventService,
        IOptions<GoogleSheetsConfig> config,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        _sheetsService = sheetsService;
        _registrationService = registrationService;
        _eventService = eventService;
        _config = config.Value;
        _sheetName = _config.Sheets.Certificates;
        _baseUrl = configuration["AppSettings:BaseUrl"] ?? "https://jahez.com";
        QuestPDF.Settings.License = LicenseType.Community;
    }

    // ══════════════════════════════════════════════════════════
    // ✅ Helper — Check attendance from both sheets
    // ══════════════════════════════════════════════════════════
    private async Task<bool> IsAttendedAsync(string registrationId, bool hasAttendedFromDto)
    {
        // 1. لو Registration sheet قال TRUE — خلاص
        if (hasAttendedFromDto) return true;

        // 2. Fallback — بص على Attendance sheet
        try
        {
            var attendanceRows = await _sheetsService.ReadSheetAsync(_attendanceSheetName);

            return attendanceRows
                .Skip(1)
                .Any(r =>
                    r.Count > 1 &&
                    r[1]?.ToString() == registrationId &&
                    (r.Count <= 10 || r[10]?.ToString()?.ToUpper() == "TRUE")
                );
        }
        catch
        {
            return false;
        }
    }

    // ══════════════════════════════════════════════════════════
    // Generate certificate for attendee (admin only)
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<CertificateDto>> GenerateCertificateAsync(
        string registrationId)
    {
        try
        {
            var registrationResponse = await _registrationService
                .GetRegistrationByIdAsync(registrationId);

            if (!registrationResponse.Success)
            {
                return ApiResponse<CertificateDto>.ErrorResponse(
                    "Registration not found", 404);
            }

            var registration = registrationResponse.Data!;

            // ✅ تحقق من الحضور (Registration sheet + Attendance sheet)
            var attended = await IsAttendedAsync(registrationId, registration.HasAttended);

            if (!attended)
            {
                return ApiResponse<CertificateDto>.ErrorResponse(
                    "Certificate can only be generated for attendees", 400);
            }

            // تأكد مفيش certificate موجود
            var existing = await GetCertificateByRegistrationIdAsync(registrationId);
            if (existing.Success && existing.Data != null)
            {
                return ApiResponse<CertificateDto>.ErrorResponse(
                    "Certificate already exists for this registration", 400);
            }

            // جيب بيانات الإيفنت
            var eventResponse = await _eventService.GetEventByIdAsync(registration.EventId);
            if (!eventResponse.Success)
            {
                return ApiResponse<CertificateDto>.ErrorResponse("Event not found", 404);
            }

            var eventData = eventResponse.Data!;

            // إنشاء الـ Certificate
            var certificate = new Certificate
            {
                Id = Guid.NewGuid().ToString(),
                RegistrationId = registrationId,
                EventId = registration.EventId,
                AttendeeName = registration.FullName,
                EventTitle = eventData.Title,
                EventDate = eventData.EventDate,
                GeneratedAt = DateTime.UtcNow,
                DownloadCount = 0,
                VerificationCount = 0,
                IsRevoked = false,
                CreatedAt = DateTime.UtcNow
            };

            certificate.GenerateVerificationCode();

            var row = CertificateMapper.ToSheetRow(certificate);
            var success = await _sheetsService.AppendRowAsync(_sheetName, row);

            if (!success)
            {
                return ApiResponse<CertificateDto>.ErrorResponse(
                    "Failed to generate certificate", 500);
            }

            return ApiResponse<CertificateDto>.SuccessResponse(
                MapToDto(certificate), "Certificate generated successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<CertificateDto>.ErrorResponse(
                $"Error generating certificate: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Batch generate certificates for all attendees (admin only)
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<int>> BatchGenerateCertificatesAsync(string eventId)
    {
        try
        {
            var registrationsResponse = await _registrationService
                .GetEventRegistrationsAsync(eventId, 1, int.MaxValue);

            if (!registrationsResponse.Success)
            {
                return ApiResponse<int>.ErrorResponse(
                    registrationsResponse.Message,
                    registrationsResponse.StatusCode);
            }

            // ✅ جيب كل الـ RegistrationIds من Attendance sheet
            var checkedInIds = new HashSet<string>();
            try
            {
                var attendanceRows = await _sheetsService.ReadSheetAsync(_attendanceSheetName);
                foreach (var r in attendanceRows.Skip(1))
                {
                    if (r.Count > 1)
                    {
                        var regId = r[1]?.ToString() ?? "";
                        var isValid = r.Count > 10
                            ? r[10]?.ToString()?.ToUpper() == "TRUE"
                            : true;

                        if (!string.IsNullOrEmpty(regId) && isValid)
                            checkedInIds.Add(regId);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"[CertificateService] Failed to load Attendance sheet: {ex.Message}");
            }

            // ✅ فلتر الـ registrations اللي حضرت فعلاً
            var attendedRegistrations = registrationsResponse.Data!.Items
                .Where(r => r.HasAttended || checkedInIds.Contains(r.Id))
                .ToList();

            Console.WriteLine(
                $"[CertificateService] Total registrations: {registrationsResponse.Data.Items.Count}");
            Console.WriteLine(
                $"[CertificateService] Attended (HasAttended || Attendance sheet): {attendedRegistrations.Count}");

            int generatedCount = 0;

            foreach (var registration in attendedRegistrations)
            {
                var result = await GenerateCertificateAsync(registration.Id);

                if (result.Success)
                {
                    generatedCount++;
                    Console.WriteLine(
                        $"[CertificateService] ✅ Certificate generated for: {registration.FullName}");
                }
                else
                {
                    Console.WriteLine(
                        $"[CertificateService] ⚠️ Skipped {registration.FullName}: {result.Message}");
                }
            }

            return ApiResponse<int>.SuccessResponse(
                generatedCount,
                $"Generated {generatedCount} certificates successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<int>.ErrorResponse(
                $"Error batch generating certificates: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Verify certificate by code (public)
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<CertificateDto>> VerifyCertificateAsync(
        string verificationCode)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var certificate = dataRows
                .Select(CertificateMapper.FromSheetRow)
                .FirstOrDefault(c =>
                    c.VerificationCode == verificationCode && !c.IsRevoked);

            if (certificate == null)
            {
                return ApiResponse<CertificateDto>.ErrorResponse(
                    "Certificate not found or has been revoked", 404);
            }

            certificate.RecordVerification();
            await UpdateCertificateAsync(certificate);

            return ApiResponse<CertificateDto>.SuccessResponse(
                MapToDto(certificate), "Certificate verified successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<CertificateDto>.ErrorResponse(
                $"Error verifying certificate: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Get certificate by ID
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<CertificateDto>> GetCertificateByIdAsync(
        string certificateId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, certificateId);

            if (rowIndex == -1)
            {
                return ApiResponse<CertificateDto>.ErrorResponse(
                    "Certificate not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var certificate = CertificateMapper.FromSheetRow(row!);

            return ApiResponse<CertificateDto>.SuccessResponse(MapToDto(certificate));
        }
        catch (Exception ex)
        {
            return ApiResponse<CertificateDto>.ErrorResponse(
                $"Error retrieving certificate: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Get certificate by registration ID
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<CertificateDto>> GetCertificateByRegistrationIdAsync(
        string registrationId)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var certificate = dataRows
                .Select(CertificateMapper.FromSheetRow)
                .FirstOrDefault(c => c.RegistrationId == registrationId);

            if (certificate == null)
            {
                return ApiResponse<CertificateDto>.ErrorResponse(
                    "Certificate not found", 404);
            }

            return ApiResponse<CertificateDto>.SuccessResponse(MapToDto(certificate));
        }
        catch (Exception ex)
        {
            return ApiResponse<CertificateDto>.ErrorResponse(
                $"Error retrieving certificate: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Download certificate as PDF
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<byte[]>> DownloadCertificateAsync(string certificateId)
    {
        try
        {
            var certificateResponse = await GetCertificateByIdAsync(certificateId);

            if (!certificateResponse.Success)
            {
                return ApiResponse<byte[]>.ErrorResponse(
                    certificateResponse.Message, certificateResponse.StatusCode);
            }

            var certificate = certificateResponse.Data!;

            byte[] pdfBytes;
            try
            {
                pdfBytes = GenerateCertificatePdf(certificate);
            }
            catch (Exception pdfEx)
            {
                var innerMsg = pdfEx.InnerException?.Message ?? "No inner exception";
                var stackTrace = pdfEx.StackTrace ?? "";

                return ApiResponse<byte[]>.ErrorResponse(
                    $"PDF Error: {pdfEx.GetType().Name}: {pdfEx.Message} | " +
                    $"Inner: {innerMsg} | " +
                    $"Stack: {stackTrace[..Math.Min(500, stackTrace.Length)]}",
                    500);
            }

            // Update download count
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var cert = rows.Skip(1)
                .Select(CertificateMapper.FromSheetRow)
                .FirstOrDefault(c => c.Id == certificateId);

            if (cert != null)
            {
                cert.RecordDownload();
                await UpdateCertificateAsync(cert);
            }

            return ApiResponse<byte[]>.SuccessResponse(
                pdfBytes, "Certificate downloaded successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<byte[]>.ErrorResponse(
                $"Error: {ex.GetType().Name}: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Regenerate certificate (admin only)
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<CertificateDto>> RegenerateCertificateAsync(
        string certificateId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, certificateId);

            if (rowIndex == -1)
            {
                return ApiResponse<CertificateDto>.ErrorResponse(
                    "Certificate not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var certificate = CertificateMapper.FromSheetRow(row!);

            certificate.GenerateVerificationCode();
            certificate.GeneratedAt = DateTime.UtcNow;
            certificate.UpdatedAt = DateTime.UtcNow;

            var updatedRow = CertificateMapper.ToSheetRow(certificate);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            return ApiResponse<CertificateDto>.SuccessResponse(
                MapToDto(certificate), "Certificate regenerated successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<CertificateDto>.ErrorResponse(
                $"Error regenerating certificate: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Revoke certificate (admin only)
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<bool>> RevokeCertificateAsync(
        string certificateId, string reason)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, certificateId);

            if (rowIndex == -1)
            {
                return ApiResponse<bool>.ErrorResponse("Certificate not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var certificate = CertificateMapper.FromSheetRow(row!);

            certificate.IsRevoked = true;
            certificate.RevocationReason = reason;
            certificate.UpdatedAt = DateTime.UtcNow;

            var updatedRow = CertificateMapper.ToSheetRow(certificate);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            return ApiResponse<bool>.SuccessResponse(
                true, "Certificate revoked successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error revoking certificate: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Get all certificates for event (admin only)
    // ══════════════════════════════════════════════════════════
    public async Task<ApiResponse<List<CertificateDto>>> GetEventCertificatesAsync(
        string eventId)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var certificates = dataRows
                .Select(CertificateMapper.FromSheetRow)
                .Where(c => c.EventId == eventId)
                .OrderByDescending(c => c.GeneratedAt)
                .ToList();

            var dtos = certificates.Select(MapToDto).ToList();

            return ApiResponse<List<CertificateDto>>.SuccessResponse(
                dtos, "Event certificates retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<List<CertificateDto>>.ErrorResponse(
                $"Error retrieving certificates: {ex.Message}", 500);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Generate PDF certificate
    // ══════════════════════════════════════════════════════════
    private byte[] GenerateCertificatePdf(CertificateDto certificate)
    {
        var dateStr = certificate.EventDate != default
            ? certificate.EventDate.ToString("MMMM dd, yyyy")
            : "";

        byte[]? qrBytes = null;
        try
        {
            var verifyUrl = certificate.VerificationUrl
                ?? $"https://jahez.com/verify?code={certificate.VerificationCode}";
            var qrGenerator = new QRCodeGenerator();
            var qrData = qrGenerator.CreateQrCode(verifyUrl, QRCodeGenerator.ECCLevel.M);
            var qrCode = new PngByteQRCode(qrData);
            qrBytes = qrCode.GetGraphic(8);
        }
        catch { }

        var doc = QuestPDF.Fluent.Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(0);
                page.DefaultTextStyle(x => x.FontFamily("Arial"));

                page.Content()
                    .Background("#111111")
                    .Padding(40)
                    .Column(col =>
                    {
                        col.Spacing(0);

                        col.Item()
                            .Border(3)
                            .BorderColor("#96f911")
                            .Padding(30)
                            .Column(inner =>
                            {
                                inner.Spacing(0);

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingBottom(8)
                                    .Text("CERTIFICATE OF PARTICIPATION")
                                    .FontSize(26)
                                    .FontColor("#96f911")
                                    .Bold()
                                    .LetterSpacing(0.2f);

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingBottom(20)
                                    .Text("─────────────────────────────────────")
                                    .FontSize(10)
                                    .FontColor("#444444");

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingBottom(8)
                                    .Text("This is to certify that")
                                    .FontSize(13)
                                    .FontColor("#aaaaaa")
                                    .Italic();

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingBottom(15)
                                    .Text(certificate.AttendeeName ?? "Attendee")
                                    .FontSize(38)
                                    .FontColor("#ffffff")
                                    .Bold();

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingBottom(8)
                                    .Text("has successfully attended")
                                    .FontSize(13)
                                    .FontColor("#aaaaaa")
                                    .Italic();

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingBottom(8)
                                    .Text(certificate.EventTitle ?? "Event")
                                    .FontSize(22)
                                    .FontColor("#96f911")
                                    .Bold();

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingBottom(20)
                                    .Text($"Held on {dateStr}")
                                    .FontSize(12)
                                    .FontColor("#bbbbbb");

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingBottom(15)
                                    .Text("─────────────────────────────────────")
                                    .FontSize(10)
                                    .FontColor("#444444");

                                inner.Item().Row(row =>
                                {
                                    row.RelativeItem().AlignLeft().Column(sig =>
                                    {
                                        sig.Item()
                                            .PaddingTop(20)
                                            .Text("_____________________")
                                            .FontColor("#555555")
                                            .FontSize(12);
                                        sig.Item()
                                            .Text("Jahez Team")
                                            .FontColor("#aaaaaa")
                                            .FontSize(11);
                                    });

                                    if (qrBytes != null)
                                    {
                                        row.ConstantItem(90).AlignCenter().Column(qr =>
                                        {
                                            qr.Item()
                                                .Width(80)
                                                .Height(80)
                                                .Image(qrBytes);
                                            qr.Item()
                                                .AlignCenter()
                                                .PaddingTop(4)
                                                .Text("Scan to verify")
                                                .FontSize(8)
                                                .FontColor("#888888");
                                        });
                                    }

                                    row.RelativeItem().AlignRight().Column(code =>
                                    {
                                        code.Item()
                                            .PaddingTop(20)
                                            .Text("Verification Code:")
                                            .FontColor("#888888")
                                            .FontSize(10);
                                        code.Item()
                                            .Text(certificate.VerificationCode ?? "")
                                            .FontColor("#96f911")
                                            .FontSize(10)
                                            .Bold();
                                    });
                                });

                                inner.Item()
                                    .AlignCenter()
                                    .PaddingTop(15)
                                    .Text("Jahez Platform · Empowering Youth with Technology")
                                    .FontSize(9)
                                    .FontColor("#555555");
                            });
                    });
            });
        });

        return doc.GeneratePdf();
    }

    // ══════════════════════════════════════════════════════════
    // Update certificate in Google Sheets
    // ══════════════════════════════════════════════════════════
    private async Task UpdateCertificateAsync(Certificate certificate)
    {
        var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, certificate.Id);
        if (rowIndex != -1)
        {
            var updatedRow = CertificateMapper.ToSheetRow(certificate);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);
        }
    }

    // ══════════════════════════════════════════════════════════
    // Map Certificate entity to DTO
    // ══════════════════════════════════════════════════════════
    private CertificateDto MapToDto(Certificate entity)
    {
        var baseUrl = _baseUrl.TrimEnd('/');

        return new CertificateDto
        {
            Id = entity.Id,
            RegistrationId = entity.RegistrationId,
            EventId = entity.EventId,
            AttendeeName = entity.AttendeeName,
            EventTitle = entity.EventTitle,
            EventDate = entity.EventDate,
            VerificationCode = entity.VerificationCode,
            GeneratedAt = entity.GeneratedAt,
            DownloadCount = entity.DownloadCount,
            VerificationCount = entity.VerificationCount,
            IsRevoked = entity.IsRevoked,
            RevocationReason = entity.RevocationReason,
            EmailStatus = entity.EmailStatus,    
            EmailSentAt = entity.EmailSentAt,    
            VerificationUrl = $"{baseUrl}/verify?code={entity.VerificationCode}"
        };
    }

    /// <summary>
    /// Update email status (Sent / Failed) for certificate
    /// </summary>
    public async Task UpdateEmailStatusAsync(string certificateId, string status)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, certificateId);
            if (rowIndex == -1) return;

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            if (row == null) return;

            var certificate = CertificateMapper.FromSheetRow(row);

            if (status == "Sent")
                certificate.RecordEmailSent();
            else
                certificate.RecordEmailFailed();

            var updatedRow = CertificateMapper.ToSheetRow(certificate);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"[CertificateService] Failed to update email status: {ex.Message}");
        }
    }
}