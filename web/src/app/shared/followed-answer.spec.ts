import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { followedAnswer } from './followed-answer';

interface Report {
  readonly text: string;
  readonly unfinished?: boolean;
}

type Reply = 'pending' | Report | { readonly failure: unknown };

const noConnection = {
  failure: new HttpErrorResponse({ status: 0, statusText: 'Unknown Error' }),
};
const gatewayDown = {
  failure: new HttpErrorResponse({ status: 503, statusText: 'Service Unavailable' }),
};
const reportedFailure = {
  failure: new HttpErrorResponse({
    status: 500,
    error: { code: 'World.ReportFailed', detail: 'A path looped into itself' },
  }),
};
const notFound = {
  failure: new HttpErrorResponse({ status: 404, error: { title: 'No such snapshot' } }),
};
const notReadable = { failure: new Error('Not a report') };

async function following(...replies: Reply[]) {
  const params = signal<{ id: string } | undefined>({ id: 's1' });
  const ask = vi.fn(async ({ id }: { id: string }) => {
    const reply = replies.length > 1 ? replies.shift()! : replies[0];
    if (reply !== 'pending' && 'failure' in reply) throw reply.failure;
    return reply === 'pending'
      ? { status: 202, body: { text: `pending of ${id}` } }
      : { status: 200, body: reply };
  });
  const answer = TestBed.runInInjectionContext(() =>
    followedAnswer<{ id: string }, Report>({
      params,
      ask,
      isUnfinished: ({ unfinished }) => !!unfinished,
      carryOver: (before, now) => ({ ...now, text: `${now.text} after ${before.text}` }),
    }),
  );
  const after = async (milliseconds: number) => {
    TestBed.tick();
    await vi.advanceTimersByTimeAsync(milliseconds);
  };
  await after(0);
  return { params, ask, answer, after };
}

describe('an answer that is followed until it is final', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('gives a final answer at once and asks no more', async () => {
    const { answer, ask, after } = await following({ text: 'done' });

    expect(answer.latest()).toEqual({ text: 'done' });
    expect(answer.failed()).toBeNull();
    expect(answer.hadToWait()).toBe(false);
    await after(60_000);
    expect(ask).toHaveBeenCalledTimes(1);
  });

  it('asks again every 2 seconds while it is being worked out, and says that it had to wait', async () => {
    const { answer, ask, after } = await following('pending', 'pending', { text: 'done' });
    expect(answer.latest()).toBeUndefined();
    expect(answer.failed()).toBeNull();

    await after(3999);
    expect(answer.latest()).toBeUndefined();
    await after(1);

    expect(answer.latest()).toEqual({ text: 'done' });
    expect(answer.hadToWait()).toBe(true);
    await after(60_000);
    expect(ask).toHaveBeenCalledTimes(3);
  });

  it('shows an unfinished answer while it asks for the next, which takes over from it', async () => {
    const { answer, ask, after } = await following(
      { text: 'first', unfinished: true },
      { text: 'second' },
    );
    expect(answer.latest()?.text).toBe('first');

    await after(2000);

    expect(answer.latest()?.text).toBe('second after first');
    await after(60_000);
    expect(ask).toHaveBeenCalledTimes(2);
  });

  it('keeps the last good answer when asking again fails, and goes on asking', async () => {
    const { answer, after } = await following({ text: 'first', unfinished: true }, noConnection, {
      text: 'second',
    });

    await after(2000);
    expect(answer.latest()?.text).toBe('first');
    expect(answer.failed()).toBeNull();

    await after(2000);
    expect(answer.latest()?.text).toBe('second after first');
  });

  it.each([noConnection, gatewayDown])(
    'says why when there is no answer yet, and recovers by itself: $failure.status',
    async (failure) => {
      const { answer, after } = await following('pending', failure, 'pending', { text: 'done' });

      await after(2000);
      expect(answer.failed()).toContain(String(failure.failure.status));

      await after(2000);
      expect(answer.failed()).toBeNull();
      expect(answer.latest()).toBeUndefined();

      await after(2000);
      expect(answer.latest()).toEqual({ text: 'done' });
    },
  );

  it('waits longer after each failure in a row, up to 30 seconds', async () => {
    const { ask, after } = await following(noConnection);

    for (const seconds of [2, 4, 8, 16, 30, 30]) {
      const before = ask.mock.calls.length;
      await after(seconds * 1000 - 1);
      expect(ask).toHaveBeenCalledTimes(before);
      await after(1);
      expect(ask).toHaveBeenCalledTimes(before + 1);
    }
  });

  it.each([
    ['the analysis says it failed', reportedFailure, 'A path looped into itself'],
    ['it does not exist', notFound, 'No such snapshot'],
    ['the answer cannot be read', notReadable, 'Not a report'],
  ])('asks no more when %s', async (_, failure, reason) => {
    const { answer, ask, after } = await following({ text: 'first', unfinished: true }, failure);

    await after(60_000);

    expect(answer.failed()).toBe(reason);
    expect(answer.latest()).toBeUndefined();
    expect(ask).toHaveBeenCalledTimes(2);
  });

  it('starts anew for other params, without the answer of the ones before', async () => {
    const { answer, params, ask, after } = await following(
      { text: 'one', unfinished: true },
      'pending',
    );

    params.set({ id: 's2' });
    await after(0);

    expect(answer.latest()).toBeUndefined();
    expect(ask).toHaveBeenLastCalledWith({ id: 's2' });
    await after(2000);
    expect(ask.mock.calls.map(([{ id }]) => id)).toEqual(['s1', 's2', 's2']);
  });

  it('asks nothing without params', async () => {
    const { answer, params, ask, after } = await following({ text: 'one', unfinished: true });

    params.set(undefined);
    await after(60_000);

    expect(answer.latest()).toBeUndefined();
    expect(ask).toHaveBeenCalledTimes(1);
  });

  it('keeps its answer while it is reloaded, and when that fails', async () => {
    const { answer, after } = await following({ text: 'one' }, noConnection, { text: 'two' });

    answer.reload();
    expect(answer.latest()?.text).toBe('one');
    await after(0);
    expect(answer.latest()?.text).toBe('one');
    expect(answer.failed()).toBeNull();

    await after(2000);
    expect(answer.latest()?.text).toBe('two after one');
  });

  it('asks no more when the page is left, also when an answer comes in after that', async () => {
    const { ask, after } = await following('pending');
    ask.mockImplementationOnce(
      () =>
        new Promise((reply) =>
          setTimeout(() => reply({ status: 202, body: { text: 'late' } }), 100),
        ),
    );
    await after(2000);
    expect(ask).toHaveBeenCalledTimes(2);

    TestBed.resetTestingModule();
    await vi.advanceTimersByTimeAsync(60_000);

    expect(ask).toHaveBeenCalledTimes(2);
  });
});
