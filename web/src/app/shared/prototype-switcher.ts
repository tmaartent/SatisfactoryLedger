// PROTOTYPE switcher (mattpocock-skills:prototype, UI branch), throwaway: a floating bar that cycles ?variant= on the
// current route, with arrows and the ←/→ keys. Hidden in production builds. Branch prototype/rail-map only.
import { Component, computed, HostListener, input, isDevMode, inject } from '@angular/core';
import { Router } from '@angular/router';

@Component({
  selector: 'app-prototype-switcher',
  template: `
    @if (shown) {
      <div class="bar" role="toolbar" aria-label="Prototype variants">
        <button type="button" aria-label="Previous variant" (click)="step(-1)">←</button>
        <span>{{ current() }} ({{ names()[current()] }})</span>
        <button type="button" aria-label="Next variant" (click)="step(1)">→</button>
      </div>
    }
  `,
  styles: `
    .bar {
      position: fixed;
      left: 50%;
      bottom: 16px;
      transform: translateX(-50%);
      z-index: 10000;
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 6px 10px;
      border-radius: 999px;
      background: #ff00aa;
      color: #fff;
      font:
        600 14px/1 system-ui,
        sans-serif;
      box-shadow: 0 4px 16px rgb(0 0 0 / 50%);
    }
    button {
      width: 28px;
      height: 28px;
      border: none;
      border-radius: 50%;
      background: rgb(255 255 255 / 25%);
      color: #fff;
      font-size: 16px;
      cursor: pointer;
    }
  `,
})
export class PrototypeSwitcher {
  private readonly router = inject(Router);
  readonly variants = input.required<string[]>();
  readonly names = input<Record<string, string>>({});
  readonly variant = input<string>();
  protected readonly shown = isDevMode();
  protected readonly current = computed(() => {
    const variant = this.variant();
    return variant && this.variants().includes(variant) ? variant : this.variants()[0];
  });

  protected step(by: number): void {
    const variants = this.variants();
    const next =
      variants[(variants.indexOf(this.current()) + by + variants.length) % variants.length];
    void this.router.navigate([], {
      queryParams: { variant: next },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  @HostListener('document:keydown', ['$event'])
  protected key(event: KeyboardEvent): void {
    if (!this.shown || (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight')) return;
    const target = event.target as HTMLElement | null;
    if (target?.closest('input, textarea, select, [contenteditable=""], [contenteditable="true"]'))
      return;
    event.preventDefault();
    event.stopPropagation();
    this.step(event.key === 'ArrowLeft' ? -1 : 1);
  }
}
