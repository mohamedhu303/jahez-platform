import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { IconComponent } from '../../shared/components/icon/icon.component';
import { Speaker } from '../../core/models';

@Component({
  selector: 'app-speakers',
  standalone: true,
  imports: [CommonModule, RouterLink, FormsModule, IconComponent],
  templateUrl: './speakers.component.html',
  styleUrl: './speakers.component.scss',
})
export class SpeakersComponent implements OnInit {
  private api = inject(ApiService);

  speakers = signal<Speaker[]>([]);
  loading = signal(true);
  searchQuery = signal('');

  filteredSpeakers = computed(() => {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return this.speakers();
    return this.speakers().filter(
      (s) =>
        s.name.toLowerCase().includes(q) ||
        s.title.toLowerCase().includes(q),
    );
  });

  skeletons = Array(6).fill(0);

  ngOnInit() {
    this.api.getSpeakers().subscribe({
      next: (data) => {
        this.speakers.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  setSearch(v: string) {
    this.searchQuery.set(v);
  }
}