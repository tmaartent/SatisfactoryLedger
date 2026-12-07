const { describe, it } = require('node:test');
const { RuleTester } = require('eslint');
const tseslint = require('typescript-eslint');
const templateParser = require('@angular-eslint/template-parser');
const noComments = require('./no-comments');

RuleTester.describe = describe;
RuleTester.it = it;
RuleTester.itOnly = it.only;

const typescript = new RuleTester({ languageOptions: { parser: tseslint.parser } });
const template = new RuleTester({ languageOptions: { parser: templateParser } });

typescript.run('no-comments in TypeScript', noComments, {
  valid: [
    { code: 'const path = "a // b /* c */";' },
    { code: '// eslint-disable-next-line no-console\nconsole.log(1);' },
    { code: '/* eslint-disable */\nlet value = 1;' },
    { code: '// @ts-expect-error\nlet value: number = "one";' },
  ],
  invalid: [
    { code: '// The belts.\nconst belts = [];', errors: [{ messageId: 'comment' }] },
    { code: '/** The belts. */\nconst belts = [];', errors: [{ messageId: 'comment' }] },
    { code: 'const belts = []; /* none yet */', errors: [{ messageId: 'comment' }] },
    {
      code: '// eslint-disable-next-line no-console -- jsdom has no canvas\nconsole.log(1);',
      errors: [{ messageId: 'comment' }],
    },
    {
      code: '// @ts-expect-error the string is wrong\nlet value: number = "one";',
      errors: [{ messageId: 'comment' }],
    },
  ],
});

template.run('no-comments in an inline template', noComments, {
  valid: [
    {
      code: '<h1>Factories</h1>',
      filename: 'factory-page.ts/inline-template-factory-page.ts-1.component.html',
    },
  ],
  invalid: [
    {
      code: '<!-- The list. -->\n<ul></ul>',
      filename: 'factory-page.ts/inline-template-factory-page.ts-1.component.html',
      errors: [{ messageId: 'comment' }],
    },
  ],
});

const component = (styles) =>
  `@Component({ selector: 'app-belts', template: '', styles: ${styles} })\nclass Belts {}`;

typescript.run('no-comments in inline styles', noComments, {
  valid: [
    { code: component('`:host { display: block; }`') },
    {
      code: component(
        "`.icon { background: url(https://example.com/a.png); content: '/* not one */'; }`",
      ),
    },
    { code: 'const styles = `/* not a component */`;' },
  ],
  invalid: [
    {
      code: component('`/* The host. */\n:host { display: block; }`'),
      errors: [{ messageId: 'comment', line: 1 }],
    },
    {
      code: component('`:host {\n  // The host.\n  display: block;\n}`'),
      errors: [{ messageId: 'comment', line: 2 }],
    },
    {
      code: component("[`:host { display: block; }`, '.a { color: red; /* red */ }']"),
      errors: [{ messageId: 'comment' }],
    },
  ],
});
