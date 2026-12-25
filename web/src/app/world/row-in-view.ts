import {
  ElementRef,
  Injector,
  WritableSignal,
  afterNextRender,
  afterRenderEffect,
  inject,
} from '@angular/core';

export interface RowInView {
  readonly row: readonly string[];
  readonly asksToShowTheRow?: () => WritableSignal<boolean>;
}

export function rowInView({
  row,
  asksToShowTheRow,
}: RowInView): (parts?: readonly string[]) => void {
  const host = inject<ElementRef<HTMLElement>>(ElementRef);
  const injector = inject(Injector);
  const scrollTo = (parts: readonly string[]) => {
    for (const part of parts)
      host.nativeElement.querySelector(part)?.scrollIntoView?.({ block: 'nearest' });
  };

  if (asksToShowTheRow)
    afterRenderEffect(() => {
      const asked = asksToShowTheRow();
      if (!asked()) return;
      scrollTo(row);
      asked.set(false);
    });

  return (parts = row) => afterNextRender(() => scrollTo(parts), { injector });
}
