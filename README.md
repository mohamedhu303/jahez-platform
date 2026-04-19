# 🎯 Jahez Platform

> Modern Event Management Platform built with Angular 18 + ASP.NET Core 8 + Google Sheets

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Angular](https://img.shields.io/badge/Angular-18-red)](https://angular.io/)
[![.NET](https://img.shields.io/badge/.NET-8.0-blue)](https://dotnet.microsoft.com/)
[![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-3.4-38B2AC)](https://tailwindcss.com/)

---

## 📋 Table of Contents

- [Overview](#-overview)
- [Features](#-features)
- [Tech Stack](#-tech-stack)
- [Architecture](#-architecture)
- [Getting Started](#-getting-started)
- [Project Structure](#-project-structure)
- [Roadmap](#-roadmap)
- [Contributing](#-contributing)
- [License](#-license)

---

## 🚀 Overview

**Jahez** is a comprehensive event management platform designed for startups and organizations to manage events, registrations, digital certificates, and QR-based check-ins seamlessly.

### ✨ Key Highlights

- **No User Login Required** - Simplified registration flow
- **Digital Certificates** - Auto-generated with QR verification
- **QR Check-in** - Instant attendance tracking
- **Payment Integration** - Paymob payment gateway
- **Google Sheets as Database** - Cost-effective data storage
- **Custom Forms Builder** - Create dynamic forms for events
- **Email/SMS Campaigns** - Manual notification system

---

## 🎯 Features

### Public Features

- [x] Browse upcoming events (Online/Offline)
- [x] Event details with agenda and speakers
- [x] Registration without login
- [x] Digital certificate download & share
- [x] Certificate verification (public)
- [x] QR code check-in

### Admin Features

- [ ] Admin authentication (JWT)
- [ ] Event management (CRUD)
- [ ] Registration management
- [ ] Speaker management
- [ ] Certificate generation
- [ ] Attendance tracking
- [ ] Payment tracking
- [ ] Email/SMS campaigns
- [ ] Analytics dashboard
- [ ] Custom forms builder

---

## 🛠️ Tech Stack

### Frontend

- **Framework**: Angular 18 (Standalone Components)
- **Styling**: Tailwind CSS 3.4
- **State Management**: RxJS
- **Charts**: Chart.js
- **PDF Generation**: jsPDF + html2canvas
- **QR Code**: qrcode.js

### Backend

- **Framework**: ASP.NET Core 8 Web API
- **Architecture**: Clean Architecture
- **Database**: Google Sheets API
- **Authentication**: JWT Bearer
- **Payment**: Paymob API
- **SMS**: Configurable provider
- **Email**: SMTP/SendGrid

### DevOps

- **Frontend Hosting**: Vercel
- **Backend Hosting**: MonsterASP.NET
- **Version Control**: Git + GitHub
- **CI/CD**: GitHub Actions (planned)

---

## 🏗️ Architecture 


### Google Sheets Setup

1. Create Google Cloud Project
2. Enable Google Sheets API
3. Create Service Account and download credentials
4. Create Google Sheet with required structure
5. Share sheet with service account email
6. Copy `appsettings.Example.json` to `appsettings.json`
7. Add your Spreadsheet ID to `appsettings.json`
8. Place `credentials.json` in `Jahez.API/Credentials/`
