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

export interface DesignRisksToChoose<Tab extends string, R extends DesignRisk, Place> {
  readonly tab: Tab;
  readonly report: () => Risks<R> | undefined;
  readonly placeOf: (risk: R) => Place;
  readonly linkTo: (risk: R, snapshot: string) => SeeIn3dLink | null;
}

export interface RisksUnderOneToChoose<Tab extends string, R extends Risk, Place> {
  readonly tab: Tab;
  readonly listed: () => readonly (Risks<R> & { readonly id: string })[] | undefined;
  readonly placeOf: (risk: R) => Place;
  readonly linkTo: (risk: R, snapshot: string, chosen: string) => SeeIn3dLink | null;
}

export interface RequestedRisk<Tab extends string> {
  readonly tab: Tab;
  readonly kind: string;
  readonly sitsAt: string;
  readonly chosen?: string;
}

export interface LitRisk<Tab extends string, R extends Risk, Place> {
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

export interface RiskChoiceView<
  DesignTab extends string,
  Design extends DesignRisk,
  Tab extends string,
  UnderOne extends Risk,
  Place,
> {
  readonly snapshot: () => { id: string } | undefined;
  readonly openTab: () => string | undefined;
  readonly design: DesignRisksToChoose<DesignTab, Design, Place>;
  readonly underOne: RisksUnderOneToChoose<Tab, UnderOne, Place>;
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
  const { showUnused, picked: pickedDesignRisk } = pickedWhileListed(design.report);
  const chosen = signal<string | null>(null);
  const pickedRisk = linkedSignal<string | null, UnderOne | null>({
    source: chosen,
    computation: () => null,
  });

  const requested = signal<RequestedRisk<DesignTab | Tab> | null>(null);
  effect(() => {
    const choice = requested();
    if (!choice) return;
    const names = (risk: Risk) => risk.kind === choice.kind && risk.sitsAt === choice.sitsAt;
    if (choice.tab === design.tab) {
      const report = design.report();
      if (!report) return;
      const risk = report.risks.find(names) ?? null;
      untracked(() => {
        if (risk?.unused) showUnused.set(true);
        pickedDesignRisk.set(risk);
      });
    } else {
      const listed = underOne.listed();
      if (!listed) return;
      const holding = listed.filter((one) => one.risks.some(names));
      const holder = holding.find((one) => one.id === choice.chosen) ?? holding.at(0);
      untracked(() => {
        chosen.set(holder?.id ?? null);
        pickedRisk.set(holder?.risks.find(names) ?? null);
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

function pickedWhileListed<R extends DesignRisk>(
  report: () => Risks<R> | undefined,
): { showUnused: WritableSignal<boolean>; picked: WritableSignal<R | null> } {
  const showUnused = signal(false);
  const listing = computed(() => {
    const shown = report();
    const unused = showUnused();
    return {
      report: shown,
      showUnused: unused,
      listed: shown ? listedRisks(shown, unused) : [],
    };
  });
  const picked = linkedSignal<ReturnType<typeof listing>, R | null>({
    source: listing,
    computation: (listing, previous) =>
      previous?.value &&
      previous.source.report === listing.report &&
      previous.source.showUnused !== listing.showUnused &&
      listing.listed.includes(previous.value)
        ? previous.value
        : null,
  });
  return { showUnused, picked };
}
