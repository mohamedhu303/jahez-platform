namespace Jahez.Application.DTOs.Speaker;

public class SpeakerDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string? LinkedInUrl { get; set; }
    public string? BehanceUrl { get; set; }  
    public string? GitHubUrl { get; set; }
    public string? WebsiteUrl { get; set; }
    public List<string> EventIds { get; set; } = new();
    public bool IsFeatured { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int EventCount => EventIds.Count;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}