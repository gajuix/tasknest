import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

interface AvatarUser {
  firstName: string;
  lastName: string;
  avatarUrl?: string | null;
}

/** Kullanıcı avatarı. avatarUrl varsa resim, yoksa initials gösterir. */
@Component({
  selector: 'tn-avatar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (user()?.avatarUrl) {
      <img
        [src]="user()!.avatarUrl!"
        [alt]="initials()"
        [style.width.px]="size()"
        [style.height.px]="size()"
        [style.font-size.px]="size() * 0.4"
        class="avatar-img"
      />
    } @else {
      <div
        class="avatar-fallback"
        [style.width.px]="size()"
        [style.height.px]="size()"
        [style.font-size.px]="size() * 0.38"
        [attr.aria-label]="initials()"
      >{{ initials() }}</div>
    }
  `,
  styles: [`
    :host { display: inline-flex; }

    .avatar-img {
      border-radius: 50%;
      object-fit: cover;
      display: block;
    }

    .avatar-fallback {
      border-radius: 50%;
      background: var(--bg-muted);
      color: var(--text-secondary);
      display: flex;
      align-items: center;
      justify-content: center;
      font-weight: 500;
      text-transform: uppercase;
      user-select: none;
      flex-shrink: 0;
    }
  `],
})
export class AvatarComponent {
  user = input<AvatarUser | null>(null);
  size = input<number>(32);

  protected initials = computed(() => {
    const u = this.user();
    if (!u) return '?';
    return (u.firstName?.[0] ?? '') + (u.lastName?.[0] ?? '');
  });
}
