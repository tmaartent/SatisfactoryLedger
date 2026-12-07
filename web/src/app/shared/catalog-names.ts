import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, resource } from '@angular/core';

import { Api } from '../api/api';
import { getBuildables } from '../api/fn/catalog/get-buildables';
import { getExtractors } from '../api/fn/catalog/get-extractors';
import { getIcons } from '../api/fn/catalog/get-icons';
import { getItems } from '../api/fn/catalog/get-items';
import { getRecipes } from '../api/fn/catalog/get-recipes';
import { ItemForm } from '../api/models/item-form';
import { ItemResponse } from '../api/models/item-response';
import { classNameAsWords } from './display';
import { loaded } from './loaded';

@Injectable({ providedIn: 'root' })
export class CatalogNames {
  private readonly api = inject(Api);

  private readonly catalog = resource({
    loader: async () => {
      const [items, recipes, buildables, extractors] = await Promise.all([
        this.api.invoke(getItems),
        this.api.invoke(getRecipes),
        this.api.invoke(getBuildables),
        this.api.invoke(getExtractors),
      ]);
      return {
        items,
        itemNames: new Map(items.map((item) => [item.id, item.name])),
        fluidColours: new Map(items.map((item) => [item.id, item.fluidColour ?? null])),
        extractorForms: new Map(extractors.map((extractor) => [extractor.id, extractor.form])),
        recipeNames: new Map(recipes.map((recipe) => [recipe.id, recipe.name])),
        buildingNames: new Map(buildables.map((buildable) => [buildable.id, buildable.name])),
      };
    },
  });

  private readonly icons = resource({
    loader: async () => {
      try {
        return new Set((await this.api.invoke(getIcons)).descriptors);
      } catch (error) {
        if (error instanceof HttpErrorResponse && error.status === 404) return new Set<string>();
        throw error;
      }
    },
  });

  items(): ItemResponse[] {
    return [...(loaded(this.catalog)?.items ?? [])].sort((a, b) => a.name.localeCompare(b.name));
  }

  item(id: string | null | undefined): string {
    if (!id) return '—';
    return loaded(this.catalog)?.itemNames.get(id) ?? classNameAsWords(id);
  }

  recipe(id: string | null | undefined): string {
    if (!id) return '—';
    return loaded(this.catalog)?.recipeNames.get(id) ?? classNameAsWords(id);
  }

  building(className: string): string {
    return loaded(this.catalog)?.buildingNames.get(className) ?? classNameAsWords(className);
  }

  fluidColour(id: string): string | null {
    return loaded(this.catalog)?.fluidColours.get(id) ?? null;
  }

  extractorForm(className: string): ItemForm | null {
    return loaded(this.catalog)?.extractorForms.get(className) ?? null;
  }

  icon(className: string | null | undefined): string | null {
    const icons = loaded(this.icons);
    if (!className || !icons) return null;
    const descriptor = className.startsWith('Build_')
      ? `Desc_${className.slice('Build_'.length)}`
      : className;
    return icons.has(descriptor) ? `/api/v1/catalog/icons/${encodeURIComponent(className)}` : null;
  }

  iconOfItemNamed(name: string): string | null {
    const item = loaded(this.catalog)?.items.find((candidate) => candidate.name === name);
    return item ? this.icon(item.id) : null;
  }

  iconOfBuildingNamed(name: string): string | null {
    const entry = [...(loaded(this.catalog)?.buildingNames ?? [])].find(
      ([, buildingName]) => buildingName === name,
    );
    return entry ? this.icon(entry[0]) : null;
  }

  reload(): void {
    this.catalog.reload();
    this.icons.reload();
  }
}
