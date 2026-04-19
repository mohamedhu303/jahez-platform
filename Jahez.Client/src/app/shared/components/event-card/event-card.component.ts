import { Component, Input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CommonModule, DatePipe } from '@angular/common';
import { IconComponent } from '../icon/icon.component';
import { JahezEvent } from '../../../core/models';

@Component({
  selector: 'app-event-card',
  standalone: true,
  imports: [RouterLink, CommonModule, DatePipe, IconComponent],
  templateUrl: './event-card.component.html',
  styleUrl: './event-card.component.scss',
})
export class EventCardComponent {
  @Input({ required: true }) event!: JahezEvent;

  get isPaid():   boolean { return this.event.price > 0; }
  get isOnline(): boolean { return this.event.type === 'Online'; }

  get formattedPrice(): string {
    return this.event.price === 0
      ? 'Free'
      : `EGP ${this.event.price.toLocaleString()}`;
  }

  get statusBadge(): { label: string; class: string } {
    if (!this.event.registrationOpen) return { label: 'Closed', class: 'badge-error' };
    return { label: 'Open', class: 'badge-success' };
  }

  formatDateRange(event: any): string {
    if (!event.date) return '';

    const startDate = new Date(event.date);
    if (isNaN(startDate.getTime())) return '';

    const startDay   = startDate.getDate();
    const startMonth = startDate.toLocaleDateString('en-US', { month: 'short' });

    if (event.isMultiDay && event.endDate) {
      const endDate = new Date(event.endDate);
      if (!isNaN(endDate.getTime())) {
        const endDay   = endDate.getDate();
        const endMonth = endDate.toLocaleDateString('en-US', { month: 'short' });
        const endYear  = endDate.getFullYear();

        const sameMonth =
          startDate.getMonth() === endDate.getMonth() &&
          startDate.getFullYear() === endDate.getFullYear();

        if (sameMonth) {
          return `${startDay} - ${endDay} ${startMonth}`;
        }

        return `${startDay} ${startMonth} - ${endDay} ${endMonth} ${endYear}`;
      }
    }

    if (event.isMultiDay && event.durationDays && event.durationDays > 1) {
      const endDate = new Date(startDate);
      endDate.setDate(startDate.getDate() + event.durationDays - 1);
      const endDay   = endDate.getDate();
      const endMonth = endDate.toLocaleDateString('en-US', { month: 'short' });

      const sameMonth = startDate.getMonth() === endDate.getMonth();
      if (sameMonth) {
        return `${startDay} - ${endDay} ${startMonth}`;
      }
      return `${startDay} ${startMonth} - ${endDay} ${endMonth}`;
    }

    return startDate.toLocaleDateString('en-US', {
      month: 'short',
      day: 'numeric',
      year: 'numeric',
    });
  }
}