import { Directive, ElementRef, EventEmitter, HostListener, Output, inject } from '@angular/core';

/** Direktif'in yerleştirildiği element dışına tıklandığında olay fırlatır. */
@Directive({ selector: '[tnClickOutside]', standalone: true })
export class ClickOutsideDirective {
  @Output() clickOutside = new EventEmitter<void>();

  private el = inject(ElementRef);

  @HostListener('document:mousedown', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.el.nativeElement.contains(event.target as Node)) {
      this.clickOutside.emit();
    }
  }
}
