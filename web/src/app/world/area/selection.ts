import { PressReach, ScreenPoint } from '../stage/stage';

export interface ScreenRect {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

export function toggle(selection: ReadonlySet<string>, id: string): Set<string> {
  const next = new Set(selection);
  if (!next.delete(id)) next.add(id);
  return next;
}

export function rectBetween(a: ScreenPoint, b: ScreenPoint): ScreenRect {
  return {
    left: Math.min(a.x, b.x),
    top: Math.min(a.y, b.y),
    right: Math.max(a.x, b.x),
    bottom: Math.max(a.y, b.y),
  };
}

export function isTap(box: ScreenRect): boolean {
  return Math.hypot(box.right - box.left, box.bottom - box.top) <= PressReach;
}

const ChoicesHeight = 56;
const ChoicesGap = 8;

export interface SeenRange {
  top: number;
  bottom: number;
}

export interface SeenBox extends SeenRange {
  left: number;
  right: number;
}

const CardGap = 12;
const CardMargin = 8;

export function cardPlace(
  pointer: ScreenPoint,
  seen: SeenBox,
  width: number,
): { left: number; above: boolean } {
  const right = pointer.x + CardGap;
  const left = pointer.x - CardGap - width;
  const fits = (at: number) =>
    at >= seen.left + CardMargin && at + width <= seen.right - CardMargin;
  return {
    left: fits(right)
      ? right
      : fits(left)
        ? left
        : Math.max(seen.left + CardMargin, Math.min(right, seen.right - CardMargin - width)),
    above: pointer.y > (seen.top + seen.bottom) / 2,
  };
}

export function choicesTop(box: ScreenRect, seen: SeenRange): number {
  const below = box.bottom + ChoicesGap;
  const lowest = seen.bottom - ChoicesGap - ChoicesHeight;
  if (below <= lowest) return below;
  const above = box.top - ChoicesGap - ChoicesHeight;
  const highest = seen.top + ChoicesGap;
  if (above >= highest) return above;
  return seen.bottom - box.bottom > box.top - seen.top ? lowest : highest;
}

export function inBox(
  onScreen: readonly (ScreenPoint & { id: string })[],
  box: ScreenRect,
): string[] {
  return onScreen
    .filter(
      (machine) =>
        machine.x >= box.left &&
        machine.x <= box.right &&
        machine.y >= box.top &&
        machine.y <= box.bottom,
    )
    .map((machine) => machine.id);
}

export function choosableAsFactoryMachine<B extends { kind: string; isGenerator?: boolean }>(
  building: B | null | undefined,
): building is B {
  return (
    building?.kind === 'machine' || (building?.kind === 'consumer' && building.isGenerator === true)
  );
}
