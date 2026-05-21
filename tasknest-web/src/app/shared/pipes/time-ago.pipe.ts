import { Pipe, PipeTransform } from '@angular/core';

/** Tarih farkını Türkçe "X dakika önce" formatında döner. */
@Pipe({ name: 'timeAgo', standalone: true, pure: false })
export class TimeAgoPipe implements PipeTransform {
  transform(value: string | Date | null | undefined): string {
    if (!value) return '';

    const date   = typeof value === 'string' ? new Date(value) : value;
    const now    = new Date();
    const diffMs = now.getTime() - date.getTime();
    const diffS  = Math.floor(diffMs / 1000);
    const diffM  = Math.floor(diffS / 60);
    const diffH  = Math.floor(diffM / 60);
    const diffD  = Math.floor(diffH / 24);

    if (diffS < 60)  return 'az önce';
    if (diffM < 60)  return `${diffM} dakika önce`;
    if (diffH < 24)  return `${diffH} saat önce`;
    if (diffD < 7)   return `${diffD} gün önce`;

    return date.toLocaleDateString('tr-TR', { day: 'numeric', month: 'long', year: 'numeric' });
  }
}
