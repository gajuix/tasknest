import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Placeholder — DUR 17'de tam implementasyon. */
@Component({
  selector: 'tn-settings-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="page-title">Ayarlar</h1>
    <p class="page-subtitle">Profil ve tenant ayarları DUR 17'de eklenecek.</p>
  `,
})
export class SettingsPage {}
