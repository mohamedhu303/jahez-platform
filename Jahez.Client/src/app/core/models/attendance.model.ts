export interface Attendance {
  id: string;
  registrationId: string;
  eventId: string;
  checkinTime: string;
  checkinStatus: 'checked-in' | 'checked-out';
  checkedBy: string;
  notes?: string;
}

export interface AttendanceStatistics {
  totalRegistered: number;
  totalCheckedIn: number;
  attendanceRate: number;
}