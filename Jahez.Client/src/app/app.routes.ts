import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  // ===== Public Routes =====
  {
    path: '',
    loadComponent: () =>
      import('./features/landing/landing.component').then((m) => m.LandingComponent),
    title: 'Jahez',
  },
  {
    path: 'events',
    loadComponent: () =>
      import('./features/events/events.component').then((m) => m.EventsComponent),
    title: 'Events - Jahez',
  },
  {
    path: 'events/:id',
    loadComponent: () =>
      import('./features/event-details/event-details.component').then(
        (m) => m.EventDetailsComponent,
      ),
    title: 'Event Details - Jahez',
  },
  {
    path: 'register/:eventId',
    loadComponent: () =>
      import('./features/registration/registration.component').then((m) => m.RegistrationComponent),
    title: 'Register - Jahez',
  },
  {
    path: 'speakers',
    loadComponent: () =>
      import('./features/speakers/speakers.component').then((m) => m.SpeakersComponent),
    title: 'Speakers - Jahez',
  },
  {
    path: 'speakers/:id',
    loadComponent: () =>
      import('./features/speakers/speaker-detail/speaker-detail.component').then(
        (m) => m.SpeakerDetailComponent,
      ),
    title: 'Speaker Profile - Jahez',
  },
  {
    path: 'certificates/verify',
    loadComponent: () =>
      import('./features/certificates/verify/verify.component').then((m) => m.VerifyComponent),
    title: 'Verify Certificate - Jahez',
  },
  {
    path: 'verify/:code',
    loadComponent: () =>
      import('./features/certificates/verify/verify.component').then((m) => m.VerifyComponent),
  },
  {
    path: 'verify',
    loadComponent: () =>
      import('./features/certificates/verify/verify.component').then((m) => m.VerifyComponent),
  },
  {
    path: 'checkin',
    loadComponent: () =>
      import('./features/checkin/checkin.component').then((m) => m.CheckinComponent),
    title: 'Check-in - Jahez',
  },

  // ===== Admin Routes =====
  {
    path: 'admin/login',
    loadComponent: () =>
      import('./features/admin/login/login.component').then((m) => m.LoginComponent),
    title: 'Admin Login - Jahez',
  },
  {
    path: 'admin',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/admin/admin-layout/admin-layout.component').then(
        (m) => m.AdminLayoutComponent,
      ),
    children: [
      {
        path: '',
        redirectTo: 'dashboard',
        pathMatch: 'full',
      },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/admin/dashboard/dashboard.component').then(
            (m) => m.DashboardComponent,
          ),
        title: 'Dashboard - Jahez Admin',
      },
      {
        path: 'events',
        loadComponent: () =>
          import('./features/admin/events/events-management.component').then(
            (m) => m.EventsManagementComponent,
          ),
        title: 'Events Management - Jahez Admin',
      },
      {
        path: 'registrations',
        loadComponent: () =>
          import('./features/admin/registrations/registrations-management.component').then(
            (m) => m.RegistrationsManagementComponent,
          ),
        title: 'Registrations - Jahez Admin',
      },
      {
        path: 'speakers',
        loadComponent: () =>
          import('./features/admin/speakers/speakers-management.component').then(
            (m) => m.SpeakersManagementComponent,
          ),
        title: 'Speakers - Jahez Admin',
      },
      {
        path: 'certificates',
        loadComponent: () =>
          import('./features/admin/certificates/certificates-management.component').then(
            (m) => m.CertificatesManagementComponent,
          ),
        title: 'Certificates - Jahez Admin',
      },
      {
        path: 'attendance',
        loadComponent: () =>
          import('./features/admin/attendance/attendance-management.component').then(
            (m) => m.AttendanceManagementComponent,
          ),
        title: 'Attendance - Jahez Admin',
      },
      {
        path: 'agenda',
        loadComponent: () =>
          import('./features/admin/agenda/agenda-management.component').then(
            (m) => m.AgendaManagementComponent,
          ),
        title: 'Agenda Management - Jahez Admin',
      },
    ],
  },
  {
  path: 'terms',
  loadComponent: () =>
    import('./features/terms/terms.component').then((m) => m.TermsComponent),
},
{
  path: 'privacy-policy',
  loadComponent: () =>
    import('./features/privacy-policy/privacy-policy.component').then(
      (m) => m.PrivacyPolicyComponent
    ),
},

  // ===== Wildcard =====
  {
    path: '**',
    redirectTo: '',
  },
];
