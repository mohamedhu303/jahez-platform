import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../shared/services/toast.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { Speaker } from '../../../core/models';

type ModalMode = 'create' | 'edit';

@Component({
  selector: 'app-speakers-management',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, LoadingSpinnerComponent, IconComponent],
  templateUrl: './speakers-management.component.html',
  styleUrl: './speakers-management.component.scss',
})
export class SpeakersManagementComponent implements OnInit {
  private api   = inject(ApiService);
  private toast = inject(ToastService);
  private fb    = inject(FormBuilder);

  speakers   = signal<Speaker[]>([]);
  loading    = signal(true);
  saving     = signal(false);
  showModal  = signal(false);
  modalMode  = signal<ModalMode>('create');
  selectedId = signal<string | null>(null);
  deleteId   = signal<string | null>(null);

  form!: FormGroup;

  ngOnInit() {
    this.buildForm();
    this.loadSpeakers();
  }

  private buildForm() {
    this.form = this.fb.group({
      name:        ['', [Validators.required, Validators.minLength(2)]],
      title:       ['', Validators.required],
      bio:         ['', Validators.required],
      imageUrl:    [''],
      linkedInUrl: [''],
      behanceUrl:  [''],
      gitHubUrl:   [''],
      websiteUrl:  [''],
      isFeatured:  [false],
    });
  }

  private cleanPayload(value: any): any {
    const cleaned: any = {};
    for (const key of Object.keys(value)) {
      const v = value[key];
      cleaned[key] = v === null || v === undefined || v === '' ? null : v;
    }
    return cleaned;
  }

  private loadSpeakers() {
    this.loading.set(true);
    this.api.getSpeakers().subscribe({
      next: (data) => { this.speakers.set(data); this.loading.set(false); },
      error: ()     => this.loading.set(false),
    });
  }

  openCreate() {
    this.form.reset({ isFeatured: false });
    this.modalMode.set('create');
    this.selectedId.set(null);
    this.showModal.set(true);
  }

  openEdit(speaker: Speaker) {
    this.form.patchValue({
      name:        speaker.name,
      title:       speaker.title,
      bio:         speaker.bio,
      imageUrl:    speaker.imageUrl    ?? '',
      linkedInUrl: speaker.linkedInUrl ?? '',
      behanceUrl:  speaker.behanceUrl  ?? '',
      gitHubUrl:   speaker.gitHubUrl   ?? '',
      websiteUrl:  speaker.websiteUrl  ?? '',
      isFeatured:  speaker.isFeatured,
    });
    this.modalMode.set('edit');
    this.selectedId.set(speaker.id);
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }

  onSubmit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    this.saving.set(true);
    const payload = this.cleanPayload(this.form.value);
    const req = this.modalMode() === 'create'
      ? this.api.createSpeaker(payload)
      : this.api.updateSpeaker(this.selectedId()!, payload);

    req.subscribe({
      next: () => {
        this.toast.success(
          this.modalMode() === 'create' ? 'Speaker created!' : 'Speaker updated!'
        );
        this.saving.set(false);
        this.closeModal();
        this.loadSpeakers();
      },
      error: (err) => {
        const errors = err?.error?.errors;
        if (errors) {
          const messages = Object.values(errors).flat().join(', ');
          this.toast.error(messages as string);
        } else {
          this.toast.error(err?.error?.message ?? 'Something went wrong.');
        }
        this.saving.set(false);
      },
    });
  }

  confirmDelete(id: string) { this.deleteId.set(id); }
  cancelDelete()             { this.deleteId.set(null); }

  deleteSpeaker() {
    const id = this.deleteId();
    if (!id) return;
    this.api.deleteSpeaker(id).subscribe({
      next: () => {
        this.toast.success('Speaker deleted.');
        this.deleteId.set(null);
        this.loadSpeakers();
      },
      error: () => this.toast.error('Failed to delete speaker.'),
    });
  }

  isInvalid(name: string): boolean {
    const c = this.form.get(name)!;
    return c.invalid && (c.dirty || c.touched);
  }

  toggleFeatured(speaker: Speaker) {
    const payload = this.cleanPayload({
      name:        speaker.name,
      title:       speaker.title,
      bio:         speaker.bio,
      imageUrl:    speaker.imageUrl    ?? null,
      linkedInUrl: speaker.linkedInUrl ?? null,
      behanceUrl:  speaker.behanceUrl  ?? null,
      gitHubUrl:   speaker.gitHubUrl   ?? null,
      websiteUrl:  speaker.websiteUrl  ?? null,
      isFeatured:  !speaker.isFeatured,
    });
    this.api.updateSpeaker(speaker.id, payload).subscribe({
      next: () => {
        this.toast.success(
          speaker.isFeatured ? 'Removed from featured.' : 'Added to featured!'
        );
        this.loadSpeakers();
      },
      error: () => this.toast.error('Failed to update speaker.'),
    });
  }
}