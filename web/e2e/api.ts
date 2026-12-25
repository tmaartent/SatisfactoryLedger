import { Page } from '@playwright/test';

import recorded from './fixtures/api.json' with { type: 'json' };

export const snapshot = recorded.snapshot;

export const pipes = recorded.pipes;

export const rails = recorded.rails;

export const trucks = recorded.trucks;

export const factory = recorded.factory;

const answers: Record<string, { status: number; body: unknown }> = recorded.answers;

const anyPreview = {
  logistics: [],
  outputs: [],
  inputs: [],
  leaving: [{ item: 'Desc_IronIngot_C', perMinute: 30 }],
  arriving: [{ item: 'Desc_OreIron_C', perMinute: 30 }],
  connected: [],
  supplies: [],
};

export async function answerFromRecording(page: Page): Promise<string[]> {
  const unanswered: string[] = [];
  await page.route('**/api/v1/**', async (route) => {
    const url = new URL(route.request().url());
    const key = `${route.request().method()} ${url.pathname}${url.search}`;
    if (route.request().method() === 'POST' && url.pathname.endsWith('/factory-preview')) {
      await route.fulfill({ json: anyPreview });
      return;
    }
    const answer = answers[key];
    if (answer) {
      await route.fulfill({ status: answer.status, json: answer.body });
      return;
    }
    if (!/\/api\/v1\/catalog\/(icons|map-art)/.test(url.pathname)) unanswered.push(key);
    await route.fulfill({ status: 404, json: { title: 'Not recorded' } });
  });
  return unanswered;
}

export async function holdBack(page: Page, answer: RegExp): Promise<() => Promise<void>> {
  const held: (() => Promise<void>)[] = [];
  let released = false;
  await page.route(answer, async (route) => {
    const isAnAnswer = new URL(route.request().url()).pathname.startsWith('/api/');
    if (released || !isAnAnswer) await route.fallback();
    else held.push(() => route.fallback());
  });
  return async () => {
    released = true;
    await Promise.all(held.map((letGo) => letGo()));
  };
}
