import { expect, test } from '@playwright/test';

import { misfitsWithTheApi } from './contract';
import recorded from './fixtures/api.json' with { type: 'json' };

const answers = Object.entries<{ status: number; body: unknown }>(recorded.answers);

test.describe('the recorded API answers', () => {
  for (const [key, answer] of answers) {
    test(`fit the API: ${key}`, () => {
      const [method, url] = key.split(' ');
      expect(
        misfitsWithTheApi(method, url.split('?')[0], answer),
        `${key} no longer fits the API: record again with npm run e2e:record`,
      ).toEqual([]);
    });
  }
});
