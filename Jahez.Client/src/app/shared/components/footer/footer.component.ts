import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CommonModule } from '@angular/common';
import { IconComponent } from '../icon/icon.component';

@Component({
  selector: 'app-footer',
  standalone: true,
  imports: [RouterLink, CommonModule, IconComponent],
  templateUrl: './footer.component.html',
  styleUrl: './footer.component.scss',
})
export class FooterComponent {
  currentYear = new Date().getFullYear();

  quickLinks = [
    { label: 'Home',     path: '/' },
    { label: 'Events',   path: '/events' },
    { label: 'Speakers', path: '/speakers' },
  ];

  socialLinks = [
    { name: 'LinkedIn',  url: 'https://www.linkedin.com/company/jahez-eg',         icon: 'linkedin'  },
    { name: 'Instagram', url: 'https://www.instagram.com/jahez.eg/',               icon: 'instagram' },
    { name: 'Facebook',  url: 'https://www.facebook.com/jahez.eg',                 icon: 'facebook'  },
    { name: 'WhatsApp',  url: 'https://chat.whatsapp.com/LKLbqeiHWeWLwsyEHp0edh', icon: 'whatsapp'  },
  ];
}