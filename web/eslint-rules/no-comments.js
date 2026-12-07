const ruleList = String.raw`(\s+[\w@/-]+(\s*,\s*[\w@/-]+)*)?`;
const directives = [
  new RegExp(String.raw`^\s*eslint-(disable|disable-next-line|disable-line|enable)${ruleList}\s*$`),
  /^\s*@ts-expect-error\s*$/,
];

const isDirective = (comment) => directives.some((directive) => directive.test(comment.value));

const endOf = (text, closing, from) => {
  const at = text.indexOf(closing, from);
  return at < 0 ? text.length : at + closing.length;
};

const scssCommentStarts = (text) => {
  const starts = [];
  let at = 0;
  while (at < text.length) {
    if (text.startsWith('//', at)) {
      starts.push(at);
      at = endOf(text, '\n', at);
    } else if (text.startsWith('/*', at)) {
      starts.push(at);
      at = endOf(text, '*/', at + 2);
    } else if (text.slice(at, at + 4).toLowerCase() === 'url(') {
      at = endOf(text, ')', at + 4);
    } else if (text[at] === '"' || text[at] === "'") {
      at = endOf(text, text[at], at + 1);
    } else {
      at++;
    }
  }
  return starts;
};

const styleTexts = (node) => {
  if (node.type === 'ArrayExpression') return node.elements.filter(Boolean).flatMap(styleTexts);
  if (node.type === 'TemplateLiteral') {
    return node.quasis.map((quasi) => ({ text: quasi.value.raw, start: quasi.range[0] + 1 }));
  }
  if (node.type === 'Literal' && typeof node.value === 'string') {
    return [{ text: node.raw.slice(1, -1), start: node.range[0] + 1 }];
  }
  return [];
};

module.exports = {
  meta: {
    type: 'suggestion',
    schema: [],
    messages: { comment: 'No comments (ADR-0036): say it in a name, a type or a test.' },
  },
  create: (context) => {
    const { sourceCode } = context;
    const report = (index) => {
      const start = sourceCode.getLocFromIndex(index);
      context.report({ loc: { start, end: start }, messageId: 'comment' });
    };
    return {
      Program: () => {
        sourceCode
          .getAllComments()
          .filter((comment) => !isDirective(comment))
          .forEach((comment) => context.report({ loc: comment.loc, messageId: 'comment' }));
      },
      'Decorator[expression.callee.name="Component"] Property[key.name="styles"]': (property) => {
        styleTexts(property.value).forEach(({ text, start }) =>
          scssCommentStarts(text).forEach((offset) => report(start + offset)),
        );
      },
    };
  },
};
