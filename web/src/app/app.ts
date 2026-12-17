import { Component, computed, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatToolbarModule } from '@angular/material/toolbar';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';

import { Sidebar } from './sidebar/sidebar';
import { SidebarTab } from './sidebar/sidebar-tab';
import { SidebarTabs } from './sidebar/sidebar-tabs';
import { ExplainPanel } from './world/explain/explain-panel';
import { LastSnapshot } from './world/last-snapshot';
import { SnapshotPicker } from './world/snapshot-picker';

@Component({
  selector: 'app-root',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatButtonModule,
    MatIconModule,
    Sidebar,
    SidebarTab,
    ExplainPanel,
    SnapshotPicker,
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly sidebar = inject(SidebarTabs);
  private readonly router = inject(Router);
  private readonly lastSnapshot = inject(LastSnapshot);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url),
    ),
    { initialValue: '' },
  );
  protected readonly inWorld = computed(() => this.url().startsWith('/snapshots'));
  protected readonly world = computed(() => {
    const last = this.lastSnapshot.id();
    return last ? ['/snapshots', last, 'map'] : ['/snapshots'];
  });

  protected readonly picksSnapshot = computed(
    () =>
      this.inWorld() && !/^\/snapshots\/[^/?#]+\/(arrangement|area|factories)\b/.test(this.url()),
  );

  protected readonly explains = computed(
    () => this.inWorld() && !/^\/snapshots\/[^/?#]+\/arrangement\b/.test(this.url()),
  );

  protected readonly snapshotId = computed(
    () => /^\/snapshots\/([^/?#]+)/.exec(this.url())?.[1] ?? null,
  );

  constructor() {
    effect(() => {
      const id = this.snapshotId();
      if (id) this.lastSnapshot.remember(id);
    });
  }
}
