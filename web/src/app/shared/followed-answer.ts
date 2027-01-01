import { HttpErrorResponse } from '@angular/common/http';
import { computed, resource, ResourceStreamItem, Signal, signal, untracked } from '@angular/core';

import { loaded } from './loaded';
import { problemMessage } from './problem';

const AskAgainMilliseconds = 2000;
const LongestWaitMilliseconds = 30_000;

export interface FollowedAnswer<T> {
  readonly latest: Signal<T | undefined>;
  readonly failed: Signal<string | null>;
  readonly hadToWait: Signal<boolean>;
  reload(): void;
}

interface Question<P, T> {
  readonly params: () => P | undefined;
  readonly ask: (params: P) => Promise<{ readonly status: number; readonly body: T }>;
  readonly isUnfinished?: (answer: T) => boolean;
  readonly carryOver?: (before: T, now: T) => T;
}

interface Progress<T> {
  readonly latest: T | undefined;
  readonly failed: string | null;
  readonly hadToWait: boolean;
}

export function followedAnswer<P, T>({
  params,
  ask,
  isUnfinished = () => false,
  carryOver = (_, now) => now,
}: Question<P, T>): FollowedAnswer<T> {
  const current = computed(params);
  let held: { readonly params: P; readonly progress: Progress<T> } | undefined;

  async function follow(
    asked: P,
    abortSignal: AbortSignal,
    tell: (progress: Progress<T>) => void,
  ): Promise<void> {
    let progress: Progress<T> =
      held?.params === asked
        ? held.progress
        : { latest: undefined, failed: null, hadToWait: false };
    const nowIs = (next: Partial<Progress<T>>) => {
      progress = { ...progress, ...next };
      held = { params: asked, progress };
      tell(progress);
    };
    const isLeft = () => abortSignal.aborted || untracked(current) !== asked;
    let failures = 0;
    while (!isLeft()) {
      try {
        const { status, body } = await ask(asked);
        if (isLeft()) return;
        failures = 0;
        if (status === 202) nowIs({ failed: null, hadToWait: true });
        else {
          const before = progress.latest;
          const latest = before === undefined ? body : carryOver(before, body);
          nowIs({ latest, failed: null });
          if (!isUnfinished(latest)) return;
        }
      } catch (error) {
        if (isLeft()) return;
        if (!mayPass(error)) return nowIs({ latest: undefined, failed: problemMessage(error) });
        failures++;
        nowIs(
          progress.latest === undefined
            ? { failed: problemMessage(error), hadToWait: true }
            : { failed: null },
        );
      }
      await pause(waitAfter(failures), abortSignal);
    }
  }

  const answer = resource({
    params: current,
    stream: ({ params: asked, abortSignal }) =>
      new Promise<Signal<ResourceStreamItem<Progress<T>>>>((resolve, reject) => {
        const told = signal<ResourceStreamItem<Progress<T>>>({
          value: { latest: undefined, failed: null, hadToWait: false },
        });
        follow(asked, abortSignal, (progress) => {
          told.set({ value: progress });
          resolve(told);
        }).then(() => resolve(told), reject);
      }),
  });

  return {
    latest: computed(() => loaded(answer)?.latest),
    failed: computed(() => loaded(answer)?.failed ?? null),
    hadToWait: computed(() => loaded(answer)?.hadToWait ?? false),
    reload: () => void answer.reload(),
  };
}

function mayPass(error: unknown): boolean {
  if (!(error instanceof HttpErrorResponse)) return false;
  const reportedByTheApi: { code?: string } | null = error.error;
  return error.status === 0 || (error.status >= 500 && !reportedByTheApi?.code);
}

const waitAfter = (failures: number): number =>
  Math.min(AskAgainMilliseconds * 2 ** Math.max(0, failures - 1), LongestWaitMilliseconds);

function pause(milliseconds: number, abortSignal: AbortSignal): Promise<void> {
  return new Promise((resolve) => {
    const done = () => {
      clearTimeout(timer);
      abortSignal.removeEventListener('abort', done);
      resolve();
    };
    const timer = setTimeout(done, milliseconds);
    abortSignal.addEventListener('abort', done);
  });
}
