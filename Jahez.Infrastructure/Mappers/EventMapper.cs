using Jahez.Domain.Entities;
using Jahez.Domain.Enums;
using System.Globalization;
using System.Text.Json;

namespace Jahez.Infrastructure.Mappers;

public static class EventMapper
{
    // ══════════════════════════════════════════
    // Column Index Reference:
    // 0  = Id
    // 1  = Title
    // 2  = Description
    // 3  = Type
    // 4  = EventDate
    // 5  = StartTime
    // 6  = EndTime
    // 7  = Location
    // 8  = MeetingLink
    // 9  = BannerImageUrl
    // 10 = Price
    // 11 = Capacity
    // 12 = RegistrationDeadline
    // 13 = ShowAgenda
    // 14 = ShowMeeting
    // 15 = RegistrationOpen
    // 16 = Status
    // 17 = TagsJson
    // 18 = SpeakerIdsJson
    // 19 = IsMultiDay      
    // 20 = EndDate          
    // 21 = DurationDays     
    // 22 = CreatedAt
    // 23 = UpdatedAt
    // ══════════════════════════════════════════

    public static List<object> ToSheetRow(Event entity)
    {
        return new List<object>
        {
            entity.Id,                                                         // 0
            entity.Title,                                                      // 1
            entity.Description,                                                // 2
            entity.Type.ToString(),                                            // 3
            entity.EventDate.ToString("yyyy-MM-dd"),                          // 4
            entity.StartTime,                                                  // 5
            entity.EndTime ?? "",                                              // 6
            entity.Location ?? "",                                             // 7
            entity.MeetingLink ?? "",                                          // 8
            entity.BannerImageUrl,                                             // 9
            entity.Price,                                                      // 10
            entity.Capacity,                                                   // 11
            entity.RegistrationDeadline.ToString("yyyy-MM-dd HH:mm:ss"),      // 12
            entity.ShowAgenda,                                                 // 13
            entity.ShowMeeting,                                                // 14
            entity.RegistrationOpen,                                           // 15
            entity.Status.ToString(),                                          // 16
            entity.TagsJson,                                                   // 17
            entity.SpeakerIdsJson,                                             // 18
            entity.IsMultiDay,                                                 // 19 
            entity.EndDate?.ToString("yyyy-MM-dd") ?? "",                     // 20 
            entity.DurationDays,                                               // 21 
            entity.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),                 // 22
            entity.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""          // 23
        };
    }

    public static Event FromSheetRow(List<object> row)
    {
        return new Event
        {
            Id = GetStringValue(row, 0),
            Title = GetStringValue(row, 1),
            Description = GetStringValue(row, 2),
            Type = SafeParseEnum<EventType>(GetStringValue(row, 3, "Online")),
            EventDate = SafeParseDate(GetStringValue(row, 4)),
            StartTime = GetStringValue(row, 5),
            EndTime = GetStringValue(row, 6),
            Location = GetStringValue(row, 7),
            MeetingLink = GetStringValue(row, 8),
            BannerImageUrl = GetStringValue(row, 9),
            Price = SafeParseDecimal(GetStringValue(row, 10, "0")),
            Capacity = SafeParseInt(GetStringValue(row, 11, "0")),
            RegistrationDeadline = SafeParseDate(GetStringValue(row, 12)),
            ShowAgenda = SafeParseBool(GetStringValue(row, 13, "false")),
            ShowMeeting = SafeParseBool(GetStringValue(row, 14, "false")),
            RegistrationOpen = SafeParseBool(GetStringValue(row, 15, "true")),
            Status = SafeParseEnum<EventStatus>(GetStringValue(row, 16, "Draft")),
            TagsJson = GetStringValue(row, 17, "[]"),
            SpeakerIdsJson = GetStringValue(row, 18, "[]"),
            IsMultiDay = SafeParseBool(GetStringValue(row, 19, "false")),        // 
            EndDate = SafeParseDateNullable(GetStringValue(row, 20)),          // 
            DurationDays = SafeParseInt(GetStringValue(row, 21, "1")),             // 
            CreatedAt = SafeParseDate(GetStringValue(row, 22,
                                    DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"))),
            UpdatedAt = SafeParseDateNullable(GetStringValue(row, 23))
        };
    }

    // ══════════════════════════════════════════
    // SAFE PARSE HELPERS
    // ══════════════════════════════════════════

    private static string GetStringValue(List<object> row, int index, string defaultValue = "")
    {
        if (row.Count <= index)
            return defaultValue;

        var value = row[index]?.ToString()?.Trim() ?? defaultValue;
        value = value.Trim('"', '\'', ' ');
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    private static DateTime SafeParseDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return DateTime.UtcNow;

        value = value.Trim('"', '\'', ' ');

        string[] formats =
        {
            "yyyy-MM-dd",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-ddTHH:mm:ssZ",
            "MM/dd/yyyy",
            "dd/MM/yyyy",
            "M/d/yyyy",
            "d/M/yyyy",
            "MM/dd/yyyy HH:mm:ss",
            "dd/MM/yyyy HH:mm:ss",
            "yyyy-MM-dd h:mm:ss tt",
            "M/d/yyyy h:mm:ss tt",
            "d-MMM-yyyy",
            "MMM d, yyyy"
        };

        if (DateTime.TryParseExact(value, formats,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
            return result;

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var fallback))
            return fallback;

        if (DateTime.TryParse(value, out var lastResort))
            return lastResort;

        return DateTime.UtcNow;
    }

    private static DateTime? SafeParseDateNullable(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        value = value.Trim('"', '\'', ' ');

        if (string.IsNullOrWhiteSpace(value))
            return null;

        return SafeParseDate(value);
    }

    private static bool SafeParseBool(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        value = value.Trim('"', '\'', ' ').ToUpperInvariant();
        return value == "TRUE" || value == "1" || value == "YES" || value == "Y";
    }

    private static int SafeParseInt(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        value = value.Trim('"', '\'', ' ');
        return int.TryParse(value, out var result) ? result : 0;
    }

    private static decimal SafeParseDecimal(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        value = value.Trim('"', '\'', ' ');
        return decimal.TryParse(value, NumberStyles.Any,
            CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    private static T SafeParseEnum<T>(string value) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
            return default;

        value = value.Trim('"', '\'', ' ');
        return Enum.TryParse<T>(value, ignoreCase: true, out var result) ? result : default;
    }
}