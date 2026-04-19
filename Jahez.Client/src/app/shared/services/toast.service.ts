import { Injectable, signal } from '@angular/core';

export interface Toast {
  id: string;
  type: 'success' | 'error' | 'warning' | 'info';
  message: string;
  duration?: number;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  toasts = signal<Toast[]>([]);

  private add(toast: Omit<Toast, 'id'>) {
    const id = Math.random().toString(36).slice(2);
    this.toasts.update(t => [...t, { ...toast, id }]);

    setTimeout(() => this.remove(id), toast.duration ?? 4000);
  }

  success(message: string, duration?: number) {
    this.add({ type: 'success', message, duration });
  }

  error(message: string, duration?: number) {
    this.add({ type: 'error', message, duration: duration ?? 6000 });
  }

  warning(message: string, duration?: number) {
    this.add({ type: 'warning', message, duration });
  }

  info(message: string, duration?: number) {
    this.add({ type: 'info', message, duration });
  }

  remove(id: string) {
    this.toasts.update(t => t.filter(toast => toast.id !== id));
  }
}