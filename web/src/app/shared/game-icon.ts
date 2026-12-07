import { Component, computed, inject, input } from '@angular/core';

import { CatalogNames } from './catalog-names';

@Component({
  selector: 'app-game-icon',
  template: `@if (src(); as src) {
    <img [src]="src" [attr.width]="size()" [attr.height]="size()" alt="" loading="lazy" />
  }`,
  styles: `
    :host {
      display: inline-flex;
      vertical-align: middle;
    }

    img {
      margin-right: 4px;
      object-fit: contain;
    }
  `,
})
export class GameIcon {
  private readonly names = inject(CatalogNames);

  readonly of = input<string | null>();
  readonly itemNamed = input<string | null>();
  readonly buildingNamed = input<string | null>();
  readonly size = input(20);

  protected readonly src = computed(() => {
    const [item, building] = [this.itemNamed(), this.buildingNamed()];
    return item
      ? this.names.iconOfItemNamed(item)
      : building
        ? this.names.iconOfBuildingNamed(building)
        : this.names.icon(this.of());
  });
}
