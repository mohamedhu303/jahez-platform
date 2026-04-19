import { Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService } from './api.service';
import { StorageService } from './storage.service';
import { LoginRequest, LoginResponse } from '../models';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private api = inject(ApiService);
  private storage = inject(StorageService);
  private router = inject(Router);

  // Signal for reactive auth state
  isLoggedIn = signal<boolean>(this.hasValidToken());

  login(credentials: LoginRequest) {
    return this.api.adminLogin(credentials);
  }

  setSession(response: LoginResponse): void {
    this.storage.set('token', response.token);
    this.storage.set('expiresAt', response.expiresAt);
    this.storage.set('username', response.username);
    this.isLoggedIn.set(true);
  }

  logout(): void {
    this.storage.remove('token');
    this.storage.remove('expiresAt');
    this.storage.remove('username');
    this.isLoggedIn.set(false);
    this.router.navigate(['/admin/login']);
  }

  getToken(): string | null {
    return this.storage.get('token');
  }

  getUsername(): string | null {
    return this.storage.get('username');
  }

  hasValidToken(): boolean {
    const token = this.storage.get('token');
    const expiresAt = this.storage.get('expiresAt');

    if (!token || !expiresAt) return false;

    return new Date(expiresAt) > new Date();
  }
}