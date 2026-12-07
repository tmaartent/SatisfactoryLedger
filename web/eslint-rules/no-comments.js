const ruleList = String.raw`(\s+[\w@/-]+(\s*,\s*[\w@/-]+)*)?`;
const directives = [
  new RegExp(String.raw`^\s*eslint-(disable|disable-next-line|disable-line|enable)${ruleList}\s*$`),
  /^\s*@ts-expect-error\s*$/,
];

const isDirective = (comment) => directives.some((directive) => directive.test(comment.value));

module.exports = {
  meta: {
    type: 'suggestion',
    schema: [],
    messages: { comment: 'No comments (ADR-0036): say it in a name, a type or a test.' },
  },
  create: (context) => ({
    Program: () => {
      context.sourceCode
        .getAllComments()
        .filter((comment) => !isDirective(comment))
        .forEach((comment) => context.report({ loc: comment.loc, messageId: 'comment' }));
    },
  }),
};
