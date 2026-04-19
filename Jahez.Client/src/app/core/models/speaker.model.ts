export interface Speaker {
  id: string;
  name: string;
  title: string;
  bio: string;
  imageUrl: string;
  linkedInUrl?: string;
  behanceUrl?:  string;
  gitHubUrl?:   string;
  websiteUrl?:  string;
  eventIds:     string[];
  isFeatured:   boolean;
  displayOrder: number;
  isActive:     boolean;
  eventCount:   number;
  createdAt:    string;
  updatedAt?:   string;
}