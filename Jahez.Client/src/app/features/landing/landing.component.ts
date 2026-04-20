import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../shared/components/icon/icon.component';
import { ApiService } from '../../core/services/api.service';
import { EventCardComponent } from '../../shared/components/event-card/event-card.component';
import { JahezEvent, Speaker } from '../../core/models';

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [CommonModule, RouterLink, IconComponent, EventCardComponent],
  templateUrl: './landing.component.html',
  styleUrl: './landing.component.scss',
})
export class LandingComponent implements OnInit {
  private api = inject(ApiService);

  upcomingEvents = signal<JahezEvent[]>([]);
  featuredSpeakers = signal<Speaker[]>([]);
  loadingEvents = signal(true);
  loadingSpeakers = signal(true);

  avatarImages = [
    'images/assets/asmaa-ibrahim.jpg',
    'images/assets/belal-deraz.jpg',
    'images/assets/mazen-salah.png',
    'images/assets/mohamed-hussien.jpg',
    'images/assets/rahma-anwar.png',
  ];

  stats = [
    { value: '1200+', label: 'Youth Empowered', icon: 'rocket' },
    { value: '10+', label: 'Events Hosted', icon: 'calendar' },
    { value: '28+', label: 'Expert Speakers', icon: 'mic' },
    { value: '20+', label: 'Partner Companies', icon: 'users' },
  ];

  whyFeatures = [
    {
      icon: 'zap',
      title: 'Hands-on Learning',
      description: 'Real projects, real skills. Not just theory — we build together.',
    },
    {
      icon: 'globe',
      title: 'Industry Network',
      description: 'Connect with professionals, founders, and like-minded peers.',
    },
    {
      icon: 'award',
      title: 'Verified Certificates',
      description: 'Earn certificates that employers can verify with a single click.',
    },
  ];

  partners = [
    { name: 'ALX', logo: 'images/partners/alx.jpg', url: '#' },
    { name: 'Educuality', logo: 'images/partners/educuality.png', url: '#' },
    { name: 'UNESCO', logo: 'images/partners/unesco.png', url: '#' },
    // { name: 'Enactus', logo: 'images/partners/enactus.png', url: '#' },
  ];

  ngOnInit() {
    this.loadUpcomingEvents();
    this.loadFeaturedSpeakers();
  }

  private loadUpcomingEvents() {
    this.loadingEvents.set(true);
    this.api.getUpcomingEvents().subscribe({
      next: (events) => {
        if (events.length > 0) {
          this.upcomingEvents.set(events.slice(0, 3));
          this.loadingEvents.set(false);
        } else {
          this.api.getEvents().subscribe({
            next: (all) => {
              this.upcomingEvents.set(all.slice(0, 3));
              this.loadingEvents.set(false);
            },
            error: () => this.loadingEvents.set(false),
          });
        }
      },
      error: () => {
        this.api.getEvents().subscribe({
          next: (all) => {
            this.upcomingEvents.set(all.slice(0, 3));
            this.loadingEvents.set(false);
          },
          error: () => this.loadingEvents.set(false),
        });
      },
    });
  }

  openLink(event: Event, url: string) {
    event.preventDefault();
    event.stopPropagation();
    window.open(url, '_blank', 'noopener,noreferrer');
  }

  private loadFeaturedSpeakers() {
    this.loadingSpeakers.set(true);
    this.api.getFeaturedSpeakers().subscribe({
      next: (speakers) => {
        this.featuredSpeakers.set(speakers.slice(0, 6));
        this.loadingSpeakers.set(false);
      },
      error: () => this.loadingSpeakers.set(false),
    });
  }
}
