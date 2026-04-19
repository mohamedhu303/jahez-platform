import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../shared/services/toast.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { JahezEvent } from '../../../core/models';

type ModalMode = 'create' | 'edit';

@Component({
  selector: 'app-events-management',
  standalone: true,
  imports: [CommonModule, DatePipe, FormsModule, ReactiveFormsModule, LoadingSpinnerComponent, IconComponent],
  templateUrl: './events-management.component.html',
  styleUrl: './events-management.component.scss',
})
export class EventsManagementComponent implements OnInit {
  private api   = inject(ApiService);
  private toast = inject(ToastService);
  private fb    = inject(FormBuilder);

  events     = signal<JahezEvent[]>([]);
  loading    = signal(true);
  saving     = signal(false);
  showModal  = signal(false);
  modalMode  = signal<ModalMode>('create');
  selectedId = signal<string | null>(null);
  deleteId   = signal<string | null>(null);

  form!: FormGroup;

  ngOnInit() {
    this.buildForm();
    this.loadEvents();
  }

  private buildForm() {
    this.form = this.fb.group({
      title:                ['', [Validators.required, Validators.minLength(5)]],
      description:          ['', Validators.required],
      type:                 ['Online', Validators.required],
      date:                 ['', Validators.required],
      endDate:              [''],
      isMultiDay:           [false],
      time:                 ['10:00', Validators.required],
      endTime:              [''],
      location:             [''],
      meetingLink:          [''],
      price:                [0, [Validators.required, Validators.min(0)]],
      capacity:             [50, [Validators.required, Validators.min(1)]],
      registrationDeadline: ['', Validators.required],
      bannerImageUrl:       ['https://images.unsplash.com/photo-1540575467063-178a50c2df87?w=800'],
      tags:                 [''],
      showAgenda:           [false],
      showMeeting:          [false],
      registrationOpen:     [true],
      status:               ['published'],
    });
  }

  private loadEvents() {
    this.loading.set(true);
    this.api.getAdminEvents().subscribe({
      next: (events) => { this.events.set(events); this.loading.set(false); },
      error: ()       => this.loading.set(false),
    });
  }

  openCreate() {
    this.form.reset({
      type: 'Online', price: 0, capacity: 50, isMultiDay: false,
      showAgenda: false, showMeeting: false, registrationOpen: false,
      status: 'draft', time: '10:00',
      bannerImageUrl: 'https://images.unsplash.com/photo-1540575467063-178a50c2df87?w=800',
    });
    this.modalMode.set('create');
    this.selectedId.set(null);
    this.showModal.set(true);
  }

  openEdit(event: JahezEvent) {
    const startDate = event.date
      ? new Date(event.date).toISOString().split('T')[0] : '';
    const endDate = (event as any).endDate
      ? new Date((event as any).endDate).toISOString().split('T')[0] : '';

    this.form.patchValue({
      ...event,
      date:      startDate,
      endDate:   endDate,
      isMultiDay: (event as any).isMultiDay ?? false,
      time:       event.time || '10:00',
      tags:       event.tags?.join(', ') ?? '',
    });
    this.modalMode.set('edit');
    this.selectedId.set(event.id);
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }

  calculateDays(): number {
    const start = this.form.get('date')?.value;
    const end   = this.form.get('endDate')?.value;
    if (!start || !end) return 1;
    const s    = new Date(start);
    const e    = new Date(end);
    if (isNaN(s.getTime()) || isNaN(e.getTime())) return 1;
    const diff = Math.ceil((e.getTime() - s.getTime()) / (1000 * 60 * 60 * 24)) + 1;
    return diff > 0 ? diff : 1;
  }

  onSubmit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.saving.set(true);
    const raw = this.form.value;

    if (raw.isMultiDay && !raw.endDate) {
      this.toast.warning('End Date is required for multi-day events');
      this.saving.set(false);
      return;
    }
    if (raw.isMultiDay && raw.endDate && raw.endDate < raw.date) {
      this.toast.warning('End Date must be after Start Date');
      this.saving.set(false);
      return;
    }

