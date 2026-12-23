// Names the answers two recordings (e2e/fixtures/api.json) differ in, snapshot and factory ids and dates aside: what a
// new recording changed. Called by scripts/agent/record-e2e.sh:
//
//   node e2e/recording-diff.mjs <old api.json> <new api.json>
import { readFileSync } from 'node:fs';

const [before, after] = process.argv.slice(2).map((file) => JSON.parse(readFileSync(file, 'utf8')));
if (!before || !after) {
  console.error('Usage: node e2e/recording-diff.mjs <old api.json> <new api.json>');
  process.exit(2);
}

const ids = ['snapshot', 'pipes', 'rails', 'trucks', 'factory'];
const dates =
  /"(importedAt|savedAt|takenAt|requestedAt|finishedAt|workedOutAt|startedAt)":"[^"]*"|"gameBuild":\d+/g;

/** The text with the recording's own ids named by their role, and its dates left out. */
function plain(recording, value) {
  let text = JSON.stringify(value);
  for (const id of ids) if (recording[id]) text = text.split(recording[id]).join(id.toUpperCase());
  return text.replace(dates, '');
}

const answers = (recording) =>
  new Map(
    Object.entries(recording.answers).map(([key, { body }]) => [
      plain(recording, key),
      plain(recording, body),
    ]),
  );
const [old, now] = [answers(before), answers(after)];

const lines = [
  ...[...old.keys()].filter((key) => !now.has(key)).map((key) => `gone     ${key}`),
  ...[...now.keys()].filter((key) => !old.has(key)).map((key) => `new      ${key}`),
  ...[...now.keys()]
    .filter((key) => old.has(key) && old.get(key) !== now.get(key))
    .map((key) => `differs  ${key}`),
];
console.log(lines.length ? lines.join('\n') : 'the same answers, ids and dates aside');
