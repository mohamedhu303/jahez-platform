import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private baseUrl = environment.apiUrl;

  // ── Normalize event fields ──
  private normalizeEvent(raw: any): any {
    if (!raw) return null;

    const startDate = raw.date ?? raw.eventDate ?? '';
    const endDate = raw.endDate ?? '';

    // ✅ حساب عدد الأيام
    let durationDays = raw.durationDays ?? 1;
    let isMultiDay = raw.isMultiDay ?? false;

    if (startDate && endDate) {
      const start = new Date(startDate);
      const end = new Date(endDate);
      if (!isNaN(start.getTime()) && !isNaN(end.getTime())) {
        const diff = Math.ceil((end.getTime() - start.getTime()) / (1000 * 60 * 60 * 24)) + 1;
        durationDays = diff > 0 ? diff : 1;
        isMultiDay = durationDays > 1;
      }
    }

    return {
      ...raw,
      date: startDate,
      endDate: endDate,
      time: raw.time ?? raw.startTime ?? '',
      type: raw.typeString ?? raw.type ?? 'Online',
      status: (raw.statusString ?? raw.status ?? 'draft').toString().toLowerCase(),
      bannerImageUrl: raw.bannerImageUrl ?? '',
      registrationOpen: raw.registrationOpen ?? false,
      showAgenda: raw.showAgenda ?? false,
      showMeeting: raw.showMeeting ?? false,
      tags: raw.tags ?? [],
      price: Number(raw.price ?? 0),
      capacity: Number(raw.capacity ?? 0),
      registrationCount: Number(raw.registeredCount ?? raw.registrationCount ?? 0),
      location: raw.location ?? '',
      meetingLink: raw.meetingLink ?? '',
      isMultiDay,
      durationDays,
    };
  }

  private extractList(res: any): any[] {
    // ✅ Handle paginated: { data: { items: [...] } }
    if (res?.data?.items && Array.isArray(res.data.items)) return res.data.items;
    // Handle: { data: [...] }
    if (Array.isArray(res?.data)) return res.data;
    // Handle: { items: [...] }
    if (res?.items && Array.isArray(res.items)) return res.items;
    // Handle: [...]
    if (Array.isArray(res)) return res;
    return [];
  }

  private extractOne(res: any): any {
    return res?.data ?? res?.event ?? res;
  }

  // ============ EVENTS ============

  getEvents(): Observable<any[]> {
    return this.http.get(`${this.baseUrl}/events`).pipe(
      map((res: any) => {
        if (res?.data?.items) return res.data.items.map((e: any) => this.normalizeEvent(e));
        if (Array.isArray(res?.data)) return res.data.map((e: any) => this.normalizeEvent(e));
        if (res?.items) return res.items.map((e: any) => this.normalizeEvent(e));
        if (Array.isArray(res)) return res.map((e: any) => this.normalizeEvent(e));
        return [];
      }),
    );
  }

  getAdminEvents(): Observable<any[]> {
    return this.http.get(`${this.baseUrl}/events/admin`).pipe(
      map((res: any) => {
        if (res?.data?.items) return res.data.items.map((e: any) => this.normalizeEvent(e));
        if (Array.isArray(res?.data)) return res.data.map((e: any) => this.normalizeEvent(e));
        if (res?.items) return res.items.map((e: any) => this.normalizeEvent(e));
        if (Array.isArray(res)) return res.map((e: any) => this.normalizeEvent(e));
        return [];
      }),
    );
  }

  getUpcomingEvents(): Observable<any[]> {
    return this.http.get(`${this.baseUrl}/events/upcoming`).pipe(
      map((res: any) => {
        if (res?.data?.items) return res.data.items.map((e: any) => this.normalizeEvent(e));
        if (Array.isArray(res?.data)) return res.data.map((e: any) => this.normalizeEvent(e));
        if (res?.data)
          return Array.isArray(res.data) ? res.data.map((e: any) => this.normalizeEvent(e)) : [];
        if (Array.isArray(res)) return res.map((e: any) => this.normalizeEvent(e));
        return [];
      }),
    );
  }

  getEvent(id: string): Observable<any> {
    return this.http
      .get(`${this.baseUrl}/events/${id}`)
      .pipe(map((res) => this.normalizeEvent(this.extractOne(res))));
  }

  createEvent(event: any): Observable<any> {
    return this.http.post(`${this.baseUrl}/events`, event);
  }

  updateEvent(id: string, event: any): Observable<any> {
    return this.http.put(`${this.baseUrl}/events/${id}`, event);
  }

  deleteEvent(id: string): Observable<any> {
    return this.http.delete(`${this.baseUrl}/events/${id}`);
  }

  toggleRegistration(id: string): Observable<any> {
    return this.http.patch(`${this.baseUrl}/events/${id}/toggle-registration`, {});
  }

  toggleMeeting(id: string): Observable<any> {
    return this.http.patch(`${this.baseUrl}/events/${id}/toggle-meeting`, {});
  }

  // ============ REGISTRATIONS ============

  submitRegistration(registration: any): Observable<any> {
    return this.http.post(`${this.baseUrl}/registrations`, registration);
  }

  getRegistration(id: string): Observable<any> {
    return this.http.get(`${this.baseUrl}/registrations/${id}`);
  }

  getEventRegistrations(eventId: string): Observable<any[]> {
    return this.http.get(`${this.baseUrl}/registrations/event/${eventId}?pageSize=10000`).pipe(
      map((res: any) => {
        // Handle: { data: { items: [...] } }
        if (res?.data?.items) return res.data.items;
        // Handle: { data: [...] }
        if (Array.isArray(res?.data)) return res.data;
        // Handle: { items: [...] }
        if (res?.items) return res.items;
        // Handle: [...]
        if (Array.isArray(res)) return res;
        return [];
      }),
    );
  }

  updateRegistrationStatus(id: string, status: string): Observable<any> {
    // Convert string to enum number
    const statusMap: Record<string, number> = {
      pending: 0,
      confirmed: 1,
      cancelled: 2,
      attended: 3,
    };

    return this.http.patch(`${this.baseUrl}/registrations/${id}/status`, {
      status: statusMap[status.toLowerCase()] ?? 0,
    });
  }

  exportRegistrations(eventId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/registrations/event/${eventId}/export`, {
      responseType: 'blob',
    });
  }

  // ============ SPEAKERS ============

  getSpeakers(): Observable<any[]> {
    return this.http.get(`${this.baseUrl}/speakers`).pipe(map((res) => this.extractList(res)));
  }

  getFeaturedSpeakers(): Observable<any[]> {
    return this.http
      .get(`${this.baseUrl}/speakers/featured`)
      .pipe(map((res) => this.extractList(res)));
  }

  getSpeaker(id: string): Observable<any> {
    return this.http.get(`${this.baseUrl}/speakers/${id}`).pipe(map((res) => this.extractOne(res)));
  }

  createSpeaker(speaker: any): Observable<any> {
    return this.http.post(`${this.baseUrl}/speakers`, speaker);
  }

  updateSpeaker(id: string, speaker: any): Observable<any> {
    return this.http.put(`${this.baseUrl}/speakers/${id}`, speaker);
  }

  deleteSpeaker(id: string): Observable<any> {
    return this.http.delete(`${this.baseUrl}/speakers/${id}`);
  }

  // ============ AGENDA ============

  // getEventAgenda — for public (visible only)
  getEventAgenda(eventId: string): Observable<any[]> {
    return this.http.get<any>(`${this.baseUrl}/agenda/event/${eventId}`).pipe(
      map((res) => {
        const data = res?.data;
        if (!data) return [];

        // Backend returns Dictionary<int, List<AgendaItemDto>>
        // Flatten all days into single array
        if (typeof data === 'object' && !Array.isArray(data)) {
          return Object.values(data).flat() as any[];
        }

        if (Array.isArray(data)) return data;
        return [];
      }),
    );
  }

  // getEventAgendaAdmin — for admin (includes hidden)
  getEventAgendaAdmin(eventId: string): Observable<any[]> {
    return this.http
      .get<any>(`${this.baseUrl}/agenda/event/${eventId}/admin`)
      .pipe(map((res) => this.extractList(res)));
  }

  // Fixed URLs — removed /api/ prefix
  createAgendaItem(payload: any): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/agenda`, payload);
  }

  updateAgendaItem(id: string, payload: any): Observable<any> {
    return this.http.put<any>(`${this.baseUrl}/agenda/${id}`, payload);
  }

  deleteAgendaItem(id: string): Observable<any> {
    return this.http.delete<any>(`${this.baseUrl}/agenda/${id}`);
  }

  // ============ CERTIFICATES ============

  verifyCertificate(code: string): Observable<any> {
    return this.http.get(`${this.baseUrl}/certificates/verify`, {
      params: new HttpParams().set('code', code),
    });
  }

  getCertificate(id: string): Observable<any> {
    return this.http.get(`${this.baseUrl}/certificates/${id}`);
  }

  downloadCertificate(id: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/certificates/${id}/download`, {
      responseType: 'blob',
    });
  }

  generateCertificate(registrationId: string): Observable<any> {
    return this.http.post(`${this.baseUrl}/certificates/generate/${registrationId}`, {});
  }

  batchGenerateCertificates(eventId: string): Observable<any> {
    return this.http.post(`${this.baseUrl}/certificates/event/${eventId}/batch-generate`, {});
  }

  // CERTIFICATES section
  getEventCertificates(eventId: string): Observable<any[]> {
    return this.http
      .get(`${this.baseUrl}/certificates/event/${eventId}`)
      .pipe(map((res) => this.extractList(res)));
  }

  sendCertificateEmail(certId: string) {
    return this.http.post<any>(`${this.baseUrl}/certificates/${certId}/send-email`, {});
  }

  sendAllCertificateEmails(eventId: string): Observable<any> {
    return this.http.post(`${this.baseUrl}/certificates/event/${eventId}/send-all-emails`, {});
  }

  // ============ ATTENDANCE ============

  checkin(data: any): Observable<any> {
    return this.http.post(`${this.baseUrl}/attendance/checkin`, data);
  }

  getEventAttendance(eventId: string): Observable<any[]> {
    return this.http
      .get(`${this.baseUrl}/attendance/event/${eventId}`)
      .pipe(map((res) => this.extractList(res)));
  }

  getAttendanceStatistics(eventId: string): Observable<any> {
    return this.http
      .get(`${this.baseUrl}/attendance/event/${eventId}/statistics`)
      .pipe(map((res) => this.extractOne(res)));
  }

  exportAttendance(eventId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/attendance/event/${eventId}/export`, {
      responseType: 'blob',
    });
  }

  // ============ ADMIN ============

  adminLogin(credentials: any): Observable<any> {
    return this.http.post(`${this.baseUrl}/admin/login`, credentials);
  }

  getDashboardStats(): Observable<any> {
    return this.http
      .get(`${this.baseUrl}/admin/dashboard/stats`)
      .pipe(map((res) => this.extractOne(res)));
  }

  // ============ NOTIFICATIONS ============

  sendRegistrationConfirmation(id: string): Observable<any> {
    return this.http.post(
      `${this.baseUrl}/notifications/email/registration-confirmation/${id}`,
      {},
    );
  }

  sendEventReminder(eventId: string): Observable<any> {
    return this.http.post(`${this.baseUrl}/notifications/email/event-reminder/${eventId}`, {});
  }

  sendEmail(data: any): Observable<any> {
    return this.http.post(`${this.baseUrl}/notifications/email/send`, data);
  }

  sendSms(data: any): Observable<any> {
    return this.http.post(`${this.baseUrl}/notifications/sms/send`, data);
  }
}
