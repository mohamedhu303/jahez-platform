export interface Registration {
  id: string;
  eventId: string;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  promoCode?: string;
  selectedSession?: string;
  sessionSelected?: string;  
  isPaid: boolean;
  paymentTransactionId?: string;
  registrationTime: string;
  status: number;
  statusString: string;
  hasAttended: boolean;
  checkInTime?: string;
  notes?: string;
  eventTitle?: string;
  eventDate?: string;
  certificateId?: string;
  createdAt: string;
  updatedAt?: string;
}