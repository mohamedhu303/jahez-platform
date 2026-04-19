using Jahez.Application.DTOs.Agenda;
using Jahez.Application.DTOs.Common;

namespace Jahez.Application.Interfaces.Services;

/// <summary>
/// Service interface for Agenda operations
/// </summary>
public interface IAgendaService
{
    /// <summary>
    /// Get all agenda items for event (grouped by day)
    /// </summary>
    Task<ApiResponse<Dictionary<int, List<AgendaItemDto>>>> GetEventAgendaAsync(string eventId);

    /// <summary>
    /// Get agenda items for specific day
    /// </summary>
    Task<ApiResponse<List<AgendaItemDto>>> GetAgendaByDayAsync(string eventId, int dayNumber);

    /// <summary>
    /// Get agenda item by ID
    /// </summary>
    Task<ApiResponse<AgendaItemDto>> GetAgendaItemByIdAsync(string agendaItemId);

    /// <summary>
    /// Create agenda item
    /// </summary>
    Task<ApiResponse<AgendaItemDto>> CreateAgendaItemAsync(CreateAgendaItemRequest request);

    /// <summary>
    /// Update agenda item
    /// </summary>
    Task<ApiResponse<AgendaItemDto>> UpdateAgendaItemAsync(string agendaItemId, CreateAgendaItemRequest request);

    /// <summary>
    /// Delete agenda item
    /// </summary>
    Task<ApiResponse<bool>> DeleteAgendaItemAsync(string agendaItemId);

    /// <summary>
    /// Reorder agenda items
    /// </summary>
    Task<ApiResponse<bool>> ReorderAgendaItemsAsync(string eventId, Dictionary<string, int> newOrder);

    /// <summary>
    /// Duplicate agenda item
    /// </summary>
    Task<ApiResponse<AgendaItemDto>> DuplicateAgendaItemAsync(string agendaItemId);

    /// <summary>
    /// Get all agenda items for event (admin - includes hidden)
    /// </summary>
    Task<ApiResponse<List<AgendaItemDto>>> GetAllAgendaItemsForAdminAsync(string eventId);
}