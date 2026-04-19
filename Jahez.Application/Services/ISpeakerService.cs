using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Speaker;

namespace Jahez.Application.Interfaces.Services;

/// Service interface for Speaker operations
public interface ISpeakerService
{
    /// Get all active speakers
    Task<ApiResponse<List<SpeakerDto>>> GetAllSpeakersAsync();

    /// Get featured speakers (for homepage)
    Task<ApiResponse<List<SpeakerDto>>> GetFeaturedSpeakersAsync();

    /// Get speaker by ID
    Task<ApiResponse<SpeakerDto>> GetSpeakerByIdAsync(string speakerId);

    /// Get speakers for specific event
    Task<ApiResponse<List<SpeakerDto>>> GetEventSpeakersAsync(string eventId);

    /// Create new speaker (admin only)
    Task<ApiResponse<SpeakerDto>> CreateSpeakerAsync(CreateSpeakerRequest request);

    /// Update speaker (admin only)
    Task<ApiResponse<SpeakerDto>> UpdateSpeakerAsync(string speakerId, CreateSpeakerRequest request);

    /// Delete speaker (admin only)
    Task<ApiResponse<bool>> DeleteSpeakerAsync(string speakerId);

    /// Toggle featured status (admin only)
    Task<ApiResponse<bool>> ToggleFeaturedAsync(string speakerId);

    /// Assign speaker to event (admin only)
    Task<ApiResponse<bool>> AssignToEventAsync(string speakerId, string eventId);

    /// Remove speaker from event (admin only)
    Task<ApiResponse<bool>> RemoveFromEventAsync(string speakerId, string eventId);
}