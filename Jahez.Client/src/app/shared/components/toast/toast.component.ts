import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ToastService } from '../../services/toast.service';
import { IconComponent } from '../icon/icon.component';

@Component({
  selector: 'app-toast',
  standalone: true,
  imports: [CommonModule, IconComponent],
  template: `
    <div class="toast-container" aria-live="polite">
      @for (toast of toastService.toasts(); track toast.id) {
        <div
          class="toast"
          [ngClass]="'toast-' + toast.type"
          role="alert"
        >
          <!-- Icon -->
          <span class="toast-icon">
            @switch (toast.type) {
              @case ('success') {
                <app-icon name="check-circle" [size]="20"></app-icon>
              }
              @case ('error') {
                <app-icon name="alert-circle" [size]="20"></app-icon>
              }
              @case ('warning') {
                <app-icon name="alert-triangle" [size]="20"></app-icon>
              }
              @case ('info') {
                <app-icon name="info" [size]="20"></app-icon>
              }
            }
          </span>

          <!-- Message -->
          <span class="toast-message">{{ toast.message }}</span>

          <!-- Close -->
          <button
            class="toast-close"
            (click)="toastService.remove(toast.id)"
            aria-label="Close"
          >
            <app-icon name="x" [size]="16"></app-icon>
          </button>
        </div>
      }
    </div>
  `,
  styles: [`
  .toast-container {
    position: fixed;
    top: 1.5rem;
    right: 1.5rem;
    z-index: 10000;
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
    max-width: 420px;
    width: calc(100% - 3rem);
    pointer-events: none;
  }
  
  .toast {
    display: flex;
    align-items: center;
    gap: 0.75rem;
    padding: 1rem 1.25rem;
    border-radius: var(--radius-lg);
    background: white;
    box-shadow: var(--shadow-xl);
    border-left: 4px solid;
    animation: slideIn 0.3s ease;
    pointer-events: auto;
  
    &.toast-success { border-color: var(--success); }
    &.toast-error   { border-color: var(--error); }
    &.toast-warning { border-color: var(--warning); }
    &.toast-info    { border-color: var(--info); }
  }

    .toast-icon {
      flex-shrink: 0;
      display: flex;
      align-items: center;
      justify-content: center;

      .toast-success & { color: var(--success); }
      .toast-error   & { color: var(--error); }
      .toast-warning & { color: var(--warning); }
      .toast-info    & { color: var(--info); }
    }

    .toast-message {
      flex: 1;
      font-size: 0.9rem;
      font-weight: 500;
      color: var(--text-primary);
      line-height: 1.4;
    }

  .toast-close {
    background: none;
    border: none;
    cursor: pointer;
    color: var(--text-muted);
    padding: 0;
    flex-shrink: 0;
    display: flex;
    align-items: center;
    justify-content: center;
    transition: color 0.2s ease;
    border-radius: var(--radius-sm);
    pointer-events: auto;
  
    &:hover { color: var(--text-primary); }
  }

    @keyframes slideIn {
      from {
        opacity: 0;
        transform: translateX(100%);
      }
      to {
        opacity: 1;
        transform: translateX(0);
      }
    }
  `]
})
export class ToastComponent {
  toastService = inject(ToastService);
}
