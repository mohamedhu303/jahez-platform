import { Component, inject, signal, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { IconComponent } from '../../../shared/components/icon/icon.component';

interface NavItem {
  label: string;
  path:  string;
  icon:  string;
}

@Component({
  selector: 'app-admin-layout',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive, IconComponent],
  templateUrl: './admin-layout.component.html',
  styleUrl:    './admin-layout.component.scss',
})
export class AdminLayoutComponent {
  auth        = inject(AuthService);
  sidebarOpen = signal(true);
  mobileOpen  = signal(false);

  navItems: NavItem[] = [
    { label: 'Dashboard',     path: '/admin/dashboard',     icon: 'bar-chart-3' },
    { label: 'Events',        path: '/admin/events',        icon: 'calendar'    },
    { label: 'Agenda',        path: '/admin/agenda',        icon: 'clock'       },
    { label: 'Registrations', path: '/admin/registrations', icon: 'file-text'   },
    { label: 'Attendance',    path: '/admin/attendance',    icon: 'check-circle' },
    { label: 'Certificates',  path: '/admin/certificates',  icon: 'award'       },
    { label: 'Speakers',      path: '/admin/speakers',      icon: 'mic'         },
  ];

  @HostListener('window:resize')
  onResize() {
    if (window.innerWidth < 1024) {
      this.sidebarOpen.set(false);
    }
  }

  toggleSidebar() { this.sidebarOpen.update((v) => !v); }
  toggleMobile()  { this.mobileOpen.update((v) => !v); }
  closeMobile()   { this.mobileOpen.set(false); }
  logout()        { this.auth.logout(); }
}