import { NgTemplateOutlet } from '@angular/common';
import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

import { afterSwipe } from './sheet';
import { SidebarTabs } from './sidebar-tabs';
import { TabIcon } from './tab-icon';

@Component({
  selector: 'app-sidebar',
  imports: [NgTemplateOutlet, MatButtonModule, MatIconModule, TabIcon],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.scss',
  host: { '[class.closed]': 'tabs.collapsed()' },
})
export class Sidebar {
  protected readonly tabs = inject(SidebarTabs);
  private fingerDownAt: number | null = null;

  protected grab(event: PointerEvent): void {
    this.fingerDownAt = event.clientY;
    if (event.target instanceof Element) event.target.setPointerCapture?.(event.pointerId);
  }

  protected letGo(event: PointerEvent): void {
    if (this.fingerDownAt === null) return;
    const next = afterSwipe(this.tabs.sheet(), event.clientY - this.fingerDownAt);
    this.fingerDownAt = null;
    if (next === 'closed') {
      this.tabs.collapsed.set(true);
      this.tabs.sheet.set('half');
    } else this.tabs.sheet.set(next);
  }
}
