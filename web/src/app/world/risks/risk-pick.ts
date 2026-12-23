import { Risk } from './design-listing';

export interface RiskPick extends Risk {
  readonly nth?: number;
}

const likeThe =
  ({ kind, sitsAt }: Risk) =>
  (risk: Risk) =>
    risk.kind === kind && risk.sitsAt === sitsAt;

export function pickOf<R extends Risk>(risk: R, among: readonly R[]): R & RiskPick {
  const at = among.filter(likeThe(risk)).indexOf(risk);
  return at > 0 ? { ...risk, nth: at + 1 } : risk;
}

export function pickedAmong<R extends Risk>(pick: RiskPick, among: readonly R[]): R | null {
  const alike = among.filter(likeThe(pick));
  return alike.at((pick.nth ?? 1) - 1) ?? alike.at(0) ?? null;
}
