import { Component, inject, signal, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { IconComponent } from '../../../shared/components/icon/icon.component';
import { Meta, Title } from '@angular/platform-browser';

@Component({
  selector: 'app-verify',
  standalone: true,
  imports: [CommonModule, DatePipe, FormsModule, RouterLink, LoadingSpinnerComponent, IconComponent],
  templateUrl: './verify.component.html',
  styleUrl: './verify.component.scss',
})
export class VerifyComponent implements OnInit, OnDestroy {
  private api   = inject(ApiService);
  private route = inject(ActivatedRoute);
  private meta  = inject(Meta);
  private title = inject(Title);

  verifyCode = signal('');
  result     = signal<any>(null);
  loading    = signal(false);
  searched   = signal(false);
  linkCopied = signal(false);

  ngOnInit() {
    const paramCode = this.route.snapshot.paramMap.get('code');
    const queryCode = this.route.snapshot.queryParamMap.get('code');
    const code = paramCode ?? queryCode;

    if (code) {
      this.verifyCode.set(code);
      this.verify();
    }
  }

  verify() {
    const code = this.verifyCode().trim();
    if (!code) return;

    this.loading.set(true);
    this.searched.set(false);
    this.result.set(null);

    this.api.verifyCertificate(code).subscribe({
      next: (res) => {
        const data = res?.data ?? res;
        if (data && data.id) {
          this.result.set({ ...data, valid: true });
          this.updateMetaTags(data);
        } else {
          this.result.set({ valid: false });
        }
        this.loading.set(false);
        this.searched.set(true);
      },
      error: () => {
        this.result.set({ valid: false });
        this.loading.set(false);
        this.searched.set(true);
      },
    });
  }

  private updateMetaTags(cert: any) {
    const title = `${cert.attendeeName} - Certificate of Participation | Jahez`;
    const desc  = `${cert.attendeeName} has successfully attended "${cert.eventTitle}" by Jahez. Verify this certificate.`;
    const url   = window.location.href;

    this.title.setTitle(title);
    this.meta.updateTag({ property: 'og:title',       content: title });
    this.meta.updateTag({ property: 'og:description', content: desc });
    this.meta.updateTag({ property: 'og:url',         content: url });
    this.meta.updateTag({ property: 'og:type',        content: 'website' });
    this.meta.updateTag({ name: 'twitter:card',        content: 'summary' });
    this.meta.updateTag({ name: 'twitter:title',       content: title });
    this.meta.updateTag({ name: 'twitter:description', content: desc });
  }

  ngOnDestroy() {
    this.title.setTitle('Verify Certificate - Jahez');
    this.meta.removeTag("property='og:title'");
    this.meta.removeTag("property='og:description'");
    this.meta.removeTag("property='og:url'");
  }

  downloadCert() {
    const cert = this.result();
    if (!cert?.id) return;

    this.api.downloadCertificate(cert.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a   = document.createElement('a');
        a.href    = url;
        a.download = `certificate-${cert.attendeeName}.pdf`;
        a.click();
        URL.revokeObjectURL(url);
      },
    });
  }

  shareOn(platform: string) {
    const cert = this.result();
    if (!cert) return;

    const pageUrl = encodeURIComponent(window.location.href);
    const text    = encodeURIComponent(
      `I just earned a certificate for attending "${cert.eventTitle}" by Jahez! Verify it here:`
    );

    const urls: Record<string, string> = {
      linkedin:  `https://www.linkedin.com/sharing/share-offsite/?url=${pageUrl}`,
      facebook:  `https://www.facebook.com/sharer/sharer.php?u=${pageUrl}`,
      whatsapp:  `https://wa.me/?text=${text}%20${pageUrl}`,
    };

    if (urls[platform]) {
      window.open(urls[platform], '_blank', 'noopener,width=600,height=500');
    }
  }

  copyLink() {
    navigator.clipboard.writeText(window.location.href).then(() => {
      this.linkCopied.set(true);
      setTimeout(() => this.linkCopied.set(false), 2500);
    });
  }

  reset() {
    this.verifyCode.set('');
    this.result.set(null);
    this.searched.set(false);
  }
}