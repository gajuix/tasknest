import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Placeholder — DUR 17'de tam implementasyon. */
@Component({
  selector: 'tn-my-tasks-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="page-title">Görevlerim</h1>
    <p class="page-subtitle">Görev listesi DUR 17'de eklenecek.</p>
  `,
})
export class MyTasksPage {}
