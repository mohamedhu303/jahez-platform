import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  FormBuilder,
  FormGroup,
  Validators,
  ReactiveFormsModule,
  AbstractControl,
} from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { LoadingSpinnerComponent } from '../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../shared/components/icon/icon.component';
import { JahezEvent, AgendaItem, Registration } from '../../core/models';

type Step = 'form' | 'success';

@Component({
  selector: 'app-registration',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, LoadingSpinnerComponent, IconComponent],
  templateUrl: './registration.component.html',
  styleUrl: './registration.component.scss',
})
export class RegistrationComponent implements OnInit {
  private api = inject(ApiService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private fb = inject(FormBuilder);

  event = signal<JahezEvent | null>(null);
  agenda = signal<AgendaItem[]>([]);
  loadingEvent = signal(true);
  submitting = signal(false);
  step = signal<Step>('form');
  registration = signal<Registration | null>(null);
  eventId = '';
  serverError = signal('');

  governorates = [
    'Cairo',
    'Giza',
    'Alexandria',
    'Dakahlia',
    'Red Sea',
    'Beheira',
    'Fayoum',
    'Gharbia',
    'Ismailia',
    'Menofia',
    'Minya',
    'Qalyubia',
    'New Valley',
    'Suez',
    'Aswan',
    'Assiut',
    'Beni Suef',
    'Port Said',
    'Damietta',
    'Sharkia',
    'South Sinai',
    'Kafr El Sheikh',
    'Matrouh',
    'Luxor',
    'Qena',
    'North Sinai',
    'Sohag',
  ];

  academicYears = [
    'Preparatory',
    '1st Year',
    '2nd Year',
    '3rd Year',
    '4th Year',
    '5th Year',
    '6th Year',
  ];

  get isOnline() {
    return this.event()?.type === 'Online';
  }
  get isFree() {
    return (this.event()?.price ?? 0) === 0;
  }

  form!: FormGroup;

  ngOnInit() {
    this.eventId = this.route.snapshot.paramMap.get('eventId') ?? '';
    if (!this.eventId) {
      this.router.navigate(['/events']);
      return;
    }
    this.buildForm();
    this.loadEvent();
  }

  private buildForm() {
    this.form = this.fb.group({
      firstName: ['', [Validators.required, Validators.minLength(2)]],
      lastName: ['', [Validators.required, Validators.minLength(2)]],
      email: ['', [Validators.required, Validators.email]],
      phone: ['', [Validators.required, Validators.pattern(/^\+?[0-9]{10,15}$/)]],
      promoCode: [''],
      sessionSelected: [''],
      agreeTerms: [false, Validators.requiredTrue],

      // ── جديد ──
      governorate: ['', Validators.required],
      attendeeType: ['', Validators.required],
      university: ['', Validators.required],
      faculty: ['', Validators.required],
      academicYear: [''],
      linkedInUrl: [''],
    });

    // Watch attendeeType
    this.form.get('attendeeType')?.valueChanges.subscribe((type) => {
      const yearControl = this.form.get('academicYear');
      if (type === 'Student') {
        yearControl?.setValidators(Validators.required);
      } else {
        yearControl?.clearValidators();
        yearControl?.setValue('');
      }
      yearControl?.updateValueAndValidity();
    });
  }

  // isStudent getter
  get isStudent(): boolean {
    return this.form.get('attendeeType')?.value === 'Student';
  }

  private loadEvent() {
    this.loadingEvent.set(true);
    this.api.getEvent(this.eventId).subscribe({
      next: (res) => {
        const ev = res.data ?? res.event ?? res;
        this.event.set(ev);
        this.loadingEvent.set(false);

        if (!ev?.registrationOpen) {
          this.router.navigate(['/events', this.eventId]);
          return;
        }

        if (ev.type === 'Online' && ev.showAgenda) {
          this.loadAgenda();
        }

        if (ev.type === 'Online' && ev.showAgenda) {
          this.form.get('sessionSelected')?.setValidators(Validators.required);
          this.form.get('sessionSelected')?.updateValueAndValidity();
        }
      },
      error: () => {
        this.loadingEvent.set(false);
        this.router.navigate(['/events']);
      },
    });
  }

  private loadAgenda() {
    this.api.getEventAgenda(this.eventId).subscribe({
      next: (items) => {
        this.agenda.set(items.sort((a: AgendaItem, b: AgendaItem) => a.order - b.order));
      },
    });
  }

  field(name: string): AbstractControl {
    return this.form.get(name)!;
  }

  isInvalid(name: string): boolean {
    const c = this.field(name);
    return c.invalid && (c.dirty || c.touched);
  }

  getError(name: string): string {
    const c = this.field(name);
    if (!c.errors) return '';
    if (c.errors['required']) return 'This field is required';
    if (c.errors['email']) return 'Enter a valid email address';
    if (c.errors['minlength']) return `Minimum ${c.errors['minlength'].requiredLength} characters`;
    if (c.errors['pattern']) return 'Enter a valid phone number (e.g. +201012345678)';
    if (c.errors['requiredTrue']) return 'You must agree to the terms';
    return 'Invalid value';
  }

  onSubmit() {
    console.log('Form valid:', this.form.valid);
    console.log('Form errors:', this.form.errors);
    console.log('Form value:', this.form.value);
    
    Object.keys(this.form.controls).forEach(key => {
      const control = this.form.get(key);
      if (control?.invalid) {
        console.log(`Field "${key}" is invalid:`, control.errors);
      }
    });
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.serverError.set('');
    const raw = this.form.value;

    const payload = {
      eventId: this.eventId,
      firstName: raw.firstName.trim(),
      lastName: raw.lastName.trim(),
      email: raw.email.trim().toLowerCase(),
      phoneNumber: raw.phone.trim(),
      promoCode: raw.promoCode?.trim() || null,
      selectedSession: raw.sessionSelected || null,
      acceptTerms: true,

      governorate: raw.governorate,
      attendeeType: raw.attendeeType,
      university: raw.university.trim(),
      faculty: raw.faculty.trim(),
      academicYear: raw.attendeeType === 'Student' ? raw.academicYear : null,
      linkedInUrl: raw.linkedInUrl?.trim() || null,
    };

    this.api.submitRegistration(payload).subscribe({
      next: (res) => {
        const reg = res.data ?? res;
        this.registration.set(reg);
        this.submitting.set(false);
        this.step.set('success');
        window.scrollTo({ top: 0, behavior: 'smooth' });
      },
      error: (err) => {
        this.submitting.set(false);

        let msg = 'Registration failed.';
        if (err?.error?.message) {
          msg = err.error.message;
        } else if (err?.error?.errors) {
          msg = Object.entries(err.error.errors)
            .map(([k, v]) => `${k}: ${(v as string[]).join(', ')}`)
            .join(' | ');
        }
        this.serverError.set(msg);
      },
    });
  }

  formatPrice(price: number): string {
    return price === 0 ? 'Free' : `EGP ${price.toLocaleString()}`;
  }
}
