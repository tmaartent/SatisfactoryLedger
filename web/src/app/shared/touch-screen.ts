export function touchScreen(): boolean {
  return window.matchMedia?.('(hover: none)').matches ?? false;
}
