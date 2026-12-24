export const sameContent = (before: unknown, now: unknown): boolean =>
  JSON.stringify(before) === JSON.stringify(now);
