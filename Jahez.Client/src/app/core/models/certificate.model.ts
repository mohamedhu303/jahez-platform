export interface Certificate {
  id: string;
  registrationId: string;
  eventId: string;
  certificateCode: string;
  attendeeName: string;
  eventTitle: string;
  eventDate: string;
  generatedAt: string;
  downloadCount: number;
  verificationCount: number;
}

export interface CertificateVerification {
  valid: boolean;
  certificate?: Certificate;
  message: string;
}