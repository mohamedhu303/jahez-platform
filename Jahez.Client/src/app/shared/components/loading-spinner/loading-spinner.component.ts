import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-loading-spinner',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="spinner-wrapper" [class.fullscreen]="fullscreen" [class.overlay]="overlay">
      <div class="spinner" [class]="'size-' + size">
        <div class="spinner-ring"></div>
      </div>
      @if (message) {
        <p class="spinner-message">{{ message }}</p>
      }
    </div>
  `,
  styles: [`
    .spinner-wrapper {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 1rem;
      padding: 2rem;

      &.fullscreen {
        position: fixed;
        inset: 0;
        background: rgba(255, 255, 255, 0.9);
        backdrop-filter: blur(4px);
        z-index: 9999;
      }

      &.overlay {
        position: absolute;
        inset: 0;
        background: rgba(255, 255, 255, 0.85);
        border-radius: inherit;
        z-index: 10;
      }
    }

    .spinner {
      position: relative;

      &.size-sm { width: 28px; height: 28px; }
      &.size-md { width: 44px; height: 44px; }
      &.size-lg { width: 64px; height: 64px; }
    }

    .spinner-ring {
      width: 100%;
      height: 100%;
      border: 3px solid var(--border-light);
      border-top-color: var(--primary);
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }

    .spinner-message {
      font-size: 0.9rem;
      color: var(--text-secondary);
      font-weight: 500;
    }

    @keyframes spin {
      to { transform: rotate(360deg); }
    }
  `]
})
export class LoadingSpinnerComponent {
  @Input() size: 'sm' | 'md' | 'lg' = 'md';
  @Input() message?: string;
  @Input() fullscreen = false;
  @Input() overlay = false;
}