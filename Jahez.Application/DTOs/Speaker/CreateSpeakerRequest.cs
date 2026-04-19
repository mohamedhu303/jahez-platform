using System.ComponentModel.DataAnnotations;
namespace Jahez.Application.DTOs.Speaker;

public class CreateSpeakerRequest
{
    [Required(ErrorMessage = "Speaker name is required")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Title is required")]
    [StringLength(300, ErrorMessage = "Title cannot exceed 300 characters")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bio is required")]
    public string Bio { get; set; } = string.Empty;

    [Url(ErrorMessage = "Image URL must be valid")]
    public string? ImageUrl { get; set; }

    [Url(ErrorMessage = "LinkedIn URL must be valid")]
    public string? LinkedInUrl { get; set; }

    [Url(ErrorMessage = "Behance URL must be valid")]
    public string? BehanceUrl { get; set; }   

    [Url(ErrorMessage = "GitHub URL must be valid")]
    public string? GitHubUrl { get; set; }

    [Url(ErrorMessage = "Website URL must be valid")]
    public string? WebsiteUrl { get; set; }

    public List<string> EventIds { get; set; } = new();
    public bool IsFeatured { get; set; } = false;
    public int DisplayOrder { get; set; } = 0;
}