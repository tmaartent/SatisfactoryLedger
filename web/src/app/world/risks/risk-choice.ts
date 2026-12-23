import {
  computed,
  effect,
  linkedSignal,
  signal,
  Signal,
  untracked,
  WritableSignal,
} from '@angular/core';

import { SeeIn3dLink } from '../area/see-in-3d';
import { DesignRisk, listedRisks, Risk } from './design-listing';

interface Risks<R> {
  readonly risks: readonly R[];
}

interface DesignRisks<Tab extends string, R extends DesignRisk, Place> {
  readonly tab: Tab;
  readonly report: () => Risks<R> | undefined;
  readonly placeOf: (risk: R) => Place;
  readonly linkTo: (risk: R, snapshot: string) => SeeIn3dLink | null;
}

interface RisksUnderOne<Tab extends string, R extends Risk, Place> {
  readonly tab: Tab;
  readonly listed: () => readonly (Risks<R> & { readonly id: string })[] | undefined;
  readonly placeOf: (risk: R) => Place;
  readonly linkTo: (risk: R, snapshot: string, chosen: string) => SeeIn3dLink | null;
}

interface RequestedRisk<Tab extends string> {
  readonly tab: Tab;
  readonly kind: string;
  readonly sitsAt: string;
  readonly chosen?: string;
}

interface LitRisk<Tab extends string, R extends Risk, Place> {
  readonly tab: Tab;
  readonly risk: R;
  readonly place: Place;
}

export interface RiskChoice<
  DesignTab extends string,
  Design extends DesignRisk,
  Tab extends string,
  UnderOne extends Risk,
  Place,
> {
  readonly showUnusedDesignRisks: WritableSignal<boolean>;
  readonly pickedDesignRisk: WritableSignal<Design | null>;
  readonly designRiskIn3d: Signal<SeeIn3dLink | null>;
  readonly chosen: WritableSignal<string | null>;
  readonly pickedRisk: WritableSignal<UnderOne | null>;
  readonly riskIn3d: Signal<SeeIn3dLink | null>;
  readonly lit: Signal<LitRisk<DesignTab, Design, Place> | LitRisk<Tab, UnderOne, Place> | null>;
  choose(requested: RequestedRisk<DesignTab | Tab>): void;
}

interface RiskChoiceView<
  DesignTab extends string,
  Design extends DesignRisk,
  Tab extends string,
  UnderOne extends Risk,
  Place,
> {
  readonly snapshot: () => { id: string } | undefined;
  readonly openTab: () => string | undefined;
  readonly design: DesignRisks<DesignTab, Design, Place>;
  readonly underOne: RisksUnderOne<Tab, UnderOne, Place>;
}

export function riskChoice<
  DesignTab extends string,
  Design extends DesignRisk,
  Tab extends string,
  UnderOne extends Risk,
  Place,
>(
  view: RiskChoiceView<DesignTab, Design, Tab, UnderOne, Place>,
): RiskChoice<DesignTab, Design, Tab, UnderOne, Place> {
  const { design, underOne } = view;
  const { showUnused, picked: pickedDesignRisk } = designRiskChoice(design.report);
  const chosen = signal<string | null>(null);
  const pickedRisk = linkedSignal<string | null, UnderOne | null>({
    source: chosen,
    computation: () => null,
  });

  const requested = signal<RequestedRisk<DesignTab | Tab> | null>(null);
  effect(() => {
    const choice = requested();
    if (!choice) return;
    const isRequested = (risk: Risk) => risk.kind === choice.kind && risk.sitsAt === choice.sitsAt;
    if (choice.tab === design.tab) {
      const report = design.report();
      if (!report) return;
      const risk = report.risks.find(isRequested) ?? null;
      untracked(() => {
        if (risk?.unused) showUnused.set(true);
        pickedDesignRisk.set(risk);
      });
    } else {
      const listed = underOne.listed();
      if (!listed) return;
      const holders = listed.filter(({ risks }) => risks.some(isRequested));
      const holder = holders.find((one) => one.id === choice.chosen) ?? holders.at(0);
      untracked(() => {
        chosen.set(holder?.id ?? null);
        pickedRisk.set(holder?.risks.find(isRequested) ?? null);
      });
    }
    requested.set(null);
  });

  return {
    showUnusedDesignRisks: showUnused,
    pickedDesignRisk,
    designRiskIn3d: computed(() => {
      const [risk, snapshot] = [pickedDesignRisk(), view.snapshot()?.id];
      return risk && snapshot ? design.linkTo(risk, snapshot) : null;
    }),
    chosen,
    pickedRisk,
    riskIn3d: computed(() => {
      const [risk, holder, snapshot] = [pickedRisk(), chosen(), view.snapshot()?.id];
      return risk && holder && snapshot ? underOne.linkTo(risk, snapshot, holder) : null;
    }),
    lit: computed(() => {
      const tab = view.openTab();
      if (tab === design.tab) {
        const risk = pickedDesignRisk();
        return risk && { tab: design.tab, risk, place: design.placeOf(risk) };
      }
      const risk = tab === underOne.tab ? pickedRisk() : null;
      return risk && { tab: underOne.tab, risk, place: underOne.placeOf(risk) };
    }),
    choose: (choice) => requested.set(choice),
  };
}

export interface DesignRiskChoice<R extends DesignRisk> {
  readonly showUnused: WritableSignal<boolean>;
  readonly unticked: WritableSignal<ReadonlySet<R['kind']>>;
  readonly shown: Signal<readonly R[]>;
  readonly picked: WritableSignal<R | null>;
}

export function designRiskChoice<R extends DesignRisk>(
  report: () => Risks<R> | undefined,
): DesignRiskChoice<R> {
  const showUnused = signal(false);
  const unticked = signal<ReadonlySet<R['kind']>>(new Set());
  const filter = computed(() => ({ showUnused: showUnused(), unticked: unticked() }));
  const listing = computed(() => {
    const [listedIn, wanted] = [report(), filter()];
    const listed = listedIn ? listedRisks(listedIn, wanted.showUnused) : [];
    return {
      report: listedIn,
      filter: wanted,
      shown: listed.filter((risk) => !wanted.unticked.has(risk.kind)),
    };
  });
  const picked = linkedSignal<ReturnType<typeof listing>, R | null>({
    source: listing,
    computation: ({ report, filter, shown }, previous) =>
      previous?.value &&
      previous.source.report === report &&
      previous.source.filter !== filter &&
      shown.includes(previous.value)
        ? previous.value
        : null,
  });
  return { showUnused, unticked, shown: computed(() => listing().shown), picked };
}
