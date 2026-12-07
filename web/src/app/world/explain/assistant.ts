import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { TraceCause } from '../../api/models/trace-cause';

export interface ExplanationRequest {
  snapshotId: string;
  building: string;
  recipe: string | null;
  limit: 'starved' | 'outputBlocked';
  model?: string;
}

export interface ChatModel {
  key: string;
  model: string;
}

export interface Explanation {
  text: string;
  model: string | null;
  facts: { tool: string; arguments: Record<string, unknown>; answer: TraceAnswer };
  unsupportedNumbers: string[];
}

export interface TraceAnswer {
  building: string;
  recipe?: string;
  machines: number;
  traced: number;
  starts: TraceStart[];
  note?: string;
}

export interface TraceStart {
  cause: TraceCause;
  causeTerm: string;
  item: string;
  at: TraceBuildings[];
  path: TraceStep[];
  perMinute: number;
  others?: TraceBuildings[];
  moreCapacity?: MoreCapacity;
}

export interface MoreCapacity {
  tier: string;
  lines: number;
  carriesPerMinute: number;
}

export interface TraceStep {
  building: string;
  recipe?: string;
  machines: number;
  ids: string[];
  shortOf?: string;
  cannotLeave?: string;
  perMinute: number;
}

export interface TraceBuildings {
  building: string;
  recipe?: string;
  count: number;
  perMinute?: number;
  ids: string[];
}

@Injectable({ providedIn: 'root' })
export class Assistant {
  private readonly http = inject(HttpClient);

  models(): Promise<ChatModel[]> {
    return firstValueFrom(this.http.get<ChatModel[]>('/api/v1/assistant/models'));
  }

  explain(request: ExplanationRequest): Promise<Explanation> {
    return firstValueFrom(this.http.post<Explanation>('/api/v1/assistant/explanations', request));
  }
}
