import { Component, HostListener, inject, input, isDevMode } from '@angular/core';
import { Router } from '@angular/router';

/**
 * PROTOTYPE: a floating bar to flip between a page's UI variants (?variant=). Never shown in a production build.
 */
@Component({
  selector: 'app-prototype-switcher',
  template: `
    @if (dev) {
      <div class="bar" role="toolbar" aria-label="Prototype variants">
        <button type="button" (click)="step(-1)" aria-label="Previous variant">←</button>
        <span>{{ current() }} · {{ names()[variants().indexOf(current())] }}</span>
        <button type="button" (click)="step(1)" aria-label="Next variant">→</button>
      </div>
    }
  `,
  styles: `
    .bar {
      position: fixed;
      bottom: 16px;
      left: 50%;
      transform: translateX(-50%);
      z-index: 10000;
      display: flex;
      gap: 12px;
      align-items: center;
      padding: 6px 14px;
      border-radius: 999px;
      background: #111;
      color: #fff;
      font: 600 13px system-ui;
      box-shadow: 0 4px 16px rgb(0 0 0 / 40%);
    }
    button {
      all: unset;
      cursor: pointer;
      padding: 0 6px;
      font-size: 16px;
    }
  `,
})
export class PrototypeSwitcher {
  private readonly router = inject(Router);
  protected readonly dev = isDevMode();
  readonly variants = input.required<string[]>();
  readonly names = input.required<string[]>();
  readonly current = input.required<string>();

  protected step(by: number): void {
    const all = this.variants();
    const next = all[(all.indexOf(this.current()) + by + all.length) % all.length];
    void this.router.navigate([], {
      queryParams: { variant: next },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  @HostListener('document:keydown', ['$event'])
  protected key(event: KeyboardEvent): void {
    const target = event.target as HTMLElement | null;
    if (target?.closest('input, textarea, [contenteditable]')) return;
    if (event.key === 'ArrowLeft') this.step(-1);
    if (event.key === 'ArrowRight') this.step(1);
  }
}
