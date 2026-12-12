import { Component, HostListener, input, isDevMode, signal } from '@angular/core';

// PROTOTYPE, throw away: switches ?variant= on the current page.
export const prototypeVariant = signal(
  new URLSearchParams(window.location.search).get('variant') ?? 'A',
);

@Component({
  selector: 'app-prototype-switcher',
  template: `
    @if (dev) {
      <div class="bar">
        <button type="button" (click)="step(-1)" aria-label="Previous variant">←</button>
        <span>{{ variant() }} ({{ names()[variant()] ?? '' }})</span>
        <button type="button" (click)="step(1)" aria-label="Next variant">→</button>
      </div>
    }
  `,
  styles: `
    .bar {
      position: fixed;
      bottom: 16px;
      left: 50%;
      z-index: 10000;
      display: flex;
      gap: 12px;
      align-items: center;
      padding: 6px 14px;
      border-radius: 999px;
      background: #ff00aa;
      color: #fff;
      font: 600 14px system-ui;
      box-shadow: 0 4px 16px rgb(0 0 0 / 40%);
      transform: translateX(-50%);
    }

    button {
      border: none;
      background: none;
      color: inherit;
      font: inherit;
      font-size: 18px;
      cursor: pointer;
    }
  `,
})
export class PrototypeSwitcher {
  readonly names = input.required<Record<string, string>>();
  protected readonly variant = prototypeVariant;
  protected readonly dev = isDevMode();

  protected step(by: number): void {
    const keys = Object.keys(this.names());
    const next = keys[(keys.indexOf(this.variant()) + by + keys.length) % keys.length];
    const url = new URL(window.location.href);
    url.searchParams.set('variant', next);
    history.replaceState(history.state, '', url);
    this.variant.set(next);
  }

  @HostListener('document:keydown', ['$event'])
  protected key(event: KeyboardEvent): void {
    const target = event.target as HTMLElement | null;
    if (target?.closest('input, textarea, [contenteditable]')) return;
    if (event.key === 'ArrowLeft') this.step(-1);
    if (event.key === 'ArrowRight') this.step(1);
  }
}
