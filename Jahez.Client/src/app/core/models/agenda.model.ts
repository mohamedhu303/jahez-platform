export interface AgendaItem {
  id: string;
  eventId: string;
  time: string;
  title: string;
  speakerName: string;
  duration: number;
  room?: string;
  order: number;
}