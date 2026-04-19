using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Dashboard;

namespace Jahez.Application.Interfaces.Services;

/// Dashboard service interface
public interface IDashboardService
{
    /// Get dashboard statistics
    Task<ApiResponse<DashboardStatsDto>> GetDashboardStatsAsync();
}