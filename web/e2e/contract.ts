import Ajv2020 from 'ajv/dist/2020';
import addFormats from 'ajv-formats';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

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

export function misfitsWithTheApi(
  method: string,
  path: string,
  { status, body }: { status: number; body: unknown },
): string[] {
  const found = operationOf(method, path);
  if (!found) return [`${method} ${path} isn't in api/openapi.json`];
  const { template, operation } = found;
  const schema = operation.responses[String(status)]?.content?.['application/json']?.schema;
  if (!schema) return [`${template} answers ${status} without a schema`];
  return ajv.validate(againstApi(schema), body)
    ? []
    : ajv.errors!.map((error) => `${error.instancePath || '(the body)'} ${error.message}`);
}
