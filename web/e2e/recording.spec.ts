import { expect, test } from '@playwright/test';
import Ajv2020 from 'ajv/dist/2020';
import addFormats from 'ajv-formats';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

import recorded from './fixtures/api.json' with { type: 'json' };

interface Operation {
  responses: Record<string, { content?: Record<string, { schema: object }> }>;
}

const api: {
  paths: Record<string, Record<string, Operation>>;
  components: object;
} = JSON.parse(readFileSync(join(__dirname, '../../api/openapi.json'), 'utf8'));

const ajv = new Ajv2020({ allErrors: true, strict: false });
addFormats(ajv);
for (const format of ['double', 'float', 'int32', 'int64']) ajv.addFormat(format, true);
ajv.addSchema({ $id: 'openapi.json', components: api.components });

function operationOf(
  method: string,
  path: string,
): { template: string; operation: Operation } | null {
  for (const [template, operations] of Object.entries(api.paths)) {
    const pattern = new RegExp(`^${template.replace(/\{[^}]+\}/g, '[^/]+')}$`);
    const operation = operations[method.toLowerCase()];
    if (pattern.test(path) && operation) return { template, operation };
  }
  return null;
}

function againstApi(schema: object): object {
  return JSON.parse(
    JSON.stringify(schema).replaceAll('"#/components/', '"openapi.json#/components/'),
  );
}

const answers = Object.entries<{ status: number; body: unknown }>(recorded.answers);

test.describe('the recorded API answers', () => {
  for (const [key, answer] of answers) {
    test(`fit the API: ${key}`, () => {
      const [method, url] = key.split(' ');
      const path = url.split('?')[0];
      const found = operationOf(method, path);
      expect(found, `${key} isn't in api/openapi.json any more`).not.toBeNull();

      const schema =
        found!.operation.responses[String(answer.status)]?.content?.['application/json']?.schema;
      expect(schema, `${found!.template} answers ${answer.status} without a schema`).toBeDefined();
      const valid = ajv.validate(againstApi(schema!), answer.body);
      expect(
        valid
          ? []
          : ajv.errors!.map((error) => `${error.instancePath || '(the body)'} ${error.message}`),
        `${key} no longer fits the API: record again with npm run e2e:record`,
      ).toEqual([]);
    });
  }
});
