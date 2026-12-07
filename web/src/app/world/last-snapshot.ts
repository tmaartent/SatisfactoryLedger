import { Injectable, signal } from '@angular/core';

const StorageKey = 'satisfactory-ledger.last-snapshot';

@Injectable({ providedIn: 'root' })
export class LastSnapshot {
  private readonly last = signal<string | null>(stored());
  readonly id = this.last.asReadonly();

  remember(id: string): void {
    this.last.set(id);
    storeUnlessBlocked(id);
  }

  forget(id: string): void {
    if (this.last() !== id) return;
    this.last.set(null);
    storeUnlessBlocked(null);
  }
}

function stored(): string | null {
  try {
    return localStorage.getItem(StorageKey);
  } catch {
    return null;
  }
}

function storeUnlessBlocked(id: string | null): void {
  try {
    if (id) localStorage.setItem(StorageKey, id);
    else localStorage.removeItem(StorageKey);
  } catch {
    return;
  }
}
