import { Injectable } from '@angular/core';
import QRCode from 'qrcode';

@Injectable({ providedIn: 'root' })
export class QrService {

  // Generate QR as Data URL (base64 image)
  async generateDataUrl(text: string, size = 256): Promise<string> {
    return QRCode.toDataURL(text, {
      width:  size,
      margin: 2,
      color: {
        dark:  '#121212',
        light: '#FFFFFF'
      },
      errorCorrectionLevel: 'H'
    });
  }

  // Generate QR as Canvas element
  async generateCanvas(
    canvas: HTMLCanvasElement,
    text: string,
    size = 256
  ): Promise<void> {
    await QRCode.toCanvas(canvas, text, {
      width:  size,
      margin: 2,
      color: {
        dark:  '#121212',
        light: '#FFFFFF'
      }
    });
  }

  // Download QR as PNG
  async downloadQR(text: string, filename = 'qrcode'): Promise<void> {
    const dataUrl = await this.generateDataUrl(text, 512);
    const a       = document.createElement('a');
    a.href        = dataUrl;
    a.download    = `${filename}.png`;
    a.click();
  }
}