namespace Jahez.Application.DTOs.Dashboard;

/// <summary>
/// Dashboard statistics DTO
/// </summary>
public class DashboardStatsDto
{
    // Events Statistics
    public int TotalEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int DraftEvents { get; set; }
    public int CompletedEvents { get; set; }
    public int UpcomingEvents { get; set; }

    // Registration Statistics
    public int TotalRegistrations { get; set; }
    public int ConfirmedRegistrations { get; set; }
    public int PendingRegistrations { get; set; }
    public int PaidRegistrations { get; set; }

    // Attendance Statistics
    public int TotalAttendees { get; set; }
    public double AverageAttendanceRate { get; set; }

    // Revenue Statistics
    public decimal TotalRevenue { get; set; }
    public int OnlineEvents { get; set; }
    public int OfflineEvents { get; set; }

    // Speaker Statistics
    public int TotalSpeakers { get; set; }
    public int FeaturedSpeakers { get; set; }

    // Recent Activity
    public int RegistrationsToday { get; set; }
    public int RegistrationsThisWeek { get; set; }
    public int RegistrationsThisMonth { get; set; }
}