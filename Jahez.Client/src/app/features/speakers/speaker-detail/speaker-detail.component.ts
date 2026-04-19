import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '../../../core/services/api.service';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { Speaker } from '../../../core/models';

@Component({
  selector: 'app-speaker-detail',
  standalone: true,
  imports: [CommonModule, RouterLink, IconComponent],
  templateUrl: './speaker-detail.component.html',
  styleUrl: './speaker-detail.component.scss',
})
export class SpeakerDetailComponent implements OnInit {
  private api    = inject(ApiService);
  private route  = inject(ActivatedRoute);
  private router = inject(Router);

  speaker = signal<Speaker | null>(null);
  loading = signal(true);
  error   = signal(false);

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) { this.router.navigate(['/speakers']); return; }

    this.api.getSpeaker(id).subscribe({
      next: (data) => {
        this.speaker.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(true);
        this.loading.set(false);
      },
    });
  }
}