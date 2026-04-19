using Jahez.Domain.Entities;
using Jahez.Domain.Enums;

namespace Jahez.Infrastructure.Mappers;

/// <summary>
/// Mapper for AgendaItem entity to/from Google Sheets rows
/// </summary>
public static class AgendaItemMapper
{
    public static List<object> ToSheetRow(AgendaItem entity)
    {
        return new List<object>
        {
            entity.Id,
            entity.EventId,
            entity.Type.ToString(),
            entity.Title,
            entity.Description,
            entity.DayNumber,
            entity.ActivityDate.ToString("yyyy-MM-dd"),
            entity.StartTime,
            entity.EndTime,
            entity.DurationMinutes,
            entity.Room ?? "",
            entity.Location ?? "",
            entity.SpeakerIdsJson,
            entity.Track ?? "",
            entity.DisplayOrder,
            entity.IsVisible,
            entity.Capacity?.ToString() ?? "",
            entity.RequiresRegistration,
            entity.Notes ?? "",
            entity.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            entity.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""
        };
    }

    public static AgendaItem FromSheetRow(List<object> row)
    {
        return new AgendaItem
        {
            Id = GetStringValue(row, 0),
            EventId = GetStringValue(row, 1),
            Type = Enum.Parse<ActivityType>(GetStringValue(row, 2, "Talk")),
            Title = GetStringValue(row, 3),
            Description = GetStringValue(row, 4),
            DayNumber = SafeParseInt(GetStringValue(row, 5, "1")),
            ActivityDate = DateTime.Parse(GetStringValue(row, 6)),
            StartTime = GetStringValue(row, 7),
            EndTime = GetStringValue(row, 8),
            DurationMinutes = int.Parse(GetStringValue(row, 9, "0")),
            Room = GetStringValue(row, 10),
            Location = GetStringValue(row, 11),
            SpeakerIdsJson = GetStringValue(row, 12, "[]"),
            Track = GetStringValue(row, 13),
            DisplayOrder = int.Parse(GetStringValue(row, 14, "0")),
            IsVisible = SafeParseBool(GetStringValue(row, 15, "true")),
            Capacity = string.IsNullOrEmpty(GetStringValue(row, 16))
                ? null
                : int.Parse(GetStringValue(row, 16)),
            RequiresRegistration = bool.Parse(GetStringValue(row, 17, "false")),
            Notes = GetStringValue(row, 18),
            CreatedAt = DateTime.Parse(GetStringValue(row, 19, DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"))),
            UpdatedAt = string.IsNullOrEmpty(GetStringValue(row, 20))
                ? null
                : DateTime.Parse(GetStringValue(row, 20))
        };
    }

    private static string GetStringValue(List<object> row, int index, string defaultValue = "")
    {
        if (row.Count <= index)
            return defaultValue;

        var value = row[index]?.ToString() ?? defaultValue;
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    private static bool SafeParseBool(string value)
    {
        value = value.Trim('"', '\'', ' ').ToUpperInvariant();
        return value == "TRUE" || value == "1" || value == "YES";
    }

    private static int SafeParseInt(string value)
    {
        value = value.Trim('"', '\'', ' ');
        return int.TryParse(value, out var result) ? result : 0;
    }

    private static DateTime SafeParseDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return DateTime.UtcNow;
        return DateTime.TryParse(value, out var result) ? result : DateTime.UtcNow;
    }
}