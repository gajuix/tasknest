import {
  ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef,
  ElementRef, OnInit, ViewChild, inject, input, output, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { catchError, of } from 'rxjs';
import { ClickOutsideDirective } from '../../directives/click-outside.directive';
import { AvatarComponent } from '../avatar/avatar.component';
import { ApiConfig } from '../../../core/http/api-config';
import { deriveUsername } from '../../utils/derive-username';
import { ProjectMemberDto } from '../../types/api-types';

@Component({
  selector: 'tn-mention-input',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, ClickOutsideDirective, AvatarComponent],
  template: `
    <div class="mention-wrapper" tnClickOutside (clickOutside)="closeSuggestions()">
      <textarea
        #textarea
        class="input mention-textarea"
        [placeholder]="placeholder()"
        [rows]="minRows()"
        [(ngModel)]="value"
        (input)="onInput($event)"
        (keydown)="onKeyDown($event)"
      ></textarea>

      @if (showSuggestions() && suggestions().length) {
        <div class="mention-dropdown">
          @for (member of suggestions(); track member.userId; let i = $index) {
            <button
              class="mention-item"
              [class.active]="i === activeIndex()"
              type="button"
              (mousedown)="selectMember(member, $event)"
            >
              <tn-avatar
                [user]="{ firstName: member.firstName, lastName: member.lastName, avatarUrl: member.avatarUrl }"
                [size]="24"
              />
              <span class="mention-name">{{ member.firstName }} {{ member.lastName }}</span>
              <span class="mention-username">&#64;{{ memberUsername(member) }}</span>
            </button>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .mention-wrapper { position: relative; }

    .mention-textarea {
      resize: vertical;
      min-height: 72px;
      font-size: 14px;
      line-height: 1.5;
    }

    .mention-dropdown {
      position: absolute;
      bottom: calc(100% + 4px);
      left: 0;
      min-width: 220px;
      max-height: 200px;
      overflow-y: auto;
      background: var(--bg-card);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      box-shadow: var(--shadow-md);
      z-index: var(--z-dropdown);
    }

    .mention-item {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      width: 100%;
      padding: 8px var(--space-3);
      background: none;
      border: none;
      cursor: pointer;
      text-align: left;
      transition: background 120ms;

      &:hover, &.active { background: var(--bg-subtle); }
    }

    .mention-name { font-size: 13px; font-weight: 500; color: var(--text-primary); }
    .mention-username { font-size: 12px; color: var(--text-tertiary); margin-left: auto; }
  `],
})
export class MentionInputComponent implements OnInit {
  projectId   = input.required<string>();
  placeholder = input('Yorum yaz... @mention için @ kullan');
  minRows     = input(3);

  valueChange = output<string>();
  submit      = output<string>();

  @ViewChild('textarea') private textareaRef?: ElementRef<HTMLTextAreaElement>;

  private http        = inject(HttpClient);
  private cdr         = inject(ChangeDetectorRef);
  private api         = inject(ApiConfig);
  private destroyRef  = inject(DestroyRef);

  protected value           = '';
  protected showSuggestions = signal(false);
  protected suggestions     = signal<ProjectMemberDto[]>([]);
  protected activeIndex     = signal(0);

  private allMembers: ProjectMemberDto[] = [];
  private mentionStartPos = -1;

  ngOnInit(): void {
    this.loadMembers();
  }

  private loadMembers(): void {
    this.http.get<{ members: ProjectMemberDto[] }>(
      `${this.api.baseUrl}/api/projects/${this.projectId()}`
    ).pipe(
      catchError(() => of({ members: [] })),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(res => {
      this.allMembers = (res as any).members ?? [];
    });
  }

  protected memberUsername(m: ProjectMemberDto): string {
    return deriveUsername(m.firstName, m.lastName);
  }

  getValue(): string { return this.value; }
  setValue(v: string): void { this.value = v; this.cdr.markForCheck(); }
  clear(): void { this.value = ''; this.closeSuggestions(); this.cdr.markForCheck(); }

  protected onInput(event: Event): void {
    const textarea = event.target as HTMLTextAreaElement;
    const cursorPos = textarea.selectionStart;
    const textBefore = textarea.value.substring(0, cursorPos);

    // @ karakterini ara (boşluk veya satır başından itibaren)
    const atMatch = textBefore.match(/(^|[\s\n])@([a-zA-Z0-9ıİşŞğĞçÇöÖüÜ.]*)$/);

    if (atMatch) {
      const query = atMatch[2].toLowerCase();
      this.mentionStartPos = textBefore.lastIndexOf('@');

      const filtered = this.allMembers.filter(m =>
        deriveUsername(m.firstName, m.lastName).startsWith(query) ||
        m.firstName.toLowerCase().startsWith(query) ||
        m.lastName.toLowerCase().startsWith(query)
      );

      this.suggestions.set(filtered.slice(0, 6));
      this.activeIndex.set(0);
      this.showSuggestions.set(filtered.length > 0);
    } else {
      this.closeSuggestions();
    }

    this.valueChange.emit(this.value);
  }

  protected onKeyDown(event: KeyboardEvent): void {
    if (!this.showSuggestions()) {
      // Ctrl+Enter → submit
      if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
        event.preventDefault();
        if (this.value.trim()) this.submit.emit(this.value.trim());
      }
      return;
    }

    const list = this.suggestions();

    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        this.activeIndex.set(Math.min(this.activeIndex() + 1, list.length - 1));
        break;
      case 'ArrowUp':
        event.preventDefault();
        this.activeIndex.set(Math.max(this.activeIndex() - 1, 0));
        break;
      case 'Enter':
        if (!event.ctrlKey && !event.metaKey) {
          event.preventDefault();
          if (list[this.activeIndex()]) this.insertMention(list[this.activeIndex()]);
        }
        break;
      case 'Escape':
        this.closeSuggestions();
        break;
    }
  }

  protected selectMember(member: ProjectMemberDto, event: Event): void {
    event.preventDefault(); // mousedown → blur önle
    this.insertMention(member);
  }

  private insertMention(member: ProjectMemberDto): void {
    const username  = deriveUsername(member.firstName, member.lastName);
    const before    = this.value.substring(0, this.mentionStartPos);
    const after     = this.value.substring(
      this.textareaRef?.nativeElement.selectionStart ?? this.value.length
    );

    this.value = `${before}@${username} ${after}`;
    this.closeSuggestions();
    this.valueChange.emit(this.value);

    // Cursor'u mention sonrasına taşı
    const newPos = before.length + username.length + 2;
    setTimeout(() => {
      const el = this.textareaRef?.nativeElement;
      if (el) { el.focus(); el.setSelectionRange(newPos, newPos); }
    }, 10);
  }

  protected closeSuggestions(): void {
    this.showSuggestions.set(false);
    this.suggestions.set([]);
    this.activeIndex.set(0);
  }
}
