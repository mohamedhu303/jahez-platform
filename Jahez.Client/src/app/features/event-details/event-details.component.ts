import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { LoadingSpinnerComponent } from '../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../shared/components/icon/icon.component';
import { JahezEvent, Speaker } from '../../core/models';

@Component({
  selector: 'app-event-details',
  standalone: true,
  imports: [CommonModule, DatePipe, RouterLink, LoadingSpinnerComponent, IconComponent],
  templateUrl: './event-details.component.html',
  styleUrl: './event-details.component.scss',
})
export class EventDetailsComponent implements OnInit {
  private api = inject(ApiService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  event = signal<JahezEvent | null>(null);
  agenda = signal<any[]>([]);
  speakers = signal<Speaker[]>([]);
  loading = signal(true);
  error = signal(false);
  linkCopied = signal(false);
  activeDay = signal(-1);
  speakerPopup = signal<any>(null);
  eventId = '';

  get isOnline() {
    return this.event()?.type === 'Online';
  }
  get isFree() {
    return (this.event()?.price ?? 0) === 0;
  }
  get canRegister() {
    return this.event()?.registrationOpen;
  }

  get isMultiDay(): boolean {
    return this.agendaDays.length > 1;
  }

  get agendaDays(): number[] {
    const days = new Set(this.agenda().map((item: any) => item.dayNumber || 1));
    return Array.from(days).sort((a, b) => a - b);
  }

  getDayDate(dayNumber: number): string {
    const item = this.agenda().find((i: any) => (i.dayNumber || 1) === dayNumber && i.activityDate);
    if (item?.activityDate) {
      const date = new Date(item.activityDate);
      if (!isNaN(date.getTime())) {
        return date.toLocaleDateString('en-US', {
          month: 'short',
          day: 'numeric',
        });
      }
    }
    const ev = this.event();
    if (!ev?.date) return '';
    const baseDate = new Date(ev.date);
    if (isNaN(baseDate.getTime())) return '';
    const dayDate = new Date(baseDate);
    dayDate.setDate(dayDate.getDate() + (dayNumber - 1));
    return dayDate.toLocaleDateString('en-US', {
      month: 'short',
      day: 'numeric',
    });
  }

  getDayFullDate(dayNumber: number): string {
    const item = this.agenda().find((i: any) => (i.dayNumber || 1) === dayNumber && i.activityDate);
    if (item?.activityDate) {
      const date = new Date(item.activityDate);
      if (!isNaN(date.getTime())) {
        return date.toLocaleDateString('en-US', {
          weekday: 'long',
          year: 'numeric',
          month: 'long',
          day: 'numeric',
        });
      }
    }
    const ev = this.event();
    if (!ev?.date) return '';
    const baseDate = new Date(ev.date);
    if (isNaN(baseDate.getTime())) return '';
    const dayDate = new Date(baseDate);
    dayDate.setDate(dayDate.getDate() + (dayNumber - 1));
    return dayDate.toLocaleDateString('en-US', {
      weekday: 'long',
      year: 'numeric',
      month: 'long',
      day: 'numeric',
    });
  }

  get displayedAgenda(): any[] {
    const isAll = this.activeDay() === -1;
    const items = isAll
      ? this.agenda()
      : this.agenda().filter((item: any) => (item.dayNumber || 1) === this.activeDay());
    return items
      .sort((a: any, b: any) => {
        const dayDiff = (a.dayNumber || 1) - (b.dayNumber || 1);
        if (dayDiff !== 0) return dayDiff;
        return (a.startTime || '').localeCompare(b.startTime || '');
      })
      .map((item: any) => ({
        ...item,
        isPast: this.isSessionPast(item),
        isNow: this.isSessionNow(item),
      }));
  }

  get groupedDisplayedAgenda(): { day: number; date: string; items: any[] }[] {
    const groups: Record<number, any[]> = {};
    for (const item of this.displayedAgenda) {
      const day = item.dayNumber || 1;
      if (!groups[day]) groups[day] = [];
      groups[day].push(item);
    }
    return Object.keys(groups)
      .map(Number)
      .sort((a, b) => a - b)
      .map((day) => ({
        day,
        date: this.getDayFullDate(day),
        items: groups[day],
      }));
  }

  get hasLiveSessions(): boolean {
    return this.agenda().some((item: any) => this.isSessionNow(item));
  }

  // ── Date Range ──────────────────────────────────
  formatEventDateRange(start: string | Date, end?: string | Date, durationDays?: number): string {
    if (!start) return '';

    const startDate = new Date(start);
    let endDate: Date | null = null;

    const daysCount = durationDays && durationDays > 1 ? durationDays : this.agendaDays.length;

    // تحديد تاريخ النهاية
    if (end) {
      endDate = new Date(end);
    } else if (daysCount > 1) {
      endDate = new Date(startDate);
      endDate.setDate(startDate.getDate() + daysCount - 1);
    }

    const startDay = startDate.getDate();
    const startMonth = startDate.toLocaleDateString('en-US', { month: 'short' });

    if (!endDate) {
      return `${startDay} ${startMonth}`; // مثال: 16 Apr
    }

    const endDay = endDate.getDate();
    const endMonth = endDate.toLocaleDateString('en-US', { month: 'short' });

    const sameMonth =
      startDate.getMonth() === endDate.getMonth() &&
      startDate.getFullYear() === endDate.getFullYear();

    if (sameMonth) {
      return `${startDay} - ${endDay} ${startMonth}`; // النتيجة: 16 - 18 Apr
    }

    return `${startDay} ${startMonth} - ${endDay} ${endMonth}`; // النتيجة: 28 Apr - 2 May
  }

  get isEventMultiDay(): boolean {
    const ev = this.event();
    if (!ev) return false;
    return ev.isMultiDay || (ev.durationDays && ev.durationDays > 1) || this.agendaDays.length > 1;
  }

  // ── Lifecycle ──────────────────────────────────
  ngOnInit() {
    this.eventId = this.route.snapshot.paramMap.get('id') ?? '';
    if (!this.eventId) {
      this.router.navigate(['/events']);
      return;
    }
    this.loadEvent();
    this.loadAgenda();
  }

  private loadEvent() {
    this.loading.set(true);
    this.api.getEvent(this.eventId).subscribe({
      next: (ev) => {
        console.log('EVENT DETAILS:', ev);
        this.event.set(ev);
        this.loading.set(false);
        this.loadEventSpeakers();
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
      },
    });
  }

  private loadAgenda() {
    this.api.getEventAgenda(this.eventId).subscribe({
      next: (items) => {
        this.api.getSpeakers().subscribe({
          next: (allSpeakers) => {
            const enriched = items.map((item: any) => ({
              ...item,
              speakers: (item.speakerIds || [])
                .map((id: string) => allSpeakers.find((s: any) => s.id === id))
                .filter(Boolean),
            }));
            this.agenda.set(enriched);
            if (this.agendaDays.length === 1) {
              this.activeDay.set(this.agendaDays[0]);
            } else {
              this.activeDay.set(-1);
            }
          },
          error: () => this.agenda.set(items),
        });
      },
    });
  }

  private loadEventSpeakers() {
    this.api.getSpeakers().subscribe({
      next: (all) => {
        const eventSpeakers = all.filter((s: any) => s.eventIds?.includes(this.eventId));
        this.speakers.set(eventSpeakers);
      },
    });
  }

  // ── Time Formatting ────────────────────────────
  formatTime(time: string | null | undefined): string {
    if (!time) return '';

    let cleanTime = time.toLowerCase().replace('am', '').replace('pm', '').trim();

    const parts = cleanTime.split(':');
    if (parts.length < 2) return time;

    let hours = parseInt(parts[0], 10);
    const mins = parts[1].substring(0, 2);

    if (isNaN(hours)) return time;

    const period = hours >= 12 ? 'PM' : 'AM';

    if (hours === 0) hours = 12;
    else if (hours > 12) hours -= 12;

    return `${hours}:${mins} ${period}`;
  }

  formatTimeRange(start: string, end: string): string {
    if (!start) return '';
    if (!end) return this.formatTime(start);

    const parseTime = (t: string) => {
      let clean = t.toLowerCase().replace('am', '').replace('pm', '').trim();
      const parts = clean.split(':');
      if (parts.length < 2) return null;
      let h = parseInt(parts[0], 10);
      const m = parts[1].substring(0, 2);
      if (isNaN(h)) return null;
      const p = h >= 12 ? 'PM' : 'AM';
      if (h === 0) h = 12;
      else if (h > 12) h -= 12;
      return { h, m, p };
    };

    const sParsed = parseTime(start);
    const eParsed = parseTime(end);

    if (!sParsed || !eParsed) {
      return `${this.formatTime(start)} — ${this.formatTime(end)}`;
    }

    if (sParsed.p === eParsed.p) {
      return `${sParsed.h}:${sParsed.m} — ${eParsed.h}:${eParsed.m} ${eParsed.p}`;
    }

    return `${sParsed.h}:${sParsed.m} ${sParsed.p} — ${eParsed.h}:${eParsed.m} ${eParsed.p}`;
  }

  // ── Session Helpers ────────────────────────────
  private getSessionDateTime(item: any, time: string): Date | null {
    if (!time) return null;
    const [h, m] = time.split(':').map(Number);
    if (isNaN(h) || isNaN(m)) return null;
    if (item.activityDate) {
      const date = new Date(item.activityDate);
      if (!isNaN(date.getTime())) {
        date.setHours(h, m, 0, 0);
        return date;
      }
    }
    const ev = this.event();
    if (ev?.date) {
      const baseDate = new Date(ev.date);
      if (!isNaN(baseDate.getTime())) {
        const date = new Date(baseDate);
        date.setDate(date.getDate() + (item.dayNumber || 1) - 1);
        date.setHours(h, m, 0, 0);
        return date;
      }
    }
    return null;
  }

  private isSessionPast(item: any): boolean {
    const end = this.getSessionDateTime(item, item.endTime);
    return end ? new Date() > end : false;
  }

  private isSessionNow(item: any): boolean {
    const start = this.getSessionDateTime(item, item.startTime);
    const end = this.getSessionDateTime(item, item.endTime);
    if (!start || !end) return false;
    const now = new Date();
    return now >= start && now <= end;
  }

  getItemCountForDay(day: number): number {
    return this.agenda().filter((item: any) => (item.dayNumber || 1) === day).length;
  }

  getAgendaTypeBadge(type: any): string {
    const map: Record<number, string> = {
      0: 'badge-primary',
      1: 'badge-info',
      2: 'badge-success',
      3: 'badge-warning',
      4: 'badge-secondary',
      5: 'badge-purple',
      6: 'badge-outline',
      7: 'badge-secondary',
    };
    return map[type] ?? 'badge-secondary';
  }

  getAgendaTypeLabel(type: any): string {
    const labels: Record<number, string> = {
      0: 'Session',
      1: 'Workshop',
      2: 'Keynote',
      3: 'Panel',
      4: 'Break',
      5: 'Networking',
      6: 'Registration',
      7: 'Other',
    };
    if (typeof type === 'number') return labels[type] ?? 'Other';
    return type ?? 'Other';
  }

  getSpeakerImage(speaker: any): string | null {
    if (!speaker) return null;
    const url =
      speaker.imageUrl ??
      speaker.photoUrl ??
      speaker.photo ??
      speaker.avatarUrl ??
      speaker.avatar ??
      speaker.profileImage ??
      speaker.image ??
      speaker.profileImageUrl ??
      null;
    if (!url || url.trim() === '') return null;
    return url;
  }

  showSpeakerPopup(speaker: any) {
    this.speakerPopup.set(speaker);
  }
  closeSpeakerPopup() {
    this.speakerPopup.set(null);
  }

  shareOn(platform: string) {
    const url = encodeURIComponent(window.location.href);
    const text = encodeURIComponent(`Check out this event: ${this.event()?.title} by Jahez!`);
    const urls: Record<string, string> = {
      facebook: `https://www.facebook.com/sharer/sharer.php?u=${url}`,
      linkedin: `https://www.linkedin.com/sharing/share-offsite/?url=${url}`,
      whatsapp: `https://wa.me/?text=${text}%20${url}`,
    };
    if (urls[platform]) {
      window.open(urls[platform], '_blank', 'width=600,height=400');
    }
  }

  copyLink() {
    navigator.clipboard.writeText(window.location.href).then(() => {
      this.linkCopied.set(true);
      setTimeout(() => this.linkCopied.set(false), 2500);
    });
  }

  goRegister() {
    this.router.navigate(['/register', this.eventId]);
  }

  formatPrice(price: number): string {
    return price === 0 ? 'Free' : `EGP ${price.toLocaleString()}`;
  }

  getStatusBadge(e: JahezEvent): { label: string; cls: string } {
    if (!e.registrationOpen) return { label: 'Registration Closed', cls: 'badge-error' };
    return { label: 'Registration Open', cls: 'badge-success' };
  }

  getEventDurationDays(ev: any): number {
    if (ev?.durationDays && ev.durationDays > 1) {
      return ev.durationDays;
    }

    if (ev?.date && ev?.endDate) {
      const start = new Date(ev.date);
      const end = new Date(ev.endDate);

      if (!isNaN(start.getTime()) && !isNaN(end.getTime())) {
        const diff = Math.ceil((end.getTime() - start.getTime()) / (1000 * 60 * 60 * 24)) + 1;

        return diff > 0 ? diff : 1;
      }
    }

    return 1;
  }
}
