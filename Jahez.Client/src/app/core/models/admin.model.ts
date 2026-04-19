export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  username: string;
}

export interface DashboardStats {
  // Events
  totalEvents:        number;
  publishedEvents:    number;
  draftEvents:        number;
  completedEvents:    number;
  upcomingEvents:     number;

  // Registrations
  totalRegistrations:     number;
  confirmedRegistrations: number;
  pendingRegistrations:   number;
  cancelledRegistrations: number; 
  paidRegistrations?:     number;

  // Attendance
  totalAttendees:        number;
  averageAttendanceRate: number;

  // Revenue
  totalRevenue?:         number;
  totalTicketsSold?:     number;
  totalTicketsRevenue?:  number;

  // Venues
  totalVenue?:  number;
  activeVenue?: number;

  // Speakers
  totalSpeakers:    number;
  featuredSpeakers: number;

  // Recent activity
  registrationsToday?:     number;
  registrationsThisWeek?:  number;
  registrationsThisMonth?: number;

  // Events by type
  onlineEvents?:  number;
  offlineEvents?: number;
}