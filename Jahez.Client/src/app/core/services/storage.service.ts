import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root'
})
export class StorageService {

  set(key: string, value: string): void {
    try {
      localStorage.setItem(`jahez_${key}`, value);
    } catch (e) {
      console.warn('localStorage not available');
    }
  }

  get(key: string): string | null {
    try {
      return localStorage.getItem(`jahez_${key}`);
    } catch (e) {
      return null;
    }
  }

  remove(key: string): void {
    try {
      localStorage.removeItem(`jahez_${key}`);
    } catch (e) {
      console.warn('localStorage not available');
    }
  }

  clear(): void {
    try {
      // Only clear jahez keys
      Object.keys(localStorage)
        .filter(key => key.startsWith('jahez_'))
        .forEach(key => localStorage.removeItem(key));
    } catch (e) {
      console.warn('localStorage not available');
    }
  }
}