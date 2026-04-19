// src/app/core/models/event.model.ts

export interface JahezEvent {
  id: string;
  title: string;
  description: string;
  type: string;
  date: string;
  endDate?: string;        
  time: string;
  endTime?: string;
  location?: string;
  meetingLink?: string;
  bannerImageUrl?: string;
  price: number;
  capacity: number;
  registrationCount?: number;
  availableSpots?: number;    
  registrationOpen: boolean;
  registrationDeadline?: string;
  showAgenda: boolean;
  showMeeting: boolean;
  status: string;
  tags: string[];
  speakerIds?: string[];
  isMultiDay?: boolean;       
  durationDays?: number;      
  bio?: string;
}

export interface EventFilters {
  type?: 'Online' | 'Offline' | 'all';
  status?: string;
  isFree?: boolean;
  search?: string;
}