using Jahez.Domain.Entities;
using Jahez.Domain.Enums;

namespace Jahez.Infrastructure.Mappers;

public static class RegistrationMapper
{
    // Column Index Reference:
    // 0  = Id
    // 1  = EventId
    // 2  = FirstName
    // 3  = LastName
    // 4  = Email
    // 5  = PhoneNumber
    // 6  = PromoCode
    // 7  = SelectedSession
    // 8  = Status
    // 9  = IsPaid
    // 10 = PaymentTransactionId
    // 11 = RegistrationTime
    // 12 = HasAttended
    // 13 = CheckInTime
    // 14 = Notes
    // 15 = Governorate
    // 16 = AttendeeType
    // 17 = University
    // 18 = Faculty
    // 19 = AcademicYear
    // 20 = LinkedInUrl
    // 21 = CreatedAt
    // 22 = UpdatedAt

    public static List<object> ToSheetRow(Registration entity)
    {
        return new List<object>
        {
            entity.Id,                                                         // 0
            entity.EventId,                                                    // 1
            entity.FirstName,                                                  // 2
            entity.LastName,                                                   // 3
            entity.Email,                                                      // 4
            entity.PhoneNumber,                                                // 5
            entity.PromoCode ?? "",                                            // 6
            entity.SelectedSession ?? "",                                      // 7
            entity.Status.ToString(),                                          // 8
            entity.IsPaid,                                                     // 9
            entity.PaymentTransactionId ?? "",                                 // 10
            entity.RegistrationTime.ToString("yyyy-MM-dd HH:mm:ss"),          // 11
            entity.HasAttended,                                                // 12
            entity.CheckInTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",        // 13
            entity.Notes ?? "",                                                // 14
            entity.Governorate ?? "",                                          // 15
            entity.AttendeeType ?? "",                                         // 16
            entity.University ?? "",                                           // 17
            entity.Faculty ?? "",                                              // 18
            entity.AcademicYear ?? "",                                         // 19
            entity.LinkedInUrl ?? "",                                          // 20
            entity.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),                 // 21
            entity.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""          // 22
        };
    }

    public static Registration FromSheetRow(List<object> row)
    {
        return new Registration
        {
            Id = GetStringValue(row, 0),
            EventId = GetStringValue(row, 1),
            FirstName = GetStringValue(row, 2),
            LastName = GetStringValue(row, 3),
            Email = GetStringValue(row, 4),
            PhoneNumber = GetStringValue(row, 5),
            PromoCode = GetStringValue(row, 6),
            SelectedSession = GetStringValue(row, 7),
            Status = SafeParseEnum<RegistrationStatus>(GetStringValue(row, 8, "Pending")),
            IsPaid = SafeParseBool(GetStringValue(row, 9, "false")),
            PaymentTransactionId = GetStringValue(row, 10),
            RegistrationTime = SafeParseDate(GetStringValue(row, 11)),
            HasAttended = SafeParseBool(GetStringValue(row, 12, "false")),   // ✅ 12
            CheckInTime = SafeParseDateNullable(GetStringValue(row, 13)),    // ✅ 13
            Notes = GetStringValue(row, 14),
            Governorate = GetStringValue(row, 15),                           // ✅ 15
            AttendeeType = GetStringValue(row, 16),                           // ✅ 16
            University = GetStringValue(row, 17),                           // ✅ 17
            Faculty = GetStringValue(row, 18),                           // ✅ 18
            AcademicYear = GetStringValue(row, 19),                           // ✅ 19
            LinkedInUrl = GetStringValue(row, 20),                           // ✅ 20
            CreatedAt = SafeParseDate(GetStringValue(row, 21)),            // ✅ 21
            UpdatedAt = SafeParseDateNullable(GetStringValue(row, 22))     // ✅ 22
        };
    }

    // ── Helpers ──────────────────────────────────────────

    private static string GetStringValue(List<object> row, int index, string defaultValue = "")
    {
        if (row.Count <= index) return defaultValue;
        var value = row[index]?.ToString()?.Trim() ?? defaultValue;
        value = value.Trim('"', '\'', ' ');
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
        value = value.Trim().ToUpperInvariant();
        return value == "TRUE" || value == "1" || value == "YES";
    }

    private static T SafeParseEnum<T>(string value) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value)) return default;
        return Enum.TryParse<T>(value, ignoreCase: true, out var result) ? result : default;
    }
}