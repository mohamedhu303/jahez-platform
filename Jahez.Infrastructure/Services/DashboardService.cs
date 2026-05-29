using Jahez.Application.DTOs.Common;
using Jahez.Application.DTOs.Dashboard;
using Jahez.Application.Interfaces.Services;
using Jahez.Domain.Enums;
using Jahez.Infrastructure.Configuration;
using Jahez.Infrastructure.Mappers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Jahez.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly IGoogleSheetsService _sheetsService;
    private readonly GoogleSheetsConfig _config;
    private readonly IMemoryCache _cache;

    private const string CacheKey = "dashboard_stats";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public DashboardService(
        IGoogleSheetsService sheetsService,
        IOptions<GoogleSheetsConfig> config,
        IMemoryCache cache)
    {
        _sheetsService = sheetsService;
        _config = config.Value;
        _cache = cache;
    }

    public async Task<ApiResponse<DashboardStatsDto>> GetDashboardStatsAsync()
    {
        try
        {
            if (_cache.TryGetValue(CacheKey, out DashboardStatsDto? cachedStats) && cachedStats != null)
            {
                return ApiResponse<DashboardStatsDto>.SuccessResponse(
                    cachedStats, "Dashboard statistics retrieved successfully");
            }

            var stats = new DashboardStatsDto();

            await CalculateEventStatsAsync(stats);
            await CalculateRegistrationStatsAsync(stats);
            await CalculateSpeakerStatsAsync(stats);
            await CalculateAttendanceStatsAsync(stats);

            _cache.Set(CacheKey, stats, CacheDuration);

            return ApiResponse<DashboardStatsDto>.SuccessResponse(
                stats, "Dashboard statistics retrieved successfully");
        }
        catch (Exception ex)
        {
            return ApiResponse<DashboardStatsDto>.ErrorResponse(
                $"Error retrieving dashboard stats: {ex.Message}", 500);
        }
    }

    private async Task CalculateEventStatsAsync(DashboardStatsDto stats)
    {
        var rows = await _sheetsService.ReadSheetAsync(_config.Sheets.Events);
        var dataRows = rows.Skip(1).ToList();
        if (!dataRows.Any()) return;

        var events = dataRows.Select(EventMapper.FromSheetRow).ToList();

        stats.TotalEvents = events.Count;
        stats.PublishedEvents = events.Count(e => e.Status == EventStatus.Published);
        stats.DraftEvents = events.Count(e => e.Status == EventStatus.Draft);
        stats.CompletedEvents = events.Count(e => e.Status == EventStatus.Completed);
        stats.UpcomingEvents = events.Count(e =>
            e.Status == EventStatus.Published &&
            e.EventDate >= DateTime.UtcNow.Date);
        stats.OnlineEvents = events.Count(e => e.Type == EventType.Online);
        stats.OfflineEvents = events.Count(e => e.Type == EventType.Offline);
    }

    private async Task CalculateRegistrationStatsAsync(DashboardStatsDto stats)
    {
        var rows = await _sheetsService.ReadSheetAsync(_config.Sheets.Registrations);
        var dataRows = rows.Skip(1).ToList();
        if (!dataRows.Any()) return;

        var registrations = dataRows.Select(RegistrationMapper.FromSheetRow).ToList();

        stats.TotalRegistrations = registrations.Count;
        stats.ConfirmedRegistrations = registrations.Count(r =>
            r.Status == RegistrationStatus.Confirmed ||
            r.Status == RegistrationStatus.Paid);
        stats.PendingRegistrations = registrations.Count(r =>
            r.Status == RegistrationStatus.Pending);
        stats.PaidRegistrations = registrations.Count(r => r.IsPaid);
        stats.TotalRevenue = 0;

        var today = DateTime.UtcNow.Date;
        stats.RegistrationsToday = registrations.Count(r =>
            r.RegistrationTime.Date == today);
        stats.RegistrationsThisWeek = registrations.Count(r =>
            r.RegistrationTime >= today.AddDays(-7));
        stats.RegistrationsThisMonth = registrations.Count(r =>
            r.RegistrationTime >= today.AddMonths(-1));
    }

    private async Task CalculateSpeakerStatsAsync(DashboardStatsDto stats)
    {
        var rows = await _sheetsService.ReadSheetAsync(_config.Sheets.Speakers);
        var dataRows = rows.Skip(1).ToList();
        if (!dataRows.Any()) return;

        var speakers = dataRows.Select(SpeakerMapper.FromSheetRow).ToList();

        stats.TotalSpeakers = speakers.Count(s => s.IsActive);
        stats.FeaturedSpeakers = speakers.Count(s => s.IsActive && s.IsFeatured);
    }

    private async Task CalculateAttendanceStatsAsync(DashboardStatsDto stats)
    {
        try
        {
            var rows = await _sheetsService.ReadSheetAsync("Attendance");
            var dataRows = rows.Skip(1).ToList();

            if (!dataRows.Any())
            {
                stats.TotalAttendees = 0;
                stats.AverageAttendanceRate = 0;
                return;
            }

            var attendances = dataRows.Select(AttendanceMapper.FromSheetRow).ToList();
            stats.TotalAttendees = attendances.Count(a => a.IsValid);

            if (stats.TotalRegistrations > 0)
            {
                stats.AverageAttendanceRate =
                    (double)stats.TotalAttendees / stats.TotalRegistrations * 100;
            }
        }
        catch
        {
            stats.TotalAttendees = 0;
            stats.AverageAttendanceRate = 0;
        }
    }
}