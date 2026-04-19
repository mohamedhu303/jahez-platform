using Jahez.Domain.Entities;

namespace Jahez.Infrastructure.Mappers;

public static class AttendanceMapper
{
    public static List<object> ToSheetRow(Attendance entity)
    {
        return new List<object>
        {
            entity.Id,
            entity.RegistrationId,
            entity.EventId,
            entity.CheckInTime.ToString("yyyy-MM-dd HH:mm:ss"),
            entity.CheckInMethod,
            entity.CheckedInBy ?? "",
            entity.CheckInLocation ?? "",
            entity.DeviceInfo ?? "",
            entity.IpAddress ?? "",
            entity.Notes ?? "",
            entity.IsValid,
            entity.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            entity.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""
        };
    }

    public static Attendance FromSheetRow(List<object> row)
    {
        return new Attendance
        {
            Id = GetStringValue(row, 0),
            RegistrationId = GetStringValue(row, 1),
            EventId = GetStringValue(row, 2),
            CheckInTime = DateTime.Parse(GetStringValue(row, 3, DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"))),
            CheckInMethod = GetStringValue(row, 4, "QR"),
            CheckedInBy = GetStringValue(row, 5),
            CheckInLocation = GetStringValue(row, 6),
            DeviceInfo = GetStringValue(row, 7),
            IpAddress = GetStringValue(row, 8),
            Notes = GetStringValue(row, 9),
            IsValid = bool.Parse(GetStringValue(row, 10, "true")),
            CreatedAt = DateTime.Parse(GetStringValue(row, 11, DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"))),
            UpdatedAt = string.IsNullOrEmpty(GetStringValue(row, 12))
                ? null
                : DateTime.Parse(GetStringValue(row, 12))
        };
    }

    private static string GetStringValue(List<object> row, int index, string defaultValue = "")
    {
        if (row.Count <= index)
            return defaultValue;

        var value = row[index]?.ToString() ?? defaultValue;
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }
}