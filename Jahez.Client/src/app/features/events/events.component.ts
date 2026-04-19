import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { IconComponent } from '../../shared/components/icon/icon.component';
import { EventCardComponent } from '../../shared/components/event-card/event-card.component';
import { JahezEvent } from '../../core/models';

type FilterType     = 'all' | 'Online' | 'Offline';
type FilterPrice    = 'all' | 'free' | 'paid';
type FilterStatus   = 'all' | 'open' | 'closed';
type FilterDuration = 'all' | 'single' | 'multi';

@Component({
  selector: 'app-events',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, IconComponent, EventCardComponent],
  templateUrl: './events.component.html',
  styleUrl: './events.component.scss',
})
export class EventsComponent implements OnInit {
  private api = inject(ApiService);

  // ── State ──────────────────────────────────────
  allEvents    = signal<JahezEvent[]>([]);
  loading      = signal(true);
  searchQuery  = signal('');

  // ── Filters ────────────────────────────────────
  filterType     = signal<FilterType>('all');
  filterPrice    = signal<FilterPrice>('all');
  filterStatus   = signal<FilterStatus>('all');
  filterDuration = signal<FilterDuration>('all');

  // ── Computed: filtered list ─────────────────────
  filteredEvents = computed(() => {
    let events = this.allEvents();
    const q = this.searchQuery().toLowerCase().trim();

    if (q) {
      events = events.filter(
        (e) =>
          e.title.toLowerCase().includes(q) ||
          e.description?.toLowerCase().includes(q) ||
          e.tags?.some((t) => t.toLowerCase().includes(q)),
      );
    }

    if (this.filterType() !== 'all') {
      events = events.filter((e) => e.type === this.filterType());
    }

    if (this.filterPrice() === 'free') {
      events = events.filter((e) => e.price === 0);
    } else if (this.filterPrice() === 'paid') {
      events = events.filter((e) => e.price > 0);
    }

    if (this.filterStatus() === 'open') {
      events = events.filter((e) => e.registrationOpen);
    } else if (this.filterStatus() === 'closed') {
      events = events.filter((e) => !e.registrationOpen);
    }

    if (this.filterDuration() === 'single') {
      events = events.filter((e) => !e.isMultiDay);
    } else if (this.filterDuration() === 'multi') {
      events = events.filter((e) => e.isMultiDay);
    }

    return events;
  });

  // ── Computed: counts ────────────────────────────
  totalCount    = computed(() => this.allEvents().length);
  onlineCount   = computed(() => this.allEvents().filter((e) => e.type === 'Online').length);
  offlineCount  = computed(() => this.allEvents().filter((e) => e.type === 'Offline').length);
  freeCount     = computed(() => this.allEvents().filter((e) => e.price === 0).length);
  multiDayCount = computed(() => this.allEvents().filter((e) => e.isMultiDay).length);

  hasActiveFilters = computed(
    () =>
      this.filterType()     !== 'all' ||
      this.filterPrice()    !== 'all' ||
      this.filterStatus()   !== 'all' ||
      this.filterDuration() !== 'all' ||
      this.searchQuery()    !== '',
  );

  // ── Skeleton array ──────────────────────────────
  skeletons = Array(6).fill(0);

  // ── Lifecycle ──────────────────────────────────
  ngOnInit() {
    this.loadEvents();
  }

  // ── Methods ────────────────────────────────────
  private loadEvents() {
    this.loading.set(true);
    this.api.getEvents().subscribe({
      next: (events) => {
        this.allEvents.set(events);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  setSearch(value: string)              { this.searchQuery.set(value); }
  setFilterType(value: FilterType)      { this.filterType.set(value); }
  setFilterPrice(value: FilterPrice)    { this.filterPrice.set(value); }
  setFilterStatus(value: FilterStatus)  { this.filterStatus.set(value); }
  setFilterDuration(value: FilterDuration) { this.filterDuration.set(value); }

  clearFilters() {
    this.filterType.set('all');
    this.filterPrice.set('all');
    this.filterStatus.set('all');
    this.filterDuration.set('all');
    this.searchQuery.set('');
  }
}