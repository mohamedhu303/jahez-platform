using Jahez.Domain.Entities;

public static class SpeakerMapper
{
    public static List<object> ToSheetRow(Speaker entity)
    {
        return new List<object>
        {
            entity.Id,              // 0
            entity.Name,            // 1
            entity.Title,           // 2
            entity.Bio,             // 3
            entity.ImageUrl,        // 4
            entity.LinkedInUrl ?? "",  // 5
            entity.BehanceUrl ?? "",   // 6 ✅ بدل TwitterUrl
            entity.GitHubUrl ?? "",    // 7
            entity.WebsiteUrl ?? "",   // 8
            entity.EventIdsJson,       // 9
            entity.IsFeatured,         // 10
            entity.DisplayOrder,       // 11
            entity.IsActive,           // 12
            entity.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),        // 13
            entity.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""  // 14
        };
    }

    public static Speaker FromSheetRow(List<object> row)
    {
        return new Speaker
        {
            Id = GetStringValue(row, 0),
            Name = GetStringValue(row, 1),
            Title = GetStringValue(row, 2),
            Bio = GetStringValue(row, 3),
            ImageUrl = GetStringValue(row, 4),
            LinkedInUrl = GetStringValue(row, 5),
            BehanceUrl = GetStringValue(row, 6),  // ✅ بدل TwitterUrl
            GitHubUrl = GetStringValue(row, 7),
            WebsiteUrl = GetStringValue(row, 8),
            EventIdsJson = GetStringValue(row, 9, "[]"),
            IsFeatured = bool.Parse(GetStringValue(row, 10, "false")),
            DisplayOrder = int.Parse(GetStringValue(row, 11, "0")),
            IsActive = bool.Parse(GetStringValue(row, 12, "true")),
            CreatedAt = DateTime.Parse(GetStringValue(row, 13,
                            DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"))),
            UpdatedAt = string.IsNullOrEmpty(GetStringValue(row, 14))
                            ? null
                            : DateTime.Parse(GetStringValue(row, 14))
        };
    }

    private static string GetStringValue(List<object> row, int index, string defaultValue = "")
    {
        if (row.Count <= index) return defaultValue;
        var value = row[index]?.ToString() ?? defaultValue;
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }
}