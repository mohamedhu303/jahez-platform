import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { LoadingSpinnerComponent } from '../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../shared/components/icon/icon.component';
import { JahezEvent } from '../../core/models';

type CheckinStep = 'search' | 'success' | 'error';

@Component({
  selector: 'app-checkin',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, LoadingSpinnerComponent, IconComponent],
  templateUrl: './checkin.component.html',
  styleUrl: './checkin.component.scss',
})
export class CheckinComponent implements OnInit {
  private api = inject(ApiService);
  private route = inject(ActivatedRoute);

  event = signal<JahezEvent | null>(null);
  registrations = signal<any[]>([]);
  searchQuery = signal('');
  step = signal<CheckinStep>('search');
  checkedInReg = signal<any>(null);
  loading = signal(true);
  checkingIn = signal(false);
  eventId = '';
  registrationId = '';

  filteredRegs = computed(() => {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q || q.length < 2) return [];

    return this.registrations().filter(
      (r) =>
        `${r.firstName} ${r.lastName}`.toLowerCase().includes(q) ||
        r.email?.toLowerCase().includes(q) ||
        r.phoneNumber?.includes(q)
    );
  });

  ngOnInit() {
    this.eventId = this.route.snapshot.queryParamMap.get('eventId') ?? '';
    this.registrationId = this.route.snapshot.queryParamMap.get('registrationId') ?? '';

    if (this.registrationId && !this.eventId) {
      this.handleQRCheckin();
      return;
    }

    if (this.eventId) {
      this.loadEvent();
      this.loadRegistrations();
    } else {
      this.loading.set(false);
    }
  }

  private handleQRCheckin() {
    this.loading.set(true);

    this.api.getRegistration(this.registrationId).subscribe({
      next: (reg) => {
        const data = reg?.data ?? reg;

        if (!data) {
          this.loading.set(false);
          this.step.set('error');
          return;
        }

        this.eventId = data.eventId;

        this.api.getEvent(this.eventId).subscribe({
          next: (ev) => {
            this.event.set(ev);
            this.loading.set(false);
            this.autoCheckin(data);
          },
          error: () => {
            this.loading.set(false);
            this.step.set('error');
          },
        });
      },
      error: () => {
        this.loading.set(false);
        this.step.set('error');
      },
    });
  }

  private autoCheckin(registration: any) {
    this.checkingIn.set(true);

    this.api.checkin({
      registrationId: registration.id,
      eventId: this.eventId,
      checkedBy: 'qr-checkin',
    }).subscribe({
      next: () => {
        this.checkedInReg.set(registration);
        this.checkingIn.set(false);
        this.step.set('success');
      },
      error: (err) => {
        this.checkingIn.set(false);
        if (
          err?.status === 409 ||
          err?.error?.message?.toLowerCase().includes('already')
        ) {
          this.checkedInReg.set(registration);
          this.step.set('success');
        } else {
          this.step.set('error');
        }
      },
    });
  }

  private loadEvent() {
    this.api.getEvent(this.eventId).subscribe({
      next: (ev) => {
        this.event.set(ev);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.step.set('error');
      },
    });
  }

  private loadRegistrations() {
    this.api.getEventRegistrations(this.eventId).subscribe({
      next: (data) => {
        this.registrations.set(
          data.filter(
            (r: any) =>
              r.statusString?.toLowerCase() !== 'cancelled' &&
              r.status !== 'cancelled'
          )
        );
      },
      error: () => {},
    });
  }

  checkin(registration: any) {
    this.checkingIn.set(true);

    this.api.checkin({
      registrationId: registration.id,
      eventId: this.eventId,
      checkedBy: 'manual-checkin',
    }).subscribe({
      next: () => {
        this.checkedInReg.set(registration);
        this.checkingIn.set(false);
        this.step.set('success');
        window.scrollTo({ top: 0, behavior: 'smooth' });
      },
      error: (err) => {
        this.checkingIn.set(false);
        if (
          err?.status === 409 ||
          err?.error?.message?.toLowerCase().includes('already')
        ) {
          this.checkedInReg.set(registration);
          this.step.set('success');
        } else {
          this.step.set('error');
        }
      },
    });
  }

  resetSearch() {
    this.searchQuery.set('');
    this.step.set('search');
    this.checkedInReg.set(null);
  }

  setSearch(v: string) {
    this.searchQuery.set(v);
  }

  formatTime(time: string | null | undefined): string {
    if (!time) return '';

    const cleanTime = time.toLowerCase().replace(/am/g, '').replace(/pm/g, '').trim();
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

  formatEventDateRange(
    start: string | Date,
    end?: string | Date,
    durationDays?: number
  ): string {
    if (!start) return '';

    const startDate = new Date(start);
    if (isNaN(startDate.getTime())) return '';

    let endDate: Date | null = null;

    if (end) {
      const parsedEnd = new Date(end);
      if (!isNaN(parsedEnd.getTime())) {
        endDate = parsedEnd;
      }
    } else if (durationDays && durationDays > 1) {
      endDate = new Date(startDate);
      endDate.setDate(startDate.getDate() + durationDays - 1);
    }

    const startDay = startDate.getDate();
    const startMonth = startDate.toLocaleDateString('en-US', { month: 'short' });

    if (!endDate) {
      return `${startDay} ${startMonth}`;
    }

    const endDay = endDate.getDate();
    const endMonth = endDate.toLocaleDateString('en-US', { month: 'short' });

    const sameMonth =
      startDate.getMonth() === endDate.getMonth() &&
      startDate.getFullYear() === endDate.getFullYear();

    if (sameMonth) {
      return `${startDay} - ${endDay} ${startMonth}`;
    }

    return `${startDay} ${startMonth} - ${endDay} ${endMonth}`;
  }
}