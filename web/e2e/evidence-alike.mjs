// Finds near-identical evidence screenshots, so a PR publishes one shot per view that looks different (skill
// page-evidence). It compares every pair of the given shots on each device; a pair whose shots differ by less than the
// limit (the share of pixels) on every device is a near-duplicate. Called by scripts/agent/pr-evidence.sh:
//
//   node e2e/evidence-alike.mjs <evidence dir> <limit %> <name>...   exit 1 and one line per near-duplicate pair
//   node e2e/evidence-alike.mjs --all <evidence dir> <name>...       every pair with its share, to calibrate the limit
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import pixelmatch from 'pixelmatch';
import { PNG } from 'pngjs';

const args = process.argv.slice(2);
const all = args[0] === '--all';
const [dir, ...rest] = all ? args.slice(1) : args;
const limit = all ? Infinity : Number(rest.shift());
const names = rest;
if (!dir || Number.isNaN(limit) || names.length === 0) {
  console.error(
    'Usage: node e2e/evidence-alike.mjs <evidence dir> <limit %> <name>... | --all <evidence dir> <name>...',
  );
  process.exit(2);
}

/** The share of pixels that differ, in %; shots of different sizes differ entirely. */
function differs(a, b) {
  if (a.width !== b.width || a.height !== b.height) return 100;
  return (
    (pixelmatch(a.data, b.data, null, a.width, a.height, { threshold: 0.1 }) /
      (a.width * a.height)) *
    100
  );
}

// Per pair, the most its shots differ on any device: a shot that shows something new on one device keeps its place.
const most = new Map();
for (const device of readdirSync(dir).sort()) {
  const shots = names
    .filter((name) => existsSync(join(dir, device, `${name}.png`)))
    .map((name) => ({ name, png: PNG.sync.read(readFileSync(join(dir, device, `${name}.png`))) }));
  for (let i = 0; i < shots.length; i++) {
    for (let j = i + 1; j < shots.length; j++) {
      const pair = `${shots[i].name} ~ ${shots[j].name}`;
      most.set(pair, Math.max(most.get(pair) ?? 0, differs(shots[i].png, shots[j].png)));
    }
  }
}

const alike = [...most].filter(([, share]) => share < limit).sort(([, a], [, b]) => a - b);
for (const [pair, share] of alike)
  console.log(`${pair}: at most ${share.toFixed(1)}% of pixels differ on any device`);
process.exit(!all && alike.length > 0 ? 1 : 0);
