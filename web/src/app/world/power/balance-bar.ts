// PROTOTYPE (#565), throwaway.
import { Component, computed, input } from '@angular/core';
import { Totals, watts } from './power-prototype-data';

@Component({
  selector: 'app-balance-bar',
  template: `
    <div class="track" [title]="says()">
      @if (of().makeNow > 0) { <span class="make" [style.width.%]="at(of().makeNow)"></span> }
      <span class="use" [class.over]="of().now > of().makeNow" [style.width.%]="at(of().now)"></span>
      <span class="tick" [style.left.%]="at(of().all)"></span>
      <span class="tick peak" [style.left.%]="at(of().peak)"></span>
    </div>
  `,
  styles: `
    .track { position: relative; height: 8px; border-radius: 4px; background: var(--mat-sys-surface-container-highest); overflow: hidden; }
    span { position: absolute; top: 0; bottom: 0; left: 0; }
    .make { background: color-mix(in srgb, var(--grid, #ffca28) 32%, transparent); }
    .use { background: var(--grid, #ffca28); border-radius: 4px; }
    .use.over { background: #ff5252; }
    .tick { width: 2px; margin-left: -2px; background: #fff; }
    .peak { opacity: .55; }
  `,
})
export class BalanceBar {
  readonly of = input.required<Totals>();
  private readonly most = computed(() => Math.max(this.of().makeNow, this.of().peak, this.of().now, 1));
  protected at(power: number): number {
    return (100 * power) / this.most();
  }
  protected readonly says = computed(() => {
    const t = this.of();
    return `Uses ${watts(t.now)} now, ${watts(t.all)} with everything running (white line), ${watts(t.peak)} at peak (faint line); makes ${watts(t.makeNow)} now`;
  });
}