    if (this.modalMode() === 'create') {
      const payload = {
        title:                raw.title.trim(),
        description:          raw.description.trim(),
        type:                 raw.type === 'Offline' ? 1 : 0,
        eventDate:            new Date(raw.date).toISOString(),
        endDate:              raw.isMultiDay && raw.endDate ? new Date(raw.endDate).toISOString() : null,
        isMultiDay:           raw.isMultiDay || false,
        durationDays:         raw.isMultiDay ? this.calculateDays() : 1,
        startTime:            raw.time || '10:00',
        endTime:              raw.endTime || null,
        location:             raw.location?.trim() || null,
        meetingLink:          raw.meetingLink?.trim() || null,
        bannerImageUrl:       raw.bannerImageUrl?.trim() || '',
        price:                Number(raw.price || 0),
        capacity:             Number(raw.capacity || 50),
        registrationDeadline: raw.registrationDeadline
                                ? new Date(raw.registrationDeadline).toISOString()
                                : new Date(raw.date).toISOString(),
        showAgenda:           raw.showAgenda || false,
        showMeeting:          raw.showMeeting || false,
        registrationOpen:     raw.registrationOpen || false,
        tags:                 this.parseTags(raw.tags),
        speakerIds:           [],
      };
      this.api.createEvent(payload).subscribe({
        next: () => {
          this.toast.success('Event created!');
          this.saving.set(false);
          this.closeModal();
          this.loadEvents();
        },
        error: (err) => this.handleError(err),
      });
    } else {
      const payload: any = {
        title:                raw.title?.trim(),
        description:          raw.description?.trim(),
        type:                 raw.type === 'Offline' ? 1 : 0,
        eventDate:            raw.date ? new Date(raw.date).toISOString() : null,
        endDate:              raw.isMultiDay && raw.endDate ? new Date(raw.endDate).toISOString() : null,
        isMultiDay:           raw.isMultiDay || false,
        durationDays:         raw.isMultiDay ? this.calculateDays() : 1,
        startTime:            raw.time || null,
        endTime:              raw.endTime || null,
        location:             raw.location?.trim() || null,
        meetingLink:          raw.meetingLink?.trim() || null,
        bannerImageUrl:       raw.bannerImageUrl?.trim() || null,
        price:                Number(raw.price || 0),
        capacity:             Number(raw.capacity || 50),
        registrationDeadline: raw.registrationDeadline
                                ? new Date(raw.registrationDeadline).toISOString() : null,
        showAgenda:           raw.showAgenda,
        showMeeting:          raw.showMeeting,
        registrationOpen:     raw.registrationOpen,
        status:               this.getStatusEnum(raw.status),
        tags:                 this.parseTags(raw.tags),
        speakerIds:           [],
      };
      this.api.updateEvent(this.selectedId()!, payload).subscribe({
        next: () => {
          this.toast.success('Event updated!');
          this.saving.set(false);
          this.closeModal();
          this.loadEvents();
        },
        error: (err) => this.handleError(err),
      });
    }
  }

  confirmDelete(id: string) { this.deleteId.set(id); }
  cancelDelete()            { this.deleteId.set(null); }

  deleteEvent() {
    const id = this.deleteId();
    if (!id) return;
    this.api.deleteEvent(id).subscribe({
      next: () => {
        this.toast.success('Event deleted.');
        this.deleteId.set(null);
        this.loadEvents();
      },
      error: () => this.toast.error('Failed to delete event.'),
    });
  }

  toggleRegistration(event: JahezEvent) {
    this.api.toggleRegistration(event.id).subscribe({
      next: () => {
        this.toast.success(
          event.registrationOpen ? 'Registration closed.' : 'Registration opened!'
        );
        this.loadEvents();
      },
      error: () => this.toast.error('Failed to toggle registration.'),
    });
  }

  toggleMeeting(event: JahezEvent) {
    this.api.toggleMeeting(event.id).subscribe({
      next: () => {
        this.toast.success('Meeting link visibility updated.');
        this.loadEvents();
      },
      error: () => this.toast.error('Failed to update meeting visibility.'),
    });
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      published: 'badge-success', draft: 'badge-warning',
      completed: 'badge-info',   cancelled: 'badge-error',
    };
    return map[status] ?? 'badge-info';
  }

  isInvalid(name: string): boolean {
    const c = this.form.get(name)!;
    return c.invalid && (c.dirty || c.touched);
  }

  formatDateRange(event: any): string {
    if (!event.date) return '';
    const start = new Date(event.date);
    if (isNaN(start.getTime())) return '';
    if (event.isMultiDay && event.endDate) {
      const end = new Date(event.endDate);
      if (!isNaN(end.getTime())) {
        const s = start.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
        const e = end.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
        return `${s} → ${e}`;
      }
    }
    return start.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }

  private handleError(err: any) {
    let msg = 'Something went wrong.';
    if (err?.error?.message) {
      msg = err.error.message;
    } else if (err?.error?.errors) {
      const errors = err.error.errors;
      if (typeof errors === 'object') {
        msg = Object.entries(errors)
          .map(([key, val]) => `${key}: ${(val as string[]).join(', ')}`)
          .join('\n');
      }
    }
    this.toast.error(msg);
    this.saving.set(false);
  }

  private getStatusEnum(status: string): number {
    const map: Record<string, number> = {
      draft: 0, published: 1, completed: 2, cancelled: 3,
    };
    return map[status?.toLowerCase()] ?? 0;
  }

  private parseTags(tags: any): string[] {
    if (!tags) return [];
    if (Array.isArray(tags)) return tags;
    if (typeof tags === 'string') {
      return tags.split(',').map((t: string) => t.trim()).filter(Boolean);
    }
    return [];
  }
}