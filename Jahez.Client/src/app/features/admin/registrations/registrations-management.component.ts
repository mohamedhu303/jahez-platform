import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../shared/services/toast.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { Registration } from '../../../core/models';

@Component({
  selector: 'app-registrations-management',
  standalone: true,
  imports: [CommonModule, DatePipe, FormsModule, LoadingSpinnerComponent, IconComponent],
  templateUrl: './registrations-management.component.html',
  styleUrl: './registrations-management.component.scss',
})
export class RegistrationsManagementComponent implements OnInit {
  private api   = inject(ApiService);
  private toast = inject(ToastService);

  events        = signal<any[]>([]);
  registrations = signal<Registration[]>([]);
  loading       = signal(false);
  selectedEvent = signal('');
  searchQuery   = signal('');
  filterStatus  = signal('all');

  filtered = computed(() => {
    let list = this.registrations();
    const q  = this.searchQuery().toLowerCase().trim();

    if (q) {
      list = list.filter((r) =>
        r.firstName?.toLowerCase().includes(q)   ||
        r.lastName?.toLowerCase().includes(q)    ||
        r.email?.toLowerCase().includes(q)       ||
        r.phoneNumber?.toLowerCase().includes(q)
      );
    }

    if (this.filterStatus() !== 'all') {
      list = list.filter(
        (r) => r.statusString?.toLowerCase() === this.filterStatus()
      );
    }

    return list;
  });

  ngOnInit() { this.loadEvents(); }

  private loadEvents() {
    this.api.getEvents().subscribe({
      next: (data) => this.events.set(data),
      error: ()     => this.toast.error('Failed to load events.'),
    });
  }

  onEventChange(eventId: string) {
    this.selectedEvent.set(eventId);
    this.searchQuery.set('');
    this.filterStatus.set('all');

    if (!eventId) { this.registrations.set([]); return; }

    this.loading.set(true);
    this.api.getEventRegistrations(eventId).subscribe({
      next: (data) => { this.registrations.set(data as Registration[]); this.loading.set(false); },
      error: ()     => this.loading.set(false),
    });
  }

  updateStatus(reg: Registration, status: string) {
    this.api.updateRegistrationStatus(reg.id, status).subscribe({
      next: () => {
        this.toast.success('Status updated!');
        this.onEventChange(this.selectedEvent());
      },
      error: (err) => this.toast.error(err?.error?.message ?? 'Failed to update status.'),
    });
  }

  sendConfirmation(reg: Registration) {
    this.api.sendRegistrationConfirmation(reg.id).subscribe({
      next: ()    => this.toast.success(`Confirmation sent to ${reg.email}`),
      error: (err) => this.toast.error(err?.error?.message ?? 'Failed to send email.'),
    });
  }

  exportCSV() {
    const eventId = this.selectedEvent();
    if (!eventId) return;

    this.api.exportRegistrations(eventId).subscribe({
      next: (blob) => {
        const url  = URL.createObjectURL(blob);
        const a    = document.createElement('a');
        a.href     = url;
        a.download = `registrations-${eventId}.csv`;
        a.click();
        URL.revokeObjectURL(url);
        this.toast.success('Export downloaded!');
      },
      error: () => this.toast.error('Export failed.'),
    });
  }

  getStatusClass(statusString: string): string {
    const map: Record<string, string> = {
      confirmed: 'badge-success',
      pending:   'badge-warning',
      cancelled: 'badge-error',
      attended:  'badge-info',
    };
    return map[statusString?.toLowerCase()] ?? 'badge-info';
  }
}