using Jahez.Domain.Entities;

namespace Jahez.Infrastructure.Mappers;

public static class CertificateMapper
{
    // Column Index Reference:
    // 0  = Id
    // 1  = RegistrationId
    // 2  = EventId
    // 3  = AttendeeName
    // 4  = EventTitle
    // 5  = EventDate
    // 6  = VerificationCode
    // 7  = GeneratedAt
    // 8  = DownloadCount
    // 9  = VerificationCount
    // 10 = LastDownloadedAt
    // 11 = LastVerifiedAt
    // 12 = IsRevoked
    // 13 = RevocationReason
    // 14 = EmailStatus       ✅ جديد
    // 15 = EmailSentAt       ✅ جديد
    // 16 = CreatedAt
    // 17 = UpdatedAt

    public static List<object> ToSheetRow(Certificate entity)
    {
        return new List<object>
        {
            entity.Id,                                                          // 0
            entity.RegistrationId,                                             // 1
            entity.EventId,                                                    // 2
            entity.AttendeeName,                                               // 3
            entity.EventTitle,                                                 // 4
            entity.EventDate.ToString("yyyy-MM-dd"),                          // 5
            entity.VerificationCode,                                           // 6
            entity.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss"),               // 7
            entity.DownloadCount,                                              // 8
            entity.VerificationCount,                                          // 9
            entity.LastDownloadedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",   // 10
            entity.LastVerifiedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",     // 11
            entity.IsRevoked,                                                  // 12
            entity.RevocationReason ?? "",                                     // 13
            entity.EmailStatus,                                                // 14 ✅
            entity.EmailSentAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",        // 15 ✅
            entity.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),                 // 16
            entity.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""          // 17
        };
    }

    public static Certificate FromSheetRow(List<object> row)
    {
        return new Certificate
        {
            Id = GetStringValue(row, 0),
            RegistrationId = GetStringValue(row, 1),
            EventId = GetStringValue(row, 2),
            AttendeeName = GetStringValue(row, 3),
            EventTitle = GetStringValue(row, 4),
            EventDate = SafeParseDate(GetStringValue(row, 5)),
            VerificationCode = GetStringValue(row, 6),
            GeneratedAt = SafeParseDate(GetStringValue(row, 7)),
            DownloadCount = SafeParseInt(GetStringValue(row, 8, "0")),
            VerificationCount = SafeParseInt(GetStringValue(row, 9, "0")),
            LastDownloadedAt = SafeParseDateNullable(GetStringValue(row, 10)),
            LastVerifiedAt = SafeParseDateNullable(GetStringValue(row, 11)),
            IsRevoked = SafeParseBool(GetStringValue(row, 12, "false")),
            RevocationReason = GetStringValue(row, 13),
            EmailStatus = GetStringValue(row, 14, "None"),              // ✅
            EmailSentAt = SafeParseDateNullable(GetStringValue(row, 15)), // ✅
            CreatedAt = SafeParseDate(GetStringValue(row, 16)),
            UpdatedAt = SafeParseDateNullable(GetStringValue(row, 17))
        };
    }

    // ── Helpers ──────────────────────────────────

    private static string GetStringValue(
        List<object> row, int index, string defaultValue = "")
    {
        if (row.Count <= index) return defaultValue;
        var value = row[index]?.ToString()?.Trim() ?? defaultValue;
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    private static DateTime SafeParseDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return DateTime.UtcNow;
        return DateTime.TryParse(value, out var result) ? result : DateTime.UtcNow;
    }

    private static DateTime? SafeParseDateNullable(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return DateTime.TryParse(value, out var result) ? result : null;
    }

    private static bool SafeParseBool(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        return value.Trim().ToUpperInvariant() is "TRUE" or "1" or "YES";
    }

    private static int SafeParseInt(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0;
        return int.TryParse(value.Trim(), out var result) ? result : 0;
    }
}