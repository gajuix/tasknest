import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Placeholder — DUR 17'de tam implementasyon. */
@Component({
  selector: 'tn-members-list-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="page-title">Üyeler</h1>
    <p class="page-subtitle">Üye yönetimi DUR 17'de eklenecek.</p>
  `,
})
export class MembersListPage {}
