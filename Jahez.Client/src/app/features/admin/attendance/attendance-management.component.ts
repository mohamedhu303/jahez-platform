import { Component, OnInit, OnDestroy, inject, signal, ElementRef, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../shared/services/toast.service';
import { QrService } from '../../../shared/services/qr.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { BrowserQRCodeReader, IScannerControls } from '@zxing/browser';

@Component({
  selector: 'app-attendance-management',
  standalone: true,
  imports: [CommonModule, FormsModule, LoadingSpinnerComponent, IconComponent],
  templateUrl: './attendance-management.component.html',
  styleUrl: './attendance-management.component.scss',
})
export class AttendanceManagementComponent implements OnInit, OnDestroy {
  private api   = inject(ApiService);
  private toast = inject(ToastService);
  private qr    = inject(QrService);

  @ViewChild('videoEl') videoEl!: ElementRef<HTMLVideoElement>;

  events        = signal<any[]>([]);
  attendance    = signal<any[]>([]);
  stats         = signal<any>(null);
  loading       = signal(false);
  selectedEvent = signal('');
  qrDataUrl     = signal('');
  showQrModal   = signal(false);
  showScanner   = signal(false);
  searchQuery   = signal('');
  scanning      = signal(false);
  lastScanned   = signal('');
  scanResult    = signal<{ success: boolean; name: string; message: string } | null>(null);

  private codeReader   = new BrowserQRCodeReader();
  private scanControls: IScannerControls | null = null;
  private scanCooldown = false;

  get checkinUrl(): string {
    return `${window.location.origin}/checkin?eventId=${this.selectedEvent()}`;
  }

  get filteredAttendance() {
    const q = this.searchQuery().toLowerCase();
    if (!q) return this.attendance();
    return this.attendance().filter(
      (a: any) =>
        a.attendeeName?.toLowerCase().includes(q) ||
        a.attendeeEmail?.toLowerCase().includes(q) ||
        a.attendeePhone?.includes(q),
    );
  }

  ngOnInit()    { this.loadEvents(); }
  ngOnDestroy() { this.stopScanner(); }

  private loadEvents() {
    this.api.getEvents().subscribe({
      next: (res: any) => this.events.set(Array.isArray(res) ? res : (res.data ?? [])),
    });
  }

  onEventChange(eventId: string) {
    this.selectedEvent.set(eventId);
    if (!eventId) { this.attendance.set([]); this.stats.set(null); return; }
    this.loadAttendance(eventId);
    this.loadStats(eventId);
  }

  private loadAttendance(eventId: string) {
    this.loading.set(true);
    this.api.getEventAttendance(eventId).subscribe({
      next: (data) => { this.attendance.set(data); this.loading.set(false); },
      error: ()     => this.loading.set(false),
    });
  }

  private loadStats(eventId: string) {
    this.api.getAttendanceStatistics(eventId).subscribe({
      next: (res) => this.stats.set(res.data ?? res),
    });
  }

  // ── QR Scanner ──────────────────────────────────
  async openScanner() {
    if (!this.selectedEvent()) { this.toast.warning('Please select an event first.'); return; }
    this.showScanner.set(true);
    this.scanResult.set(null);
    setTimeout(() => this.startScanner(), 300);
  }

  private async startScanner() {
    try {
      this.scanning.set(true);
      const videoElement = this.videoEl?.nativeElement;
      if (!videoElement) return;
      this.scanControls = await this.codeReader.decodeFromVideoDevice(
        undefined,
        videoElement,
        (result) => {
          if (result && !this.scanCooldown) this.handleScan(result.getText());
        },
      );
    } catch {
      this.toast.error('Cannot access camera. Please allow camera permission.');
      this.scanning.set(false);
    }
  }

  private handleScan(scannedText: string) {
    if (scannedText === this.lastScanned()) return;
    this.scanCooldown = true;
    this.lastScanned.set(scannedText);

    let registrationId = '';
    try {
      const url = new URL(scannedText);
      registrationId = url.searchParams.get('registrationId') ?? '';
    } catch {
      registrationId = scannedText;
    }

    if (!registrationId) {
      this.scanResult.set({ success: false, name: '', message: 'Invalid QR Code' });
      setTimeout(() => { this.scanResult.set(null); this.lastScanned.set(''); this.scanCooldown = false; }, 2000);
      return;
    }

    this.api.checkin({ registrationId, eventId: this.selectedEvent(), checkedBy: 'admin-scanner' }).subscribe({
      next: (res) => {
        const name = res?.data?.fullName ?? res?.data?.firstName ?? 'Attendee';
        this.scanResult.set({ success: true, name, message: 'Checked in successfully!' });
        this.loadAttendance(this.selectedEvent());
        this.loadStats(this.selectedEvent());
        setTimeout(() => { this.scanResult.set(null); this.lastScanned.set(''); this.scanCooldown = false; }, 2000);
      },
      error: (err) => {
        const msg       = err?.error?.message ?? 'Check-in failed';
        const alreadyIn = msg.toLowerCase().includes('already');
        this.scanResult.set({ success: alreadyIn, name: '', message: alreadyIn ? 'Already checked in' : msg });
        setTimeout(() => { this.scanResult.set(null); this.lastScanned.set(''); this.scanCooldown = false; }, 2000);
      },
    });
  }

  stopScanner() {
    this.scanControls?.stop();
    this.scanControls = null;
    this.scanning.set(false);
    this.showScanner.set(false);
    this.scanResult.set(null);
    this.lastScanned.set('');
    this.scanCooldown = false;
  }

  // ── QR Generate ─────────────────────────────────
  async generateQR() {
    if (!this.selectedEvent()) { this.toast.warning('Please select an event first.'); return; }
    this.qrDataUrl.set(await this.qr.generateDataUrl(this.checkinUrl, 300));
    this.showQrModal.set(true);
  }

  closeQrModal() { this.showQrModal.set(false); }

  async downloadQR() {
    const event = this.events().find((e) => e.id === this.selectedEvent());
    await this.qr.downloadQR(this.checkinUrl, `checkin-${event?.title ?? 'event'}`);
    this.toast.success('QR Code downloaded!');
  }

  exportAttendance() {
    const eventId = this.selectedEvent();
    if (!eventId) return;
    this.api.exportAttendance(eventId).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a   = document.createElement('a');
        a.href    = url;
        a.download = `attendance-${eventId}.csv`;
        a.click();
        URL.revokeObjectURL(url);
        this.toast.success('Attendance exported!');
      },
      error: () => this.toast.error('Export failed.'),
    });
  }

  formatTime(iso: string): string {
    if (!iso) return '—';
    return new Date(iso).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' });
  }
}