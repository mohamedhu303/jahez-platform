using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Speaker;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Entities;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Jahez.Infrastructure.Services;

/// <summary>
/// Speaker service implementation
/// Handles speaker management operations
/// </summary>
public class SpeakerService : ISpeakerService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly GoogleSheetsConfig _config;
    private readonly string _sheetName;

    public SpeakerService(
        IGoogleSheetsService sheetsService,
        IOptions<GoogleSheetsConfig> config)
    {
        _sheetsService = sheetsService;
        _config = config.Value;
        _sheetName = _config.Sheets.Speakers;
    }

    /// <summary>
    /// Get all active speakers
    /// </summary>
    public async Task<ApiResponse<List<SpeakerDto>>> GetAllSpeakersAsync()
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var speakers = dataRows
                .Select(SpeakerMapper.FromSheetRow)
                .Where(s => s.IsActive)
                .OrderBy(s => s.DisplayOrder)
                .ThenBy(s => s.Name)
                .ToList();

            var dtos = speakers.Select(MapToDto).ToList();

            return ApiResponse<List<SpeakerDto>>.SuccessResponse(
                dtos,
                "Speakers retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<List<SpeakerDto>>.ErrorResponse(
                $"Error retrieving speakers: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Get featured speakers (for homepage)
    /// </summary>
    public async Task<ApiResponse<List<SpeakerDto>>> GetFeaturedSpeakersAsync()
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var speakers = dataRows
                .Select(SpeakerMapper.FromSheetRow)
                .Where(s => s.IsActive && s.IsFeatured)
                .OrderBy(s => s.DisplayOrder)
                .ToList();

            var dtos = speakers.Select(MapToDto).ToList();

            return ApiResponse<List<SpeakerDto>>.SuccessResponse(
                dtos,
                "Featured speakers retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<List<SpeakerDto>>.ErrorResponse(
                $"Error retrieving featured speakers: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Get speaker by ID
    /// </summary>
    public async Task<ApiResponse<SpeakerDto>> GetSpeakerByIdAsync(string speakerId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);

            if (rowIndex == -1)
            {
                return ApiResponse<SpeakerDto>.ErrorResponse("Speaker not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);
            var dto = MapToDto(speaker);

            return ApiResponse<SpeakerDto>.SuccessResponse(
                dto,
                "Speaker retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<SpeakerDto>.ErrorResponse(
                $"Error retrieving speaker: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Get speakers for specific event
    /// </summary>
    public async Task<ApiResponse<List<SpeakerDto>>> GetEventSpeakersAsync(string eventId)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();

            var speakers = dataRows
                .Select(SpeakerMapper.FromSheetRow)
                .Where(s => s.IsActive)
                .ToList();

            // Filter speakers who have this eventId in their EventIdsJson
            var eventSpeakers = speakers.Where(s =>
            {
                var eventIds = JsonSerializer.Deserialize<List<string>>(s.EventIdsJson) ?? new List<string>();
                return eventIds.Contains(eventId);
            })
            .OrderBy(s => s.DisplayOrder)
            .ToList();

            var dtos = eventSpeakers.Select(MapToDto).ToList();

            return ApiResponse<List<SpeakerDto>>.SuccessResponse(
                dtos,
                "Event speakers retrieved successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<List<SpeakerDto>>.ErrorResponse(
                $"Error retrieving event speakers: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Create new speaker (admin only)
    /// </summary>
    public async Task<ApiResponse<SpeakerDto>> CreateSpeakerAsync(CreateSpeakerRequest request)
    {
        try
        {
            var speaker = new Speaker
            {
                Id = Guid.NewGuid().ToString(),
                Name = request.Name,
                Title = request.Title,
                Bio = request.Bio,
                ImageUrl = request.ImageUrl,
                LinkedInUrl = request.LinkedInUrl,
                BehanceUrl = request.BehanceUrl,
                GitHubUrl = request.GitHubUrl,
                WebsiteUrl = request.WebsiteUrl,
                EventIdsJson = JsonSerializer.Serialize(request.EventIds),
                IsFeatured = request.IsFeatured,
                DisplayOrder = request.DisplayOrder,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var row = SpeakerMapper.ToSheetRow(speaker);
            var success = await _sheetsService.AppendRowAsync(_sheetName, row);

            if (!success)
            {
                return ApiResponse<SpeakerDto>.ErrorResponse(
                    "Failed to create speaker",
                    500
                );
            }

            var dto = MapToDto(speaker);

            return ApiResponse<SpeakerDto>.SuccessResponse(
                dto,
                "Speaker created successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<SpeakerDto>.ErrorResponse(
                $"Error creating speaker: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Update speaker (admin only)
    /// </summary>
    public async Task<ApiResponse<SpeakerDto>> UpdateSpeakerAsync(
        string speakerId,
        CreateSpeakerRequest request)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);

            if (rowIndex == -1)
            {
                return ApiResponse<SpeakerDto>.ErrorResponse("Speaker not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);

            // Update fields
            speaker.Name = request.Name;
            speaker.Title = request.Title;
            speaker.Bio = request.Bio;
            speaker.ImageUrl = request.ImageUrl;
            speaker.LinkedInUrl = request.LinkedInUrl;
            speaker.BehanceUrl = request.BehanceUrl;
            speaker.GitHubUrl = request.GitHubUrl;
            speaker.WebsiteUrl = request.WebsiteUrl;
            speaker.EventIdsJson = JsonSerializer.Serialize(request.EventIds);
            speaker.IsFeatured = request.IsFeatured;
            speaker.DisplayOrder = request.DisplayOrder;
            speaker.UpdatedAt = DateTime.UtcNow;

            var updatedRow = SpeakerMapper.ToSheetRow(speaker);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            var dto = MapToDto(speaker);

            return ApiResponse<SpeakerDto>.SuccessResponse(
                dto,
                "Speaker updated successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<SpeakerDto>.ErrorResponse(
                $"Error updating speaker: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Delete speaker (admin only)
    /// </summary>
    public async Task<ApiResponse<bool>> DeleteSpeakerAsync(string speakerId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);

            if (rowIndex == -1)
            {
                return ApiResponse<bool>.ErrorResponse("Speaker not found", 404);
            }

            var success = await _sheetsService.DeleteRowAsync(_sheetName, rowIndex);

            if (!success)
            {
                return ApiResponse<bool>.ErrorResponse(
                    "Failed to delete speaker",
                    500
                );
            }

            return ApiResponse<bool>.SuccessResponse(
                true,
                "Speaker deleted successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error deleting speaker: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Toggle featured status (admin only)
    /// </summary>
    public async Task<ApiResponse<bool>> ToggleFeaturedAsync(string speakerId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);

            if (rowIndex == -1)
            {
                return ApiResponse<bool>.ErrorResponse("Speaker not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);

            speaker.IsFeatured = !speaker.IsFeatured;
            speaker.UpdatedAt = DateTime.UtcNow;

            var updatedRow = SpeakerMapper.ToSheetRow(speaker);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            return ApiResponse<bool>.SuccessResponse(
                true,
                $"Speaker {(speaker.IsFeatured ? "featured" : "unfeatured")} successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error toggling featured: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Assign speaker to event (admin only)
    /// </summary>
    public async Task<ApiResponse<bool>> AssignToEventAsync(string speakerId, string eventId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);

            if (rowIndex == -1)
            {
                return ApiResponse<bool>.ErrorResponse("Speaker not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);

            var eventIds = JsonSerializer.Deserialize<List<string>>(speaker.EventIdsJson) ?? new List<string>();

            // Add if not already assigned
            if (!eventIds.Contains(eventId))
            {
                eventIds.Add(eventId);
                speaker.EventIdsJson = JsonSerializer.Serialize(eventIds);
                speaker.UpdatedAt = DateTime.UtcNow;

                var updatedRow = SpeakerMapper.ToSheetRow(speaker);
                await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);
            }

            return ApiResponse<bool>.SuccessResponse(
                true,
                "Speaker assigned to event successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error assigning speaker: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Remove speaker from event (admin only)
    /// </summary>
    public async Task<ApiResponse<bool>> RemoveFromEventAsync(string speakerId, string eventId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);

            if (rowIndex == -1)
            {
                return ApiResponse<bool>.ErrorResponse("Speaker not found", 404);
            }

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);

            var eventIds = JsonSerializer.Deserialize<List<string>>(speaker.EventIdsJson) ?? new List<string>();

            // Remove if assigned
            if (eventIds.Contains(eventId))
            {
                eventIds.Remove(eventId);
                speaker.EventIdsJson = JsonSerializer.Serialize(eventIds);
                speaker.UpdatedAt = DateTime.UtcNow;

                var updatedRow = SpeakerMapper.ToSheetRow(speaker);
                await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);
            }

            return ApiResponse<bool>.SuccessResponse(
                true,
                "Speaker removed from event successfully"
            );
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error removing speaker: {ex.Message}",
                500
            );
        }
    }

    /// <summary>
    /// Map Speaker entity to DTO
    /// </summary>
    private SpeakerDto MapToDto(Speaker entity)
    {
        var eventIds = JsonSerializer.Deserialize<List<string>>(entity.EventIdsJson) ?? new List<string>();

        return new SpeakerDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Title = entity.Title,
            Bio = entity.Bio,
            ImageUrl = entity.ImageUrl,
            LinkedInUrl = entity.LinkedInUrl,
            BehanceUrl = entity.BehanceUrl,
            GitHubUrl = entity.GitHubUrl,
            WebsiteUrl = entity.WebsiteUrl,
            EventIds = eventIds,
            IsFeatured = entity.IsFeatured,
            DisplayOrder = entity.DisplayOrder,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}