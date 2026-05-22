# TaskNest — Design System

> **Felsefe:** Minimal, sade, Linear/Notion/Vercel tarzı. Görünmez profesyonellik. "AI yapmış" hissi bırakmaz.

**Hedef:** Junior bir developer'ın CV'sinde "ben tasarladım" diyebileceği bir UI. Recruiter görür, "ciddi proje" der.

---

## 1. Felsefe — Yasak ve Tercih

### ❌ YASAK (AI generated tarzı görmek istemiyoruz)
- Gradient background'lar (`linear-gradient`, `bg-gradient-to-r` yok)
- Glassmorphism (`backdrop-filter: blur`, şeffaf cam yok)
- Glow / floating shadow efektleri
- 5+ farklı renk birden
- Emoji bombardımanı (sadece anlamlı yerlerde 1-2)
- Animasyonlu sayaçlar, parlayan butonlar
- "Awesome" / "Amazing" tarzı CTA metinler
- Neon border, curved cards
- AI generated illüstrasyonlar / stok görseller
- Renk kullanımıyla durum bildirme (sadece kırmızı = hata)

### ✅ TERCİH
- **Düz beyaz** background
- **Tek primary renk** (slate-900, neredeyse siyah)
- **Tek accent renk** (sadece butonlarda + linklerde — blue-600)
- **Subtil border'lar** — shadow değil
- **Sans-serif font** — Inter veya system font stack
- **Generous whitespace** — sıkıştırma yok
- **Outline ikonlar** — Lucide veya Heroicons (filled değil)
- **Minimal hover** — opacity veya background değişimi
- **Tutarlı border radius** — 6px her yerde

---

## 2. Renk Paleti

CSS değişken olarak tanımlanır (`styles.scss` global). Dark mode geçişi için variable kullanıyoruz.

### Light Mode (Default)

```scss
:root {
  // Backgrounds
  --bg-page: #FFFFFF;
  --bg-card: #FFFFFF;
  --bg-subtle: #F9FAFB;          // slate-50, hover background
  --bg-muted: #F3F4F6;           // slate-100, disabled / placeholder bg
  --bg-overlay: rgba(15, 23, 42, 0.4);  // modal overlay

  // Borders
  --border-default: #E5E7EB;     // slate-200
  --border-strong: #D1D5DB;      // slate-300, focused inputs
  --border-subtle: #F3F4F6;      // ayırıcı çizgiler

  // Text
  --text-primary: #0F172A;       // slate-900, ana metin
  --text-secondary: #475569;     // slate-600, yardımcı metin
  --text-tertiary: #94A3B8;      // slate-400, placeholder / disabled
  --text-inverse: #FFFFFF;       // primary button text

  // Brand / Accent (TEK accent renk)
  --accent: #2563EB;             // blue-600
  --accent-hover: #1D4ED8;       // blue-700
  --accent-subtle: #EFF6FF;      // blue-50 (selection bg)
  --accent-border: #DBEAFE;      // blue-100

  // Semantic (durum renkleri, sadece anlamlı yerlerde)
  --success: #16A34A;            // green-600
  --success-subtle: #F0FDF4;     // green-50
  --warning: #D97706;            // amber-600
  --warning-subtle: #FFFBEB;     // amber-50
  --danger: #DC2626;             // red-600
  --danger-subtle: #FEF2F2;      // red-50
  --info: #0284C7;               // sky-600
  --info-subtle: #F0F9FF;        // sky-50

  // Shadow (SADECE modal/dropdown'da)
  --shadow-sm: 0 1px 2px 0 rgba(0, 0, 0, 0.05);
  --shadow-md: 0 4px 6px -1px rgba(0, 0, 0, 0.05), 0 2px 4px -2px rgba(0, 0, 0, 0.04);
  --shadow-lg: 0 10px 15px -3px rgba(0, 0, 0, 0.06), 0 4px 6px -4px rgba(0, 0, 0, 0.04);
}
```

### Dark Mode (Gelecek — Şimdi Sadece Variable Tanımı)

```scss
[data-theme="dark"] {
  --bg-page: #0F172A;
  --bg-card: #1E293B;
  --bg-subtle: #1E293B;
  --bg-muted: #334155;
  --bg-overlay: rgba(0, 0, 0, 0.6);

  --border-default: #334155;
  --border-strong: #475569;
  --border-subtle: #1E293B;

  --text-primary: #F1F5F9;
  --text-secondary: #CBD5E1;
  --text-tertiary: #64748B;

  --accent: #3B82F6;
  --accent-hover: #60A5FA;
  --accent-subtle: #1E3A8A;

  // ... semantic renkleri da dark için ayarlanır
}
```

**MVP'de dark mode aktif edilmez.** Sadece variable yapısı hazır olsun ki Phase 5 sonu / Phase 6'da `data-theme="dark"` body attribute'u ile açılabilsin.

### Kullanım Kuralları

- **Renkle anlam taşıma:** Sadece `--danger` (hata), `--success` (başarı), `--warning` (uyarı). Mavi rengi sadece "tıklanabilir / önemli aksiyon" için.
- **Accent renk asla 2'den fazla yerde aynı anda görünmez.** Buton + link = OK. Buton + link + badge = NO.
- **Tag/Label renkleri** task label'ları için ayrı bir paletten — kullanıcı seçer (`#7C3AED`, `#16A34A` vb.). Bunlar entity'ye bağlı, design system'in dışında.

---

## 3. Tipografi

### Font Family

```scss
--font-sans: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', 
             Roboto, Oxygen, Ubuntu, Cantarell, sans-serif;
--font-mono: ui-monospace, 'SF Mono', Monaco, 'Cascadia Code', 
             'Roboto Mono', monospace;
```

**Inter** Google Fonts'tan yüklenir (`index.html` `<link>`). Yedek olarak system font stack.

### Type Scale

```scss
// Pixel cinsinden, rem hesabı 16px base
--text-xs:   12px;   // line-height: 16px — küçük yardımcı metin, badge
--text-sm:   14px;   // line-height: 20px — ana body metin
--text-base: 16px;   // line-height: 24px — büyük body, form inputs
--text-lg:   18px;   // line-height: 28px — alt başlık
--text-xl:   20px;   // line-height: 28px — kart başlık
--text-2xl:  24px;   // line-height: 32px — sayfa başlık
--text-3xl:  30px;   // line-height: 36px — hero başlık (sadece dashboard'da)
```

### Font Weight

**Sadece 3 weight kullanılır** — daha fazla aşırı:
- `400` (Regular) — body text
- `500` (Medium) — button, link, table header
- `600` (Semibold) — başlıklar, vurgular

`700+` weight yok. "Bold" gerekirse `600` yeterli.

### Letter Spacing

- Body: `0` (default)
- Heading: `-0.01em` (hafif sıkıştırma, daha şık)
- All caps (badge, label): `0.05em`

### Line Height

- Heading: `1.2` (sıkı)
- Body: `1.5` (rahat okuma)
- Code: `1.6` (kod blokları)

---

## 4. Spacing & Layout

### Spacing Scale (Tailwind benzeri, 4px base)

```scss
--space-0:  0;
--space-1:  4px;
--space-2:  8px;
--space-3:  12px;
--space-4:  16px;
--space-5:  20px;
--space-6:  24px;
--space-8:  32px;
--space-10: 40px;
--space-12: 48px;
--space-16: 64px;
--space-20: 80px;
```

### Container Widths

```scss
--container-sm:  640px;
--container-md:  768px;
--container-lg:  1024px;
--container-xl:  1280px;
--container-2xl: 1440px;

--sidebar-width: 240px;
--sidebar-collapsed-width: 56px;
```

### Border Radius

```scss
--radius-sm:   4px;    // küçük badge, tag
--radius-md:   6px;    // DEFAULT — button, input, card
--radius-lg:   8px;    // modal, large card
--radius-full: 9999px; // avatar, pill
```

**Önemli:** Her component'te `--radius-md` (6px) kullanırız. Sadece avatar yuvarlak, modal biraz daha büyük (8px). **Tutarlılık burada kritik.**

---

## 5. Component Patterns

### 5.1 Button

3 variant: `primary`, `secondary`, `ghost`.

```scss
// Tüm butonlar
.btn {
  display: inline-flex;
  align-items: center;
  gap: var(--space-2);
  padding: var(--space-2) var(--space-4);
  font-size: var(--text-sm);
  font-weight: 500;
  line-height: 20px;
  border-radius: var(--radius-md);
  border: 1px solid transparent;
  cursor: pointer;
  transition: background-color 120ms ease, border-color 120ms ease;
  
  &:focus-visible {
    outline: 2px solid var(--accent);
    outline-offset: 2px;
  }
  
  &:disabled {
    opacity: 0.5;
    cursor: not-allowed;
  }
}

// Primary — sadece sayfada 1 tane (asıl aksiyon)
.btn-primary {
  background: var(--accent);
  color: var(--text-inverse);
  
  &:hover { background: var(--accent-hover); }
}

// Secondary — diğer aksiyonlar
.btn-secondary {
  background: var(--bg-card);
  color: var(--text-primary);
  border-color: var(--border-default);
  
  &:hover { background: var(--bg-subtle); }
}

// Ghost — minor aksiyonlar, icon button
.btn-ghost {
  background: transparent;
  color: var(--text-secondary);
  
  &:hover { background: var(--bg-subtle); color: var(--text-primary); }
}

// Boyut
.btn-sm { padding: 6px 12px; font-size: 13px; }
.btn-md { /* default */ }
.btn-lg { padding: 10px 20px; font-size: 15px; }

// Danger variant (silme)
.btn-danger {
  background: var(--danger);
  color: var(--text-inverse);
  &:hover { background: #B91C1C; }
}
```

**Kural:** Her sayfada **maksimum 1 primary buton**. Eğer 2 önemli aksiyon varsa: primary + secondary.

### 5.2 Input

```scss
.input {
  width: 100%;
  padding: var(--space-2) var(--space-3);
  font-size: var(--text-sm);
  color: var(--text-primary);
  background: var(--bg-card);
  border: 1px solid var(--border-default);
  border-radius: var(--radius-md);
  transition: border-color 120ms ease, box-shadow 120ms ease;
  
  &::placeholder { color: var(--text-tertiary); }
  
  &:hover { border-color: var(--border-strong); }
  
  &:focus {
    outline: none;
    border-color: var(--accent);
    box-shadow: 0 0 0 3px var(--accent-subtle);
  }
  
  &:disabled {
    background: var(--bg-muted);
    cursor: not-allowed;
  }
  
  &.has-error {
    border-color: var(--danger);
    &:focus { box-shadow: 0 0 0 3px var(--danger-subtle); }
  }
}

.input-label {
  display: block;
  font-size: 13px;
  font-weight: 500;
  color: var(--text-primary);
  margin-bottom: var(--space-2);
}

.input-helper {
  font-size: 12px;
  color: var(--text-tertiary);
  margin-top: var(--space-1);
}

.input-error {
  font-size: 12px;
  color: var(--danger);
  margin-top: var(--space-1);
}
```

### 5.3 Card

```scss
.card {
  background: var(--bg-card);
  border: 1px solid var(--border-default);
  border-radius: var(--radius-md);
  padding: var(--space-6);
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: var(--space-4);
}

.card-title {
  font-size: var(--text-lg);
  font-weight: 600;
  color: var(--text-primary);
  letter-spacing: -0.01em;
}
```

