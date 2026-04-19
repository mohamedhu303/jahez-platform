import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/services/api.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { DashboardStats } from '../../../core/models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, DatePipe, RouterLink, LoadingSpinnerComponent, IconComponent],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent implements OnInit {
  private api = inject(ApiService);

  stats        = signal<DashboardStats | null>(null);
  recentEvents = signal<any[]>([]);
  loading      = signal(true);
  today        = new Date();
  statCards    = signal<any[]>([]);

  ngOnInit() { this.loadDashboard(); }

  private loadDashboard() {
    this.loading.set(true);

    this.api.getDashboardStats().subscribe({
      next: (data) => {
        this.stats.set(data);
        this.buildStatCards(data);
        this.loading.set(false);
      },
      error: () => {
        const mock: DashboardStats = {
          totalEvents: 1, totalRegistrations: 0, totalAttendees: 0,
          totalSpeakers: 0, publishedEvents: 0, draftEvents: 0,
          completedEvents: 0, upcomingEvents: 1, confirmedRegistrations: 0,
          pendingRegistrations: 0, cancelledRegistrations: 0,
          averageAttendanceRate: 0, featuredSpeakers: 0,
          totalVenue: 0, activeVenue: 0, totalTicketsSold: 0, totalTicketsRevenue: 0,
        };
        this.stats.set(mock);
        this.buildStatCards(mock);
        this.loading.set(false);
      },
    });

    this.api.getEvents().subscribe({
      next: (events) => this.recentEvents.set(events.slice(0, 5)),
    });
  }

  private buildStatCards(data: DashboardStats) {
    this.statCards.set([
      {
        label: 'Total Events',
        value: data.totalEvents,
        sub:   `${data.publishedEvents} published`,
        icon:  'calendar',
        color: 'blue',
        link:  '/admin/events',
      },
      {
        label: 'Registrations',
        value: data.totalRegistrations,
        sub:   `${data.confirmedRegistrations} confirmed`,
        icon:  'file-text',
        color: 'green',
        link:  '/admin/registrations',
      },
      {
        label: 'Attendees',
        value: data.totalAttendees,
        sub:   `${data.averageAttendanceRate}% attendance rate`,
        icon:  'check-circle',
        color: 'primary',
        link:  '/admin/attendance',
      },
      {
        label: 'Speakers',
        value: data.totalSpeakers,
        sub:   `${data.featuredSpeakers} featured`,
        icon:  'mic',
        color: 'yellow',
        link:  '/admin/speakers',
      },
    ]);
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      published: 'badge-success',
      draft:     'badge-warning',
      completed: 'badge-info',
      cancelled: 'badge-error',
    };
    return map[status] ?? 'badge-info';
  }
}