import { Injectable, signal } from '@angular/core';

import { toggle } from '../area/selection';

const StorageKey = 'satisfactory-ledger.hidden-nodes';

@Injectable({ providedIn: 'root' })
export class HiddenNodes {
  private readonly kinds = signal<ReadonlySet<string>>(read());
  readonly hidden = this.kinds.asReadonly();

  toggle(key: string): void {
    this.save(toggle(this.kinds(), key));
  }

  hideAll(keys: readonly string[]): void {
    this.save(new Set(keys));
  }

  showAll(): void {
    this.save(new Set());
  }

  private save(kinds: ReadonlySet<string>): void {
    this.kinds.set(kinds);
    keptForThisVisitOnlyWhenStorageIsBlocked(() =>
      localStorage.setItem(StorageKey, JSON.stringify([...kinds])),
    );
  }
}

function read(): ReadonlySet<string> {
  try {
    const kept: unknown = JSON.parse(localStorage.getItem(StorageKey) ?? '[]');
    return new Set(
      Array.isArray(kept) ? kept.filter((key): key is string => typeof key === 'string') : [],
    );
  } catch {
    return new Set();
  }
}

function keptForThisVisitOnlyWhenStorageIsBlocked(store: () => void): void {
  try {
    store();
  } catch {
    return;
  }
}
