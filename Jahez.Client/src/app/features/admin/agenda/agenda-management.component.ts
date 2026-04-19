import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe, SlicePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../shared/services/toast.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';

@Component({
  selector: 'app-agenda-management',
  standalone: true,
  imports: [CommonModule, DatePipe, SlicePipe, FormsModule, LoadingSpinnerComponent, IconComponent],
  templateUrl: './agenda-management.component.html',
  styleUrl: './agenda-management.component.scss',
})
export class AgendaManagementComponent implements OnInit {
  private api = inject(ApiService);
  private toast = inject(ToastService);

  events = signal<any[]>([]);
  agendaItems = signal<any[]>([]);
  allSpeakers = signal<any[]>([]);
  selectedEvent = signal('');
  loading = signal(false);
  saving = signal(false);
  searchQuery = signal('');
  showModal = signal(false);
  editingItem = signal<any>(null);

  speakerSearch = signal('');
  selectedSpeakers = signal<any[]>([]);

  form = signal<any>({
    eventId: '',
    type: 0,
    title: '',
    description: '',
    dayNumber: 1,
    activityDate: new Date().toISOString().split('T')[0],
    startTime: '',
    endTime: '',
    durationMinutes: 30,
    room: '',
    location: '',
    track: '',
    displayOrder: 0,
    isVisible: true,
    capacity: 0,
    requiresRegistration: false,
    speakerIds: [] as string[],
    notes: '',
  });

  agendaTypes = [
    { label: 'Session', value: 0 },
    { label: 'Workshop', value: 1 },
    { label: 'Keynote', value: 2 },
    { label: 'Panel', value: 3 },
    { label: 'Break', value: 4 },
    { label: 'Networking', value: 5 },
    { label: 'Registration', value: 6 },
    { label: 'Other', value: 7 },
  ];

  get filtered() {
    const q = this.searchQuery().toLowerCase();
    if (!q) return this.agendaItems();
    return this.agendaItems().filter(
      (item) =>
        item.title?.toLowerCase().includes(q) ||
        item.track?.toLowerCase().includes(q) ||
        item.room?.toLowerCase().includes(q),
    );
  }

  get groupedByDay(): Record<number, any[]> {
    const groups: Record<number, any[]> = {};
    for (const item of this.filtered) {
      const day = item.dayNumber || 1;
      if (!groups[day]) groups[day] = [];
      groups[day].push(item);
    }
    for (const day in groups) {
      groups[day].sort((a: any, b: any) => (a.startTime || '').localeCompare(b.startTime || ''));
    }
    return groups;
  }

  get dayNumbers(): number[] {
    return Object.keys(this.groupedByDay)
      .map(Number)
      .sort((a, b) => a - b);
  }

  get filteredSpeakers(): any[] {
    const search = this.speakerSearch().toLowerCase();
    const selected = this.selectedSpeakers().map((s) => s.id);
    return this.allSpeakers().filter(
      (s) =>
        !selected.includes(s.id) &&
        (s.name?.toLowerCase().includes(search) || s.title?.toLowerCase().includes(search)),
    );
  }

  ngOnInit() {
    this.api.getEvents().subscribe({
      next: (res) => this.events.set(Array.isArray(res) ? res : []),
    });
    this.api.getSpeakers().subscribe({
      next: (res) => this.allSpeakers.set(Array.isArray(res) ? res : []),
    });
  }

  onEventChange(eventId: string) {
    this.selectedEvent.set(eventId);
    this.searchQuery.set('');
    if (!eventId) {
      this.agendaItems.set([]);
      return;
    }
    this.loadAgenda(eventId);
  }

  private loadAgenda(eventId: string) {
    this.loading.set(true);
    this.api.getEventAgendaAdmin(eventId).subscribe({
      next: (items) => {
        const enriched = items.map((item: any) => ({
          ...item,
          speakers: (item.speakerIds || [])
            .map((id: string) => {
              const speaker = this.allSpeakers().find((s) => s.id === id);
              return speaker || null;
            })
            .filter(Boolean),
        }));
        this.agendaItems.set(enriched);
        this.loading.set(false);
      },
      error: () => {
        this.agendaItems.set([]);
        this.loading.set(false);
        this.toast.error('Failed to load agenda');
      },
    });
  }

  addSpeaker(speaker: any) {
    const current = this.selectedSpeakers();
    if (!current.find((s) => s.id === speaker.id)) {
      this.selectedSpeakers.set([...current, speaker]);
      this.form.set({ ...this.form(), speakerIds: [...this.form().speakerIds, speaker.id] });
    }
    this.speakerSearch.set('');
  }

  removeSpeaker(speakerId: string) {
    this.selectedSpeakers.set(this.selectedSpeakers().filter((s) => s.id !== speakerId));
    this.form.set({
      ...this.form(),
      speakerIds: this.form().speakerIds.filter((id: string) => id !== speakerId),
    });
  }

