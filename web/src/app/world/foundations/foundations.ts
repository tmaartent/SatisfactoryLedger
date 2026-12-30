import { computed, inject, resource, Signal } from '@angular/core';

import { Api } from '../../api/api';
import { getFoundations } from '../../api/fn/world/get-foundations';
import { FoundationsStatus } from '../../api/models/foundations-status';
import { loaded } from '../../shared/loaded';
import { problemMessage } from '../../shared/problem';
import { Area } from '../area/area-model';
import { SolidSlab, solidSlabsIn } from './solid-slabs';
import { undersidesOfSlabs } from './slab-undersides';
import { SlabFromAbove, slabsFromAbove } from './slabs-from-above';

export interface Foundations {
  readonly fromAbove: Signal<readonly SlabFromAbove[]>;
  readonly missing: Signal<string | null>;
  solidIn(area: Area): readonly SolidSlab[];
  undersideOf(slab: number): number | undefined;
}

const whyMissing: Record<FoundationsStatus, string | null> = {
  held: null,
  olderSnapshot:
    'This snapshot was imported before foundations were read. Import the save again to see them.',
  unknownToTheCatalog:
    "The Catalog didn't know foundations when this snapshot was imported. Import the game data in the Catalog first, and then the save again, to see them.",
};

export function foundationsOf(snapshot: () => { id: string } | undefined): Foundations {
  const api = inject(Api);
  const answer = resource({
    params: snapshot,
    loader: ({ params }) => api.invoke(getFoundations, params),
  });
  const undersides = computed(() => {
    const held = loaded(answer);
    return held ? undersidesOfSlabs(held) : new Map<number, number>();
  });
  return {
    fromAbove: computed(() => {
      const held = loaded(answer);
      return held ? slabsFromAbove(held) : [];
    }),
    solidIn: (area) => {
      const held = loaded(answer);
      return held ? solidSlabsIn(held, area) : [];
    },
    undersideOf: (slab) => undersides().get(slab),
    missing: computed(() => {
      const error = answer.error();
      if (error) return `The foundations couldn't be loaded: ${problemMessage(error)}`;
      const held = loaded(answer);
      return held ? whyMissing[held.status] : null;
    }),
  };
}
