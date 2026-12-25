import { computed, Injectable, signal, TemplateRef } from '@angular/core';

import { SheetHeight } from './sheet';

export interface Tab {
  key: string;
  label: string;
  icon: string;
  order: number;
  template: TemplateRef<unknown>;
}

@Injectable({ providedIn: 'root' })
export class SidebarTabs {
  private readonly added = signal<Tab[]>([]);
  private readonly lastAsked = signal<string | null>(null);

  readonly tabs = computed(() => [...this.added()].sort((a, b) => a.order - b.order));
  readonly current = computed(
    () => this.tabs().find((tab) => tab.key === this.lastAsked()) ?? this.tabs()[0] ?? null,
  );
  readonly collapsed = signal(window.matchMedia?.('(hover: none)').matches ?? false);
  readonly sheet = signal<SheetHeight>('half');

  add(tab: Tab): void {
    this.added.update((tabs) => [...tabs, tab]);
  }

  remove(tab: Tab): void {
    this.added.update((tabs) => tabs.filter((candidate) => candidate !== tab));
  }

  show(key: string): void {
    this.lastAsked.set(key);
    this.collapsed.set(false);
  }

  lowerTheSheet(): void {
    this.sheet.set('half');
  }

  closeWhereItCovers(): void {
    if (window.matchMedia?.('(max-width: 960px)').matches) this.collapsed.set(true);
  }

  showBeside3d(key: string): void {
    if (window.matchMedia?.('(hover: none)').matches) this.collapsed.set(true);
    else this.show(key);
  }

  toggle(key: string): void {
    if (this.current()?.key === key && !this.collapsed()) this.collapsed.set(true);
    else this.show(key);
  }
}
