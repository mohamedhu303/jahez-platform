import { Component, inject, signal, HostListener } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/services/auth.service';
import { IconComponent } from '../icon/icon.component';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, CommonModule, IconComponent],
  templateUrl: './navbar.component.html',
  styleUrl: './navbar.component.scss',
})
export class NavbarComponent {
  auth = inject(AuthService);
  isScrolled       = signal(false);
  isMobileMenuOpen = signal(false);

  navLinks = [
    { label: 'Home',     path: '/' },
    { label: 'Events',   path: '/events' },
    { label: 'Speakers', path: '/speakers' },
  ];

  @HostListener('window:scroll')
  onScroll() { this.isScrolled.set(window.scrollY > 20); }

  toggleMobileMenu() { this.isMobileMenuOpen.update((v) => !v); }
  closeMobileMenu()  { this.isMobileMenuOpen.set(false); }
}