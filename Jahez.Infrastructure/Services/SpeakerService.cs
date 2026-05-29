using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Speaker;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Entities;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Jahez.Infrastructure.Services;

public class SpeakerService : ISpeakerService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly GoogleSheetsConfig _config;
    private readonly string _sheetName;
    private readonly IMemoryCache _cache;

    private const string CacheKey = "all_speakers_rows";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public SpeakerService(
        IGoogleSheetsService sheetsService,
        IOptions<GoogleSheetsConfig> config,
        IMemoryCache cache)
    {
        _sheetsService = sheetsService;
        _config = config.Value;
        _sheetName = _config.Sheets.Speakers;
        _cache = cache;
    }

    private async Task<IList<IList<object>>> GetCachedRowsAsync()
    {
        if (!_cache.TryGetValue(CacheKey, out IList<IList<object>>? rows) || rows == null)
        {
            rows = (await _sheetsService.ReadSheetAsync(_sheetName))
                .Select(r => (IList<object>)r.ToList<object>())
                .ToList<IList<object>>();
            _cache.Set(CacheKey, rows, CacheDuration);
        }
        return rows;
    }

    private void InvalidateCache()
    {
        _cache.Remove(CacheKey);
    }

    public async Task<ApiResponse<List<SpeakerDto>>> GetAllSpeakersAsync()
    {
        try
        {
            var rows = await GetCachedRowsAsync();
            var speakers = rows.Skip(1)
                .Select(r => SpeakerMapper.FromSheetRow(r.ToList()))
                .Where(s => s.IsActive)
                .OrderBy(s => s.DisplayOrder)
                .ThenBy(s => s.Name)
                .ToList();

            return ApiResponse<List<SpeakerDto>>.SuccessResponse(
                speakers.Select(MapToDto).ToList(),
                "Speakers retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<List<SpeakerDto>>.ErrorResponse(
                $"Error retrieving speakers: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<List<SpeakerDto>>> GetFeaturedSpeakersAsync()
    {
        try
        {
            var rows = await GetCachedRowsAsync();
            var speakers = rows.Skip(1)
                .Select(r => SpeakerMapper.FromSheetRow(r.ToList()))
                .Where(s => s.IsActive && s.IsFeatured)
                .OrderBy(s => s.DisplayOrder)
                .ToList();

            return ApiResponse<List<SpeakerDto>>.SuccessResponse(
                speakers.Select(MapToDto).ToList(),
                "Featured speakers retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<List<SpeakerDto>>.ErrorResponse(
                $"Error retrieving featured speakers: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<SpeakerDto>> GetSpeakerByIdAsync(string speakerId)
    {
        try
        {
            var rows = await GetCachedRowsAsync();
            var row = rows.Skip(1)
                .FirstOrDefault(r => r.Count > 0 && r[0]?.ToString() == speakerId);

            if (row == null)
                return ApiResponse<SpeakerDto>.ErrorResponse("Speaker not found", 404);

            var speaker = SpeakerMapper.FromSheetRow(row.ToList());
            return ApiResponse<SpeakerDto>.SuccessResponse(
                MapToDto(speaker), "Speaker retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<SpeakerDto>.ErrorResponse(
                $"Error retrieving speaker: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<List<SpeakerDto>>> GetEventSpeakersAsync(string eventId)
    {
        try
        {
            var rows = await GetCachedRowsAsync();
            var speakers = rows.Skip(1)
                .Select(r => SpeakerMapper.FromSheetRow(r.ToList()))
                .Where(s => s.IsActive)
                .Where(s =>
                {
                    var eventIds = JsonSerializer.Deserialize<List<string>>(s.EventIdsJson)
                        ?? new List<string>();
                    return eventIds.Contains(eventId);
                })
                .OrderBy(s => s.DisplayOrder)
                .ToList();

            return ApiResponse<List<SpeakerDto>>.SuccessResponse(
                speakers.Select(MapToDto).ToList(),
                "Event speakers retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<List<SpeakerDto>>.ErrorResponse(
                $"Error retrieving event speakers: {ex.Message}", 500);
        }
    }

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
                return ApiResponse<SpeakerDto>.ErrorResponse("Failed to create speaker", 500);

            InvalidateCache();
            return ApiResponse<SpeakerDto>.SuccessResponse(
                MapToDto(speaker), "Speaker created successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<SpeakerDto>.ErrorResponse(
                $"Error creating speaker: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<SpeakerDto>> UpdateSpeakerAsync(
        string speakerId, CreateSpeakerRequest request)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);
            if (rowIndex == -1)
                return ApiResponse<SpeakerDto>.ErrorResponse("Speaker not found", 404);

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);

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

            InvalidateCache();
            return ApiResponse<SpeakerDto>.SuccessResponse(
                MapToDto(speaker), "Speaker updated successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<SpeakerDto>.ErrorResponse(
                $"Error updating speaker: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<bool>> DeleteSpeakerAsync(string speakerId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);
            if (rowIndex == -1)
                return ApiResponse<bool>.ErrorResponse("Speaker not found", 404);

            var success = await _sheetsService.DeleteRowAsync(_sheetName, rowIndex);
            if (!success)
                return ApiResponse<bool>.ErrorResponse("Failed to delete speaker", 500);

            InvalidateCache();
            return ApiResponse<bool>.SuccessResponse(true, "Speaker deleted successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error deleting speaker: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<bool>> ToggleFeaturedAsync(string speakerId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);
            if (rowIndex == -1)
                return ApiResponse<bool>.ErrorResponse("Speaker not found", 404);

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);

            speaker.IsFeatured = !speaker.IsFeatured;
            speaker.UpdatedAt = DateTime.UtcNow;

            var updatedRow = SpeakerMapper.ToSheetRow(speaker);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            InvalidateCache();
            return ApiResponse<bool>.SuccessResponse(
                true,
                $"Speaker {(speaker.IsFeatured ? "featured" : "unfeatured")} successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error toggling featured: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<bool>> AssignToEventAsync(string speakerId, string eventId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);
            if (rowIndex == -1)
                return ApiResponse<bool>.ErrorResponse("Speaker not found", 404);

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);

            var eventIds = JsonSerializer.Deserialize<List<string>>(speaker.EventIdsJson)
                ?? new List<string>();

            if (!eventIds.Contains(eventId))
            {
                eventIds.Add(eventId);
                speaker.EventIdsJson = JsonSerializer.Serialize(eventIds);
                speaker.UpdatedAt = DateTime.UtcNow;

                var updatedRow = SpeakerMapper.ToSheetRow(speaker);
                await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);
                InvalidateCache();
            }

            return ApiResponse<bool>.SuccessResponse(
                true, "Speaker assigned to event successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error assigning speaker: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<bool>> RemoveFromEventAsync(string speakerId, string eventId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, speakerId);
            if (rowIndex == -1)
                return ApiResponse<bool>.ErrorResponse("Speaker not found", 404);

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var speaker = SpeakerMapper.FromSheetRow(row!);

            var eventIds = JsonSerializer.Deserialize<List<string>>(speaker.EventIdsJson)
                ?? new List<string>();

            if (eventIds.Contains(eventId))
            {
                eventIds.Remove(eventId);
                speaker.EventIdsJson = JsonSerializer.Serialize(eventIds);
                speaker.UpdatedAt = DateTime.UtcNow;

                var updatedRow = SpeakerMapper.ToSheetRow(speaker);
                await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);
                InvalidateCache();
            }

            return ApiResponse<bool>.SuccessResponse(
                true, "Speaker removed from event successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error removing speaker: {ex.Message}", 500);
        }
    }

    private SpeakerDto MapToDto(Speaker entity)
    {
        var eventIds = JsonSerializer.Deserialize<List<string>>(entity.EventIdsJson)
            ?? new List<string>();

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