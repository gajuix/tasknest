import {
  ChangeDetectionStrategy, Component, DestroyRef, OnInit,
  inject, input, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval, Subscription } from 'rxjs';
import { LucidePlay, LucideSquare } from '@lucide/angular';
import { TimeEntryService } from '../../../features/tasks/time-entry.service';
import { TimeEntryDto, TimeEntrySummaryDto } from '../../../shared/types/api-types';

/** Saniye cinsinden süreyi "1s 30dk" veya "2s" formatına çevirir. */
function formatDuration(seconds: number): string {
  if (seconds < 60) return `${seconds}sn`;
  const m = Math.floor(seconds / 60);
  if (m < 60) return `${m}dk`;
  const h = Math.floor(m / 60);
  const rem = m % 60;
  return rem > 0 ? `${h}s ${rem}dk` : `${h}s`;
}

@Component({
  selector: 'tn-time-entry-widget',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LucidePlay, LucideSquare],
  template: `
    <div class="te-section">
      <div class="te-header">
        <span class="section-label">Zaman</span>
        <span class="te-total">{{ formatDuration(totalSeconds()) }}</span>
      </div>

      <!-- Çalışan timer -->
      @if (runningEntry()) {
        <div class="te-running">
          <span class="te-running-dot"></span>
          <span class="te-elapsed">{{ formatDuration(elapsed()) }}</span>
          <button class="btn btn-secondary btn-sm" (click)="stop()" [disabled]="loading()">
            <svg lucideSquare [size]="12" /> Durdur
          </button>
        </div>
      } @else {
        <button class="btn btn-ghost btn-sm te-start-btn" (click)="start()" [disabled]="loading()">
          <svg lucidePlay [size]="13" /> Başla
        </button>
      }

      <!-- Son girişler -->
      @if (summary()?.entries?.length) {
        <div class="te-entries">
          @for (e of summary()!.entries.slice(0, 3); track e.id) {
            <div class="te-entry">
              <span class="te-entry-dur">{{ formatDuration(e.durationSeconds) }}</span>
              <span class="te-entry-note">{{ e.note || '—' }}</span>
            </div>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .te-section { display: flex; flex-direction: column; gap: var(--space-2); }

    .te-header { display: flex; align-items: center; justify-content: space-between; }

    .section-label {
      font-size: 12px; font-weight: 600; text-transform: uppercase;
      letter-spacing: 0.05em; color: var(--text-secondary);
    }

    .te-total { font-size: 13px; font-weight: 600; color: var(--text-primary); }

    .te-running {
      display: flex; align-items: center; gap: var(--space-2);
      padding: var(--space-2) var(--space-3);
      background: var(--success-subtle);
      border-radius: var(--radius-md);
    }

    .te-running-dot {
      width: 6px; height: 6px;
      border-radius: 50%;
      background: var(--success);
      flex-shrink: 0;
    }

    .te-elapsed { font-size: 13px; font-weight: 600; color: var(--success); flex: 1; }

    .te-start-btn { font-size: 13px; color: var(--text-secondary); }

    .te-entries { display: flex; flex-direction: column; gap: 2px; margin-top: 4px; }

    .te-entry {
      display: flex; gap: var(--space-2);
      font-size: 12px; color: var(--text-tertiary);
      padding: 2px 0;
    }

    .te-entry-dur { font-weight: 500; color: var(--text-secondary); min-width: 40px; }
  `],
})
export class TimeEntryWidgetComponent implements OnInit {
  taskId = input.required<string>();

  private svc        = inject(TimeEntryService);
  private destroyRef = inject(DestroyRef);

  protected runningEntry = signal<TimeEntryDto | null>(null);
  protected summary      = signal<TimeEntrySummaryDto | null>(null);
  protected loading      = signal(false);
  protected elapsed      = signal(0);
  protected totalSeconds = signal(0);
  protected readonly formatDuration = formatDuration;

  private timerSub?: Subscription;

  ngOnInit(): void {
    this.svc.running$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(e => {
      const isThisTask = e?.taskItemId === this.taskId();
      this.runningEntry.set(isThisTask ? e : null);
      if (isThisTask && e) this.startTimer(e);
      else this.stopTimer();
    });

    this.svc.loadRunning().pipe(takeUntilDestroyed(this.destroyRef)).subscribe();

    this.svc.getByTask(this.taskId()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(s => {
      this.summary.set(s);
      this.totalSeconds.set(s.totalSeconds);
    });
  }

  private startTimer(entry: TimeEntryDto): void {
    this.stopTimer();
    const startMs = new Date(entry.startedAt).getTime();
    this.elapsed.set(Math.floor((Date.now() - startMs) / 1000));
    this.timerSub = interval(1000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.elapsed.update(v => v + 1);
    });
  }

  private stopTimer(): void {
    this.timerSub?.unsubscribe();
    this.timerSub = undefined;
    this.elapsed.set(0);
  }

  protected start(): void {
    this.loading.set(true);
    this.svc.start({ taskItemId: this.taskId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.loading.set(false), error: () => this.loading.set(false) });
  }

  protected stop(): void {
    const entry = this.runningEntry();
    if (!entry) return;
    this.loading.set(true);
    this.svc.stop(entry.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: stopped => {
          this.totalSeconds.update(v => v + stopped.durationSeconds);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }
}
