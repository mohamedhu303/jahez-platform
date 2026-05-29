using Jahez.Application.DTOs.Agenda;
using Jahez.Application.DTOs.Common;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Entities;
using Jahez.Domain.Enums;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Jahez.Infrastructure.Services;

public class AgendaService : IAgendaService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly GoogleSheetsConfig _config;
    private readonly string _sheetName;
    private readonly IMemoryCache _cache;

    private const string CacheKey = "all_agenda_rows";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public AgendaService(
        IGoogleSheetsService sheetsService,
        IOptions<GoogleSheetsConfig> config,
        IMemoryCache cache)
    {
        _sheetsService = sheetsService;
        _config = config.Value;
        _sheetName = "Agenda";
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

    public async Task<ApiResponse<Dictionary<int, List<AgendaItemDto>>>> GetEventAgendaAsync(
        string eventId)
    {
        try
        {
            var rows = await GetCachedRowsAsync();
            var agendaItems = rows.Skip(1)
                .Select(r => AgendaItemMapper.FromSheetRow(r.ToList()))
                .Where(a => a.EventId == eventId && a.IsVisible)
                .OrderBy(a => a.DayNumber)
                .ThenBy(a => a.DisplayOrder)
                .ToList();

            var groupedByDay = agendaItems
                .GroupBy(a => a.DayNumber)
                .ToDictionary(g => g.Key, g => g.Select(MapToDto).ToList());

            return ApiResponse<Dictionary<int, List<AgendaItemDto>>>.SuccessResponse(
                groupedByDay, "Event agenda retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<Dictionary<int, List<AgendaItemDto>>>.ErrorResponse(
                $"Error retrieving agenda: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<List<AgendaItemDto>>> GetAgendaByDayAsync(
        string eventId, int dayNumber)
    {
        try
        {
            var rows = await GetCachedRowsAsync();
            var agendaItems = rows.Skip(1)
                .Select(r => AgendaItemMapper.FromSheetRow(r.ToList()))
                .Where(a => a.EventId == eventId && a.DayNumber == dayNumber && a.IsVisible)
                .OrderBy(a => a.DisplayOrder)
                .ToList();

            return ApiResponse<List<AgendaItemDto>>.SuccessResponse(
                agendaItems.Select(MapToDto).ToList(),
                $"Agenda for day {dayNumber} retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<List<AgendaItemDto>>.ErrorResponse(
                $"Error retrieving agenda: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<AgendaItemDto>> GetAgendaItemByIdAsync(string agendaItemId)
    {
        try
        {
            var rows = await GetCachedRowsAsync();
            var row = rows.Skip(1)
                .FirstOrDefault(r => r.Count > 0 && r[0]?.ToString() == agendaItemId);

            if (row == null)
                return ApiResponse<AgendaItemDto>.ErrorResponse("Agenda item not found", 404);

            var agendaItem = AgendaItemMapper.FromSheetRow(row.ToList());
            return ApiResponse<AgendaItemDto>.SuccessResponse(
                MapToDto(agendaItem), "Agenda item retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<AgendaItemDto>.ErrorResponse(
                $"Error retrieving agenda item: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<AgendaItemDto>> CreateAgendaItemAsync(
        CreateAgendaItemRequest request)
    {
        try
        {
            var agendaItem = new AgendaItem
            {
                Id = Guid.NewGuid().ToString(),
                EventId = request.EventId,
                Type = (ActivityType)request.Type,
                Title = request.Title,
                Description = request.Description,
                DayNumber = request.DayNumber,
                ActivityDate = request.ActivityDate,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                DurationMinutes = request.DurationMinutes,
                Room = request.Room,
                Location = request.Location,
                Track = request.Track,
                DisplayOrder = request.DisplayOrder,
                IsVisible = request.IsVisible,
                Capacity = request.Capacity,
                RequiresRegistration = request.RequiresRegistration,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow
            };

            agendaItem.SetSpeakerIds(request.SpeakerIds);

            var row = AgendaItemMapper.ToSheetRow(agendaItem);
            var success = await _sheetsService.AppendRowAsync(_sheetName, row);

            if (!success)
                return ApiResponse<AgendaItemDto>.ErrorResponse("Failed to create agenda item", 500);

            InvalidateCache();
            return ApiResponse<AgendaItemDto>.SuccessResponse(
                MapToDto(agendaItem), "Agenda item created successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<AgendaItemDto>.ErrorResponse(
                $"Error creating agenda item: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<AgendaItemDto>> UpdateAgendaItemAsync(
        string agendaItemId, CreateAgendaItemRequest request)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, agendaItemId);
            if (rowIndex == -1)
                return ApiResponse<AgendaItemDto>.ErrorResponse("Agenda item not found", 404);

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var agendaItem = AgendaItemMapper.FromSheetRow(row!);

            agendaItem.Type = (ActivityType)request.Type;
            agendaItem.Title = request.Title;
            agendaItem.Description = request.Description;
            agendaItem.DayNumber = request.DayNumber;
            agendaItem.ActivityDate = request.ActivityDate;
            agendaItem.StartTime = request.StartTime;
            agendaItem.EndTime = request.EndTime;
            agendaItem.DurationMinutes = request.DurationMinutes;
            agendaItem.Room = request.Room;
            agendaItem.Location = request.Location;
            agendaItem.Track = request.Track;
            agendaItem.DisplayOrder = request.DisplayOrder;
            agendaItem.IsVisible = request.IsVisible;
            agendaItem.Capacity = request.Capacity;
            agendaItem.RequiresRegistration = request.RequiresRegistration;
            agendaItem.Notes = request.Notes;
            agendaItem.UpdatedAt = DateTime.UtcNow;
            agendaItem.SetSpeakerIds(request.SpeakerIds);

            var updatedRow = AgendaItemMapper.ToSheetRow(agendaItem);
            await _sheetsService.UpdateRowAsync(_sheetName, rowIndex, updatedRow);

            InvalidateCache();
            return ApiResponse<AgendaItemDto>.SuccessResponse(
                MapToDto(agendaItem), "Agenda item updated successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<AgendaItemDto>.ErrorResponse(
                $"Error updating agenda item: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<bool>> DeleteAgendaItemAsync(string agendaItemId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, agendaItemId);
            if (rowIndex == -1)
                return ApiResponse<bool>.ErrorResponse("Agenda item not found", 404);

            var success = await _sheetsService.DeleteRowAsync(_sheetName, rowIndex);
            if (!success)
                return ApiResponse<bool>.ErrorResponse("Failed to delete agenda item", 500);

            InvalidateCache();
            return ApiResponse<bool>.SuccessResponse(true, "Agenda item deleted successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error deleting agenda item: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<bool>> ReorderAgendaItemsAsync(
        string eventId, Dictionary<string, int> newOrder)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync(_sheetName);
            var dataRows = rows.Skip(1).ToList();
            var updates = new Dictionary<int, List<object>>();

            for (int i = 0; i < dataRows.Count; i++)
            {
                var agendaItem = AgendaItemMapper.FromSheetRow(dataRows[i]);
                if (agendaItem.EventId == eventId && newOrder.ContainsKey(agendaItem.Id))
                {
                    agendaItem.DisplayOrder = newOrder[agendaItem.Id];
                    agendaItem.UpdatedAt = DateTime.UtcNow;
                    updates[i + 2] = AgendaItemMapper.ToSheetRow(agendaItem);
                }
            }

            if (updates.Any())
                await _sheetsService.BatchUpdateAsync(_sheetName, updates);

            InvalidateCache();
            return ApiResponse<bool>.SuccessResponse(true, "Agenda items reordered successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.ErrorResponse(
                $"Error reordering agenda items: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<AgendaItemDto>> DuplicateAgendaItemAsync(string agendaItemId)
    {
        try
        {
            var rowIndex = await _sheetsService.FindRowByIdAsync(_sheetName, agendaItemId);
            if (rowIndex == -1)
                return ApiResponse<AgendaItemDto>.ErrorResponse("Agenda item not found", 404);

            var row = await _sheetsService.GetRowAsync(_sheetName, rowIndex);
            var originalItem = AgendaItemMapper.FromSheetRow(row!);

            var duplicateItem = new AgendaItem
            {
                Id = Guid.NewGuid().ToString(),
                EventId = originalItem.EventId,
                Type = originalItem.Type,
                Title = $"{originalItem.Title} (Copy)",
                Description = originalItem.Description,
                DayNumber = originalItem.DayNumber,
                ActivityDate = originalItem.ActivityDate,
                StartTime = originalItem.StartTime,
                EndTime = originalItem.EndTime,
                DurationMinutes = originalItem.DurationMinutes,
                Room = originalItem.Room,
                Location = originalItem.Location,
                SpeakerIdsJson = originalItem.SpeakerIdsJson,
                Track = originalItem.Track,
                DisplayOrder = originalItem.DisplayOrder + 1,
                IsVisible = false,
                Capacity = originalItem.Capacity,
                RequiresRegistration = originalItem.RequiresRegistration,
                Notes = originalItem.Notes,
                CreatedAt = DateTime.UtcNow
            };

            var duplicateRow = AgendaItemMapper.ToSheetRow(duplicateItem);
            var success = await _sheetsService.AppendRowAsync(_sheetName, duplicateRow);

            if (!success)
                return ApiResponse<AgendaItemDto>.ErrorResponse("Failed to duplicate agenda item", 500);

            InvalidateCache();
            return ApiResponse<AgendaItemDto>.SuccessResponse(
                MapToDto(duplicateItem), "Agenda item duplicated successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<AgendaItemDto>.ErrorResponse(
                $"Error duplicating agenda item: {ex.Message}", 500);
        }
    }

    public async Task<ApiResponse<List<AgendaItemDto>>> GetAllAgendaItemsForAdminAsync(string eventId)
    {
        try
        {
            var rows = await GetCachedRowsAsync();
            var items = rows.Skip(1)
                .Select(r => AgendaItemMapper.FromSheetRow(r.ToList()))
                .Where(a => a.EventId == eventId)
                .OrderBy(a => a.DayNumber)
                .ThenBy(a => a.DisplayOrder)
                .Select(MapToDto)
                .ToList();

            return ApiResponse<List<AgendaItemDto>>.SuccessResponse(items, "OK");
        }
        catch (Exception ex)
        {
            return ApiResponse<List<AgendaItemDto>>.ErrorResponse(
                $"Error retrieving agenda: {ex.Message}", 500);
        }
    }

    private AgendaItemDto MapToDto(AgendaItem entity)
    {
        return new AgendaItemDto
        {
            Id = entity.Id,
            EventId = entity.EventId,
            Type = entity.Type,
            Title = entity.Title,
            Description = entity.Description,
            DayNumber = entity.DayNumber,
            ActivityDate = entity.ActivityDate,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            DurationMinutes = entity.DurationMinutes,
            Room = entity.Room,
            Location = entity.Location,
            SpeakerIds = entity.GetSpeakerIds(),
            Track = entity.Track,
            DisplayOrder = entity.DisplayOrder,
            IsVisible = entity.IsVisible,
            Capacity = entity.Capacity,
            RequiresRegistration = entity.RequiresRegistration
        };
    }
}