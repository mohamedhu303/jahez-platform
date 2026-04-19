import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../shared/services/toast.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';

type EmailStatus = 'pending' | 'sending' | 'sent' | 'failed';

@Component({
  selector: 'app-certificates-management',
  standalone: true,
  imports: [CommonModule, DatePipe, FormsModule, LoadingSpinnerComponent, IconComponent],
  templateUrl: './certificates-management.component.html',
  styleUrl: './certificates-management.component.scss',
})
export class CertificatesManagementComponent implements OnInit {
  private api = inject(ApiService);
  private toast = inject(ToastService);

  sendingEmails = signal(false);
  emailsSent = signal(false);
  events = signal<any[]>([]);
  certificates = signal<any[]>([]);
  loading = signal(false);
  generating = signal(false);
  selectedEvent = signal('');
  searchQuery = signal('');

  // ── Email status per certificate ──
  emailStatuses = signal<Record<string, EmailStatus>>({});

  get filtered() {
    const q = this.searchQuery().toLowerCase();
    if (!q) return this.certificates();
    return this.certificates().filter(
      (c) =>
        c.attendeeName?.toLowerCase().includes(q) || c.verificationCode?.toLowerCase().includes(q),
    );
  }

  getEmailStatus(cert: any): string {
    const localStatus = this.emailStatuses()[cert.id];
    if (localStatus && localStatus !== 'pending') return localStatus;

    return cert.emailStatus ?? 'None';
  }

  private setEmailStatus(certId: string, status: EmailStatus) {
    this.emailStatuses.update((prev) => ({ ...prev, [certId]: status }));

    this.certificates.update((certs) =>
      certs.map((c) =>
        c.id === certId
          ? {
              ...c,
              emailStatus: status === 'sent' ? 'Sent' : status === 'failed' ? 'Failed' : 'None',
            }
          : c,
      ),
    );
  }

  ngOnInit() {
    this.api.getEvents().subscribe({
      next: (res: any) => this.events.set(Array.isArray(res) ? res : (res.data ?? [])),
    });
  }

  onEventChange(eventId: string) {
    this.selectedEvent.set(eventId);
    this.searchQuery.set('');
    this.emailStatuses.set({});
    if (!eventId) {
      this.certificates.set([]);
      return;
    }
    this.loadCertificates(eventId);
  }

  private loadCertificates(eventId: string) {
    this.loading.set(true);
    this.api.getEventCertificates(eventId).subscribe({
      next: (data) => {
        this.certificates.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.certificates.set([]);
        this.loading.set(false);
      },
    });
  }

  batchGenerate() {
    const eventId = this.selectedEvent();
    if (!eventId) {
      this.toast.warning('Select an event first.');
      return;
    }
    this.generating.set(true);
    this.api.batchGenerateCertificates(eventId).subscribe({
      next: (res) => {
        const count = res?.data ?? res ?? 0;
        this.toast.success(`${count} certificates generated!`);
        this.generating.set(false);
        this.loadCertificates(eventId);
      },
      error: (err) => {
        this.toast.error(err?.error?.message ?? 'Generation failed.');
        this.generating.set(false);
      },
    });
  }

  generateSingle(registrationId: string) {
    this.api.generateCertificate(registrationId).subscribe({
      next: () => {
        this.toast.success('Certificate generated!');
        this.loadCertificates(this.selectedEvent());
      },
      error: (err) => this.toast.error(err?.error?.message ?? 'Failed to generate certificate.'),
    });
  }

  downloadCertificate(certId: string, name: string) {
    this.api.downloadCertificate(certId).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `certificate-${name}.pdf`;
        a.click();
        URL.revokeObjectURL(url);
        this.toast.success('Certificate downloaded!');
      },
      error: () => this.toast.error('Download failed.'),
    });
  }

  copyCertLink(code: string) {
    const url = `${window.location.origin}/verify/${code}`;
    navigator.clipboard.writeText(url).then(() => {
      this.toast.success('Verification link copied!');
    });
  }

  // ── Send All — يحدّث status كل certificate ──
  sendAllEmails() {
    const eventId = this.selectedEvent();
    if (!eventId) return;
    if (this.certificates().length === 0) {
      this.toast.warning('No certificates to send.');
      return;
    }

    // Set all to sending
    const allSending: Record<string, EmailStatus> = {};
    this.certificates().forEach((c) => (allSending[c.id] = 'sending'));
    this.emailStatuses.set(allSending);

    this.sendingEmails.set(true);

    this.api.sendAllCertificateEmails(eventId).subscribe({
      next: (res) => {
        const data = res?.data ?? res;
        const sent = data?.successCount ?? 0;
        const failed = data?.failureCount ?? 0;

        // Mark sent ones as 'sent', failed as 'failed'
        // لو API مش بيرجع IDs، نعمل heuristic بسيط
        const certs = this.certificates();
        const updatedMap: Record<string, EmailStatus> = {};

        certs.forEach((c, index) => {
          if (index < sent) {
            updatedMap[c.id] = 'sent';
          } else {
            updatedMap[c.id] = 'failed';
          }
        });

        this.emailStatuses.set(updatedMap);
        this.sendingEmails.set(false);
        this.emailsSent.set(true);

        this.toast.success(
          `Sent ${sent} emails successfully!${failed > 0 ? ` (${failed} failed)` : ''}`,
        );
      },
      error: (err) => {
        // Mark all as failed
        const failedMap: Record<string, EmailStatus> = {};
        this.certificates().forEach((c) => (failedMap[c.id] = 'failed'));
        this.emailStatuses.set(failedMap);

        this.sendingEmails.set(false);
        this.toast.error(err?.error?.message ?? 'Failed to send emails.');
      },
    });
  }

  // ── Send Single — يحدّث status الـ certificate الواحد ──
  sendEmail(cert: any) {
    this.setEmailStatus(cert.id, 'sending');

    this.api.sendCertificateEmail(cert.id).subscribe({
      next: (res: any) => {
        if (res?.success) {
          this.setEmailStatus(cert.id, 'sent');
          this.toast.success(`Email sent to ${cert.attendeeName}!`);
        } else {
          this.setEmailStatus(cert.id, 'failed');
          this.toast.error(res?.message ?? 'Failed to send email.');
        }
      },
      error: (err: any) => {
        this.setEmailStatus(cert.id, 'failed');
        this.toast.error(err?.error?.message ?? 'Failed to send email.');
      },
    });
  }

  viewCertificate(verificationCode: string) {
    window.open(`${window.location.origin}/verify/${verificationCode}`, '_blank');
  }
}
