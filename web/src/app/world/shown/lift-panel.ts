import { Component, computed, ElementRef, input, viewChild } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

import { LiftPanelChoice, Stop } from './what-is-shown';

const ScrollsWithinPixels = 24;
const ScrollStepPixels = 12;

@Component({
  selector: 'app-lift-panel',
  imports: [MatIconModule],
  templateUrl: './lift-panel.html',
  styleUrl: './lift-panel.scss',
  host: { role: 'group', 'aria-label': 'Floors' },
})
export class LiftPanel {
  readonly choice = input.required<LiftPanelChoice>();
  readonly severalAtOnce = input(true);

  protected readonly fromTheTopDown = computed(() => [...this.choice().stops()].reverse());
  protected readonly all = computed(() => this.fromTheTopDown().every(({ shown }) => shown));

  private readonly list = viewChild.required<ElementRef<HTMLElement>>('list');
  private pressedAt: Stop | null = null;
  private dragged = false;

  protected startDrag(event: PointerEvent): void {
    const onAButtonBeside = event.target instanceof Element && event.target.closest('.more');
    if (!this.severalAtOnce()) return;
    if (event.pointerType !== 'mouse' || event.button !== 0 || onAButtonBeside) return;
    this.pressedAt = this.stopAt(event.clientY);
    this.dragged = false;
  }

  protected drag(event: PointerEvent): void {
    if (event.buttons === 0) this.endDrag();
    const from = this.pressedAt;
    if (!from) return;
    const list = this.list().nativeElement;
    if (this.dragged) scrollNearTheEdge(list, event.clientY);
    const to = this.stopAt(event.clientY);
    if (!to || (!this.dragged && to.name === from.name)) return;
    if (!this.dragged) list.setPointerCapture(event.pointerId);
    this.dragged = true;
    this.choice().showBetween(from, to);
  }

  protected endDrag(): void {
    this.pressedAt = null;
  }

  private stopAt(y: number): Stop | null {
    const list = this.list().nativeElement;
    const { top, bottom } = list.getBoundingClientRect();
    const inTheList = Math.min(bottom - 1, Math.max(top, y));
    const index = [...list.children].findIndex(
      (stop) => stop.getBoundingClientRect().bottom > inTheList,
    );
    return this.fromTheTopDown().at(index) ?? null;
  }
}

function scrollNearTheEdge(list: HTMLElement, y: number): void {
  const { top, bottom } = list.getBoundingClientRect();
  if (y < top + ScrollsWithinPixels) list.scrollTop -= ScrollStepPixels;
  else if (y > bottom - ScrollsWithinPixels) list.scrollTop += ScrollStepPixels;
}
