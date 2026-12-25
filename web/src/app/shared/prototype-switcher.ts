// PROTOTYPE switcher, throwaway: lives only on prototype branches.
import { Component, HostListener, computed, inject, input, isDevMode } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Router } from '@angular/router';

@Component({
  selector: 'app-prototype-switcher',
  imports: [MatIconModule],
  template: `
    @if (shown) {
      <div class="bar">
        <button type="button" (click)="go(-1)" aria-label="Previous variant">
          <mat-icon>chevron_left</mat-icon>
        </button>
        <span>{{ current() }} ({{ name() }})</span>
        <button type="button" (click)="go(1)" aria-label="Next variant">
          <mat-icon>chevron_right</mat-icon>
        </button>
      </div>
    }
  `,
  styles: `
    .bar {
      position: fixed;
      left: 50%;
      bottom: 16px;
      transform: translateX(-50%);
      z-index: 1000;
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 4px 8px;
      border-radius: 999px;
      background: #ff00aa;
      color: #fff;
      font-weight: 600;
      box-shadow: 0 4px 16px rgb(0 0 0 / 50%);
    }
    /* On a phone the sidebar covers the bottom of the screen. */
    @media (max-width: 959px) {
      .bar {
        top: 64px;
        right: 8px;
        bottom: auto;
        left: auto;
        transform: none;
        z-index: 2000;
      }
      button {
        padding: 8px;
      }
    }
    button {
      display: flex;
      border: 0;
      background: transparent;
      color: inherit;
      cursor: pointer;
    }
  `,
})
export class PrototypeSwitcher {
  private readonly router = inject(Router);
  readonly variants = input.required<{ key: string; name: string }[]>();
  readonly current = input.required<string>();
  protected readonly shown = isDevMode();
  protected readonly name = computed(
    () => this.variants().find((variant) => variant.key === this.current())?.name ?? '',
  );

  protected go(step: number): void {
    const keys = this.variants().map((variant) => variant.key);
    const next = keys[(keys.indexOf(this.current()) + step + keys.length) % keys.length];
    void this.router.navigate([], { queryParams: { variant: next }, queryParamsHandling: 'merge' });
  }

  @HostListener('document:keydown', ['$event'])
  protected key(event: KeyboardEvent): void {
    const target = event.target as HTMLElement | null;
    if (target?.closest('input, textarea, [contenteditable]')) return;
    if (event.key === 'ArrowLeft') this.go(-1);
    if (event.key === 'ArrowRight') this.go(1);
  }
}