**Kart shadow YOK.** Sadece border ile ayrılır. (Modal, dropdown, tooltip'te shadow OK.)

### 5.4 Modal / Dialog

```scss
.modal-overlay {
  position: fixed;
  inset: 0;
  background: var(--bg-overlay);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 50;
}

.modal {
  background: var(--bg-card);
  border-radius: var(--radius-lg);  // 8px — büyük
  box-shadow: var(--shadow-lg);
  width: 100%;
  max-width: 480px;
  max-height: 85vh;
  overflow-y: auto;
  padding: var(--space-6);
}
```

### 5.5 Badge / Tag

```scss
.badge {
  display: inline-flex;
  align-items: center;
  padding: 2px 8px;
  font-size: 12px;
  font-weight: 500;
  border-radius: var(--radius-full);  // pill
  background: var(--bg-muted);
  color: var(--text-secondary);
}

.badge-success {
  background: var(--success-subtle);
  color: var(--success);
}

.badge-warning {
  background: var(--warning-subtle);
  color: var(--warning);
}

.badge-danger {
  background: var(--danger-subtle);
  color: var(--danger);
}

.badge-info {
  background: var(--accent-subtle);
  color: var(--accent);
}
```

### 5.6 Table

```scss
.table {
  width: 100%;
  border-collapse: collapse;
  font-size: var(--text-sm);
}

.table th {
  text-align: left;
  font-weight: 500;
  color: var(--text-secondary);
  padding: var(--space-3) var(--space-4);
  border-bottom: 1px solid var(--border-default);
  text-transform: uppercase;
  font-size: 11px;
  letter-spacing: 0.05em;
}

.table td {
  padding: var(--space-3) var(--space-4);
  color: var(--text-primary);
  border-bottom: 1px solid var(--border-subtle);
}

.table tbody tr:hover {
  background: var(--bg-subtle);
}
```

### 5.7 Empty State

```scss
.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: var(--space-12) var(--space-6);
  text-align: center;
}

.empty-state-icon {
  width: 40px;
  height: 40px;
  color: var(--text-tertiary);
  margin-bottom: var(--space-4);
}

.empty-state-title {
  font-size: var(--text-base);
  font-weight: 600;
  color: var(--text-primary);
  margin-bottom: var(--space-1);
}

.empty-state-description {
  font-size: var(--text-sm);
  color: var(--text-secondary);
  max-width: 320px;
  margin-bottom: var(--space-4);
}
```

**Kural:** Empty state asla illüstrasyon **kullanmaz**. Sadece outline ikon + başlık + açıklama + CTA buton.

### 5.8 Loading State

```scss
.skeleton {
  background: linear-gradient(
    90deg,
    var(--bg-muted) 0%,
    var(--bg-subtle) 50%,
    var(--bg-muted) 100%
  );
  background-size: 200% 100%;
  animation: skeleton-shimmer 1.5s ease-in-out infinite;
  border-radius: var(--radius-md);
}

@keyframes skeleton-shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}
```

**Spinner kullanmıyoruz**. Skeleton placeholder daha modern.

İstisna: Button içinde async aksiyon için küçük spinner (16x16px) OK.

---

## 6. Iconography

**Tek bir icon library:** `lucide-angular` veya `@ng-icons/lucide`.

- Outline tarzı
- Default size: 16px (inline) veya 20px (button içinde)
- Color: `currentColor` (parent'tan inherit)
- Stroke-width: 1.5 veya 2 (default 2)

```html
<lucide-icon name="plus" [size]="16"></lucide-icon>
```

**Custom SVG yapmıyoruz** — Lucide'da 1000+ icon var, %99 ihtiyacı karşılar.

---

## 7. Animation & Motion

**Çok az hareket.** Genel kural: 120-200ms ease, sadece state değişimi (hover, focus, expand/collapse).

### Allowed Transitions

```scss
.transition-fast { transition: all 120ms ease; }      // hover, focus
.transition-base { transition: all 200ms ease; }      // expand, collapse
.transition-slow { transition: all 300ms ease; }      // route enter/exit (max)
```

### YASAK

- Bounce effect
- Spring animation
- 500ms+ duration
- Parallax scroll
- Auto-scroll
- Çoklu element aynı anda hareket (stagger sadece liste yüklenirken OK, kısa)

### Drag-drop (Angular CDK)

Built-in animation yeter, custom override yok. Kart sürüklenirken hafif scale (`1.02`) + shadow OK.

---

## 8. Layout Patterns

### App Shell

```
┌─────────────────────────────────────────────────────┐
│ Top Bar (56px height)                               │
│ [Logo] [Workspace Selector]    [Search] [Bell] [👤] │
├──────────┬──────────────────────────────────────────┤
│          │                                          │
│ Sidebar  │  Main Content                            │
│ (240px)  │  ┌────────────────────────────────────┐  │
│          │  │ Page Header                        │  │
│ - Home   │  │ Title + Subtitle + Action          │  │
│ - Projs  │  └────────────────────────────────────┘  │
│ - Tasks  │  ┌────────────────────────────────────┐  │
│ - Team   │  │ Content area                       │  │
│          │  │                                    │  │
│          │  │                                    │  │
│          │  └────────────────────────────────────┘  │
└──────────┴──────────────────────────────────────────┘
```

- **Top bar:** Fixed, white background, 1px alt border
- **Sidebar:** Sticky, collapsible (240px → 56px ikon-only)
- **Main:** Padding `var(--space-8)`, max-width `var(--container-xl)`

### Auth Pages (Login, Register)

```
┌─────────────────────────────────────────────────────┐
│                                                     │
│                                                     │
│              ┌──────────────────────┐               │
│              │  TaskNest            │               │
│              │                      │               │
│              │  Sign in to continue │               │
│              │                      │               │
│              │  Email               │               │
│              │  [_______________]   │               │
│              │                      │               │
│              │  Password            │               │
│              │  [_______________]   │               │
│              │                      │               │
│              │  [   Sign in   ]     │               │
│              │                      │               │
│              │  ─── or ───          │               │
│              │  Create new account  │               │
│              └──────────────────────┘               │
│                                                     │
└─────────────────────────────────────────────────────┘
```

- Centered card, max-width 400px
- White background page (no fancy hero)
- Just the form + minimal branding

### Board (Kanban) Page

```
┌─────────────────────────────────────────────────────────┐
│ Top Bar                                                 │
├──────┬──────────────────────────────────────────────────┤
│      │ Project Name > Board Name              [+] [⚙]  │
│ Side │ ──────────────────────────────────────────────── │
│ bar  │                                                  │
│      │ ┌─────────┐ ┌─────────┐ ┌─────────┐ ┌─────────┐ │
│      │ │ To Do   │ │ Doing   │ │ Review  │ │ Done    │ │
│      │ │  (4)    │ │  (2)    │ │  (1)    │ │  (8)    │ │
│      │ │         │ │         │ │         │ │         │ │
│      │ │ ┌─────┐ │ │ ┌─────┐ │ │ ┌─────┐ │ │ ┌─────┐ │ │
│      │ │ │Task │ │ │ │Task │ │ │ │Task │ │ │ │Task │ │ │
│      │ │ └─────┘ │ │ └─────┘ │ │ └─────┘ │ │ └─────┘ │ │
│      │ │ ┌─────┐ │ │ ┌─────┐ │ │         │ │ ┌─────┐ │ │
│      │ │ │Task │ │ │ │Task │ │ │         │ │ │Task │ │ │
│      │ │ └─────┘ │ │ └─────┘ │ │         │ │ └─────┘ │ │
│      │ │  [+]    │ │  [+]    │ │  [+]    │ │  [+]    │ │
│      │ └─────────┘ └─────────┘ └─────────┘ └─────────┘ │
└──────┴──────────────────────────────────────────────────┘
```

- Lists horizontal scroll
- Each list: 280px width
- Cards inside: subtil border, no shadow

---

## 9. Responsive Breakpoints

```scss
--breakpoint-sm: 640px;
--breakpoint-md: 768px;
--breakpoint-lg: 1024px;
--breakpoint-xl: 1280px;
```

### Behavior

- **< 768px (mobile):** Sidebar hidden, hamburger menu, full-width modals
- **768-1024px (tablet):** Sidebar collapsible, vertical task layout
- **> 1024px (desktop):** Full layout

**MVP'de desktop-first.** Mobile responsive **opsiyonel polish** (Phase 5 sonu). Recruiter çoğunlukla desktop'tan bakar.

---

## 10. Accessibility (A11Y)

### Minimum Standartlar

- **Contrast:** AA seviyesi (text vs background ≥ 4.5:1) — Slate-900 ve white zaten WCAG AAA
- **Focus visible:** Her interactive element için outline (`outline: 2px solid var(--accent)`)
- **Keyboard nav:** Tab order doğru, escape ile modal kapanır
- **Aria labels:** Icon button'larda `aria-label`, modal'da `aria-labelledby`
- **Form labels:** Her input'un `<label>`'ı veya `aria-label`'ı olmalı
- **Skip link:** "Skip to main content" link sayfa başında

### Color Blindness

Renkle anlam taşıma minimum:
- Hata: kırmızı border + hata ikonu + metin
- Başarı: yeşil ikon + "Saved" metin
- Sadece kırmızı/yeşil ile durum belirtme **yasak**.

---

## 11. Implementation Notes

### Angular Material Override

Angular Material kullanıyoruz ama varsayılan Material temasını **agresif şekilde override** ediyoruz.

`src/styles.scss`:

```scss
@use '@angular/material' as mat;

// Custom palette — koyu siyah (slate-900)
$tasknest-primary: mat.define-palette(mat.$slate-palette, 900);
$tasknest-accent:  mat.define-palette(mat.$blue-palette, 600);
$tasknest-warn:    mat.define-palette(mat.$red-palette, 600);

$tasknest-theme: mat.define-light-theme((
  color: (
    primary: $tasknest-primary,
    accent: $tasknest-accent,
    warn: $tasknest-warn
  ),
  typography: mat.define-typography-config(
    $font-family: 'Inter, -apple-system, sans-serif',
    $headline-1: mat.define-typography-level(30px, 36px, 600),
    $body-1: mat.define-typography-level(14px, 20px, 400)
  ),
  density: -1  // Material 18'de daha kompakt (default 0)
));

@include mat.all-component-themes($tasknest-theme);
```

**Material component'leri kullanırken:**
- `<mat-form-field appearance="outline">` — sadece outline (filled değil)
- `<mat-button>` — Material default'unu **kullanma**, bizim `.btn` class'ı kullan
- `<mat-table>` — bizim `.table` class'ı override eder
- `<mat-dialog>` — sadece behavior için (focus trap, escape), stil bizim

### Tailwind Hayır

Tailwind kullanmıyoruz. Sebep:
- 2 farklı stil sistemi karışıklığı (Material class + Tailwind class)
- SCSS variable yapısı zaten yeterli
- Class isim ezbere bilgisi gerek (`mt-4 mb-8 px-6`)

Bunun yerine: SCSS modules, BEM benzeri naming, design token CSS variables.

### Custom Components (yazılması gerekenler)

Material'da olmayan ama bize lazım:
- `<tn-board-list>` — kanban column
- `<tn-task-card>` — task kartı (draggable)
- `<tn-mention-input>` — @mention destekli textarea
- `<tn-avatar>` — kullanıcı avatar (gravatar fallback)
- `<tn-empty-state>` — empty state component
- `<tn-page-header>` — sayfa başlığı + action area

`tn-` prefix tutarlılık için (TaskNest).

---

## 12. Don't Be This (Kötü Örnekler)

Bu kararlar **YANLIŞ** olur, AI generated tarzı doğurur:

### ❌ Kötü 1: Gradient Hero
```scss
.hero {
  background: linear-gradient(135deg, #667EEA 0%, #764BA2 100%);
  color: white;
  padding: 80px;
}
```

**Doğrusu:** Beyaz background, siyah text, küçük subtitle.

### ❌ Kötü 2: Floating Action Button
```scss
.fab {
  position: fixed;
  bottom: 24px;
  right: 24px;
  background: linear-gradient(45deg, blue, purple);
  box-shadow: 0 8px 24px rgba(102, 126, 234, 0.4);
  border-radius: 50%;
}
```

**Doğrusu:** Top bar'da veya page header'da normal "New Task" buton.

### ❌ Kötü 3: Çok Emoji
```html
<h1>🚀 Welcome back, Ahmet! 👋</h1>
<p>Let's create something amazing today! ✨</p>
```

**Doğrusu:**
```html
<h1>Welcome back, Ahmet</h1>
<p>You have 3 tasks due this week.</p>
```

### ❌ Kötü 4: Card Hover Glow
```scss
.card:hover {
  box-shadow: 0 20px 40px rgba(99, 102, 241, 0.3);
  transform: translateY(-4px);
}
```

**Doğrusu:**
```scss
.card:hover {
  background: var(--bg-subtle);  // çok hafif renk değişimi
}
```

### ❌ Kötü 5: Renkli Status Badge Bombardımanı
```html
<span class="badge bg-purple">New</span>
<span class="badge bg-pink">Hot</span>
<span class="badge bg-cyan">Trending</span>
<span class="badge bg-gradient-to-r from-blue-500 to-purple-500">Premium</span>
```

**Doğrusu:** Sadece anlamlı durumlar — `Active`, `Archived`, `Overdue`. Renk semantic.

---

## 13. Inspiration References

İlham almak gerekirse şu ürünlere bak:

- **Linear.app** — minimal, hızlı, profesyonel
- **Vercel Dashboard** — sade, fonksiyonel
- **Notion** — okunabilir, yumuşak
- **Stripe Dashboard** — temiz, ciddi
- **GitHub** — geleneksel, güvenilir

Bu listede **dribbble shot'ları yok** — sebep var. Dribbble tasarımlar güzel görünür ama production'da kullanılmaz. Bunlar gerçekten kullanılan ürünler.

---

## 14. Checklist — Bir Component Tasarlarken

Cline veya sen bir yeni component eklerken sor:

- [ ] CSS variable kullanıldı mı (hardcoded renk var mı)?
- [ ] Spacing scale'den mi gidiyor (rastgele px değil)?
- [ ] Font weight 400/500/600 dışında mı (varsa düzelt)?
- [ ] Hover state subtil mi (glow yok)?
- [ ] Focus state görünüyor mu (accessibility)?
- [ ] Loading state var mı (skeleton)?
- [ ] Empty state var mı?
- [ ] Error state var mı?
- [ ] Mobile'da bozulmuyor mu (768px breakpoint)?
- [ ] Aria label var mı (icon button'lar için)?

10/10 ise component design system'e uyumlu.

---

## 15. Sonuç

Bu design system **sade görünüp ciddi olmayı** hedefliyor. Hiçbir trend takip etmez. 5 yıl sonra hala kötü gözükmez.

Recruiter şunu hissetmeli:
> *"Bu junior değil mid-level developer tarafından yapılmış. Tasarım kararlarını sebepleri ile vermiş."*

Bu design system bunu mümkün kılar. Gerisi disiplin meselesi.
