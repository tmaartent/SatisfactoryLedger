import { effect, inject, resource, ResourceRef, untracked } from '@angular/core';

import { Api } from '../../api/api';
import { getDesignRisks } from '../../api/fn/world/get-design-risks';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { whenAnalysed } from '../../shared/problem';

export function storedDesignRisks(
  params: () => { id: string } | undefined,
  mapWithHeadLifts: ResourceRef<unknown>,
): ResourceRef<DesignRisksResponse | undefined> {
  const api = inject(Api);
  let mapLacksHeadLifts = false;
  const risks = resource({
    params,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(async () => {
        const response = await api.invoke$Response(getDesignRisks, params);
        if (response.status === 202) mapLacksHeadLifts = true;
        return response;
      }, abortSignal),
  });
  effect(() => {
    if (!risks.hasValue() || mapWithHeadLifts.isLoading() || !mapLacksHeadLifts) return;
    mapLacksHeadLifts = false;
    untracked(() => mapWithHeadLifts.reload());
  });
  return risks;
}