  openAddModal() {
    this.editingItem.set(null);
    this.selectedSpeakers.set([]);
    this.speakerSearch.set('');
    this.form.set({
      eventId: this.selectedEvent(),
      type: 0,
      title: '',
      description: '',
      dayNumber: 1,
      activityDate: new Date().toISOString().split('T')[0],
      startTime: '',
      endTime: '',
      durationMinutes: 30,
      room: '',
      location: '',
      track: '',
      displayOrder: this.agendaItems().length + 1,
      isVisible: true,
      capacity: 0,
      requiresRegistration: false,
      speakerIds: [],
      notes: '',
    });
    this.showModal.set(true);
  }

  openEditModal(item: any) {
    this.editingItem.set(item);
    this.speakerSearch.set('');
    const speakers = (item.speakerIds || [])
      .map((id: string) => this.allSpeakers().find((s) => s.id === id))
      .filter(Boolean);
    this.selectedSpeakers.set(speakers);
    this.form.set({
      eventId: item.eventId,
      type: typeof item.type === 'number' ? item.type : this.getTypeValue(item.type),
      title: item.title ?? '',
      description: item.description ?? '',
      dayNumber: item.dayNumber ?? 1,
      activityDate: item.activityDate
        ? new Date(item.activityDate).toISOString().split('T')[0]
        : new Date().toISOString().split('T')[0],
      startTime: item.startTime ?? '',
      endTime: item.endTime ?? '',
      durationMinutes: item.durationMinutes ?? 30,
      room: item.room ?? '',
      location: item.location ?? '',
      track: item.track ?? '',
      displayOrder: item.displayOrder ?? 0,
      isVisible: item.isVisible ?? true,
      capacity: item.capacity ?? 0,
      requiresRegistration: item.requiresRegistration ?? false,
      speakerIds: item.speakerIds ?? [],
      notes: item.notes ?? '',
    });
    this.showModal.set(true);
  }

  closeModal() {
    this.showModal.set(false);
    this.editingItem.set(null);
    this.selectedSpeakers.set([]);
    this.speakerSearch.set('');
  }

  saveItem() {
    const f = this.form();
    if (!f.title?.trim() || !f.startTime?.trim()) {
      this.toast.warning('Title and Start Time are required');
      return;
    }
    this.saving.set(true);

    const calculateEndTime = (start: string, dur: number): string => {
      if (!start) return '';
      const [h, m] = start.split(':').map(Number);
      const total = h * 60 + m + dur;
      return `${String(Math.floor(total / 60) % 24).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`;
    };

    const payload = {
      ...f,
      endTime: f.endTime?.trim() || calculateEndTime(f.startTime, f.durationMinutes || 30),
      activityDate: f.activityDate || new Date().toISOString().split('T')[0],
      type: typeof f.type === 'number' ? f.type : 0,
      dayNumber: Number(f.dayNumber) || 1,
      durationMinutes: Number(f.durationMinutes) || 30,
      displayOrder: Number(f.displayOrder) || 0,
      capacity: Number(f.capacity) || 0,
      speakerIds: f.speakerIds?.length ? f.speakerIds : [],
    };

    const editing = this.editingItem();
    const obs = editing
      ? this.api.updateAgendaItem(editing.id, payload)
      : this.api.createAgendaItem(payload);

    obs.subscribe({
      next: () => {
        this.toast.success(editing ? 'Updated!' : 'Created!');
        this.saving.set(false);
        this.closeModal();
        this.loadAgenda(this.selectedEvent());
      },
      error: (err) => {
        this.toast.error(err?.error?.message ?? 'Save failed');
        this.saving.set(false);
      },
    });
  }

  deleteItem(item: any) {
    if (!confirm(`Delete "${item.title}"?`)) return;
    this.api.deleteAgendaItem(item.id).subscribe({
      next: () => {
        this.toast.success('Deleted');
        this.loadAgenda(this.selectedEvent());
      },
      error: () => this.toast.error('Delete failed'),
    });
  }

  toggleVisibility(item: any) {
    const updated = { ...item, isVisible: !item.isVisible };
    this.api.updateAgendaItem(item.id, updated).subscribe({
      next: () => {
        this.toast.success(updated.isVisible ? 'Visible' : 'Hidden');
        this.loadAgenda(this.selectedEvent());
      },
      error: () => this.toast.error('Toggle failed'),
    });
  }

  getTypeBadge(type: any): string {
    const label =
      typeof type === 'number'
        ? (this.agendaTypes.find((t) => t.value === type)?.label ?? 'Other')
        : type;
    const map: Record<string, string> = {
      Session: 'badge-primary',
      Workshop: 'badge-info',
      Keynote: 'badge-success',
      Panel: 'badge-warning',
      Break: 'badge-secondary',
      Networking: 'badge-purple',
      Registration: 'badge-outline',
      Other: 'badge-secondary',
    };
    return map[label] ?? 'badge-secondary';
  }

  getTypeLabel(type: any): string {
    if (typeof type === 'number') {
      return this.agendaTypes.find((t) => t.value === type)?.label ?? 'Other';
    }
    return type ?? 'Other';
  }

  private getTypeValue(typeStr: string): number {
    return (
      this.agendaTypes.find((t) => t.label.toLowerCase() === typeStr?.toLowerCase())?.value ?? 0
    );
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
}
