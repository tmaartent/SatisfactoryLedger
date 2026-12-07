// @ts-check
const eslint = require('@eslint/js');
const { defineConfig } = require('eslint/config');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');
const fs = require('node:fs');
const path = require('node:path');
const noComments = require('./eslint-rules/no-comments');

// The files that still hold comments (ADR-0036): one list for this lint and the architecture tests' comment check,
// repo-relative. A file leaves it when its comments go.
const commentAllowlist = fs
  .readFileSync(path.join(__dirname, '..', 'comment-allowlist.txt'), 'utf8')
  .split(/\r?\n/)
  .filter((line) => line.startsWith('web/'))
  .map((line) => line.slice('web/'.length))
  .flatMap((file) => [file, `${file}/**`]);

module.exports = defineConfig([
  // The API client is generated from api/openapi.json (npm run generate:api) and git-ignored: not ours to lint.
  { ignores: ['src/app/api/'] },
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      tseslint.configs.recommended,
      tseslint.configs.stylistic,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    rules: {
      // Leaving a field out by destructuring it into a name never used: ({ machines: _, ...factory }) => factory.
      '@typescript-eslint/no-unused-vars': ['error', { ignoreRestSiblings: true }],
      '@typescript-eslint/consistent-type-assertions': ['error', { assertionStyle: 'never' }],
      '@angular-eslint/directive-selector': [
        'error',
        {
          type: 'attribute',
          prefix: 'app',
          style: 'camelCase',
        },
      ],
      '@angular-eslint/component-selector': [
        'error',
        {
          type: 'element',
          prefix: 'app',
          style: 'kebab-case',
        },
      ],
    },
  },
  {
    // A route's providers make an injector the first time the route is used and keep it for the app's life, so a
    // service meant for one page would outlive it (step 123). Put it in the component's providers instead.
    files: ['**/*.routes.ts'],
    rules: {
      'no-restricted-syntax': [
        'error',
        {
          selector: 'Property[key.name="providers"]',
          message:
            "A route's providers outlive the route: give a per-page service through the component's providers (primer: A route's providers outlive the route).",
        },
      ],
    },
  },
  {
    files: ['**/*.html'],
    extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
    rules: {},
  },
  {
    // Hand-written TS and the templates inline in it; the config files at the root keep their comments. The HTML and
    // SCSS files are checked by the architecture tests.
    files: ['src/**/*.ts', 'e2e/**/*.ts', 'src/**/*.ts/*.html', 'e2e/**/*.ts/*.html'],
    ignores: commentAllowlist,
    plugins: { local: { rules: { 'no-comments': noComments } } },
    rules: { 'local/no-comments': 'error' },
  },
]);
