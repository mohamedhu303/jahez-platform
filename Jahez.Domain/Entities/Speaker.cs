public class Speaker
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
    public string EventIdsJson { get; set; } = "[]";
    public bool IsFeatured { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}