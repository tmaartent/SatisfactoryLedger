import { effect, inject, ResourceRef, untracked } from '@angular/core';

import { Api } from '../../api/api';
import { getDesignRisks } from '../../api/fn/world/get-design-risks';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { FollowedAnswer, followedAnswer } from '../../shared/followed-answer';

export function storedDesignRisks(
  params: () => { id: string } | undefined,
  mapWithHeadLifts: ResourceRef<unknown>,
): Pick<FollowedAnswer<DesignRisksResponse>, 'latest' | 'failed'> {
  const api = inject(Api);
  let onTheMapAlready: DesignRisksResponse | undefined;
  const risks = followedAnswer({
    params,
    ask: (params) => api.invoke$Response(getDesignRisks, params),
  });
  effect(() => {
    const workedOut = risks.latest();
    if (!workedOut || !risks.hadToWait() || mapWithHeadLifts.isLoading()) return;
    if (workedOut === onTheMapAlready) return;
    onTheMapAlready = workedOut;
    untracked(() => mapWithHeadLifts.reload());
  });
  return risks;
}
