import { ArrangementSummary } from '../../api/models/arrangement-summary';

const foundationSideMetres = 8;

export function metres(foundations: number): number {
  return foundations * foundationSideMetres;
}

export function foundations(metres: number): number {
  return metres / foundationSideMetres;
}

const foundationHeightMetres = 4;

export function ceilingMetres(heights: number): number {
  return heights * foundationHeightMetres;
}

export function ceilingHeights(metres: number): number {
  return metres / foundationHeightMetres;
}

export type SolverTime = 'fast' | 'balanced' | 'thorough';

const solverSeconds: Record<SolverTime, number> = { fast: 15, balanced: 60, thorough: 600 };

export function solverTime(time: SolverTime): number {
  return solverSeconds[time];
}

export function solverTimeOf(seconds: number): SolverTime {
  return seconds >= solverSeconds.thorough
    ? 'thorough'
    : seconds >= solverSeconds.balanced
      ? 'balanced'
      : 'fast';
}

export function saving(costNow: number, cost: number): string {
  if (costNow <= 0) return '—';
  return `−${Math.round(((costNow - cost) / costNow) * 100)}%`;
}

export function runStatus(run: ArrangementSummary): string {
  if (run.status === 'pending') return 'Computing…';
  if (run.status === 'failed') return `Failed: ${run.error ?? ''}`;
  return run.quality === 'optimal'
    ? 'Optimal'
    : run.quality === 'feasible'
      ? 'Best found in time'
      : 'No layout found: nothing placed';
}

export function runSummary(run: ArrangementSummary): string {
  const size = (metres: number) => String(Math.round(foundations(metres) * 10) / 10);
  const parts = [
    run.footprints ? 'footprints' : `${size(run.plotWidthMetres)} × ${size(run.plotDepthMetres)}`,
    `roads ${size(run.roadXMetres)} · ${size(run.roadYMetres)}`,
  ];
  if (run.supplyLines) parts.push('supply lines');
  if (run.costNow !== null && run.cost !== null) parts.push(saving(run.costNow, run.cost));
  if (run.unroutedBelts) parts.push(`${run.unroutedBelts} not routed`);
  if (run.lastResortCrossings)
    parts.push(`${run.lastResortCrossings} crossing${run.lastResortCrossings === 1 ? '' : 's'}`);
  if ((run.placements ?? 1) > 1) parts.push(`best of ${run.placements} placements`);
  parts.push(runStatus(run));
  return parts.join(' · ');
}
