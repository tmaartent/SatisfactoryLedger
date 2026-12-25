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
import { pickedAmong, pickOf, RiskPick } from './risk-pick';

interface Risks<R> {
  readonly risks: readonly R[];
}

interface ListedDesignRisks<R extends DesignRisk> {
  readonly report: () => Risks<R> | undefined;
  readonly linkTo: (risk: R & RiskPick, snapshot: string) => SeeIn3dLink | null;
}

interface DesignRisks<
  Tab extends string,
  R extends DesignRisk,
  Place,
> extends ListedDesignRisks<R> {
  readonly tab: Tab;
  readonly placeOf: (risk: R) => Place;
}

interface ListedUnderOne<R extends Risk> {
  readonly listed: () => readonly (Risks<R> & { readonly id: string })[] | undefined;
}

interface LinkedUnderOne<R extends Risk> {
  readonly linkTo: (risk: R & RiskPick, snapshot: string, chosen: string) => SeeIn3dLink | null;
}

interface RisksUnderOne<Tab extends string, R extends Risk, Place> extends ListedUnderOne<R> {
  readonly tab: Tab;
  readonly placeOf: (risk: R) => Place;
}

interface RiskUnderOne extends RiskPick {
  readonly chosen?: string;
}

interface RequestedRisk<Tab extends string> extends RiskUnderOne {
  readonly tab: Tab;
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
  readonly untickedDesignRisks: WritableSignal<ReadonlySet<Design['kind']>>;
  readonly shownDesignRisks: Signal<readonly Design[]>;
  readonly pickedDesignRisk: WritableSignal<Design | null>;
  readonly designRiskIn3d: Signal<SeeIn3dLink | null>;
  readonly chosen: WritableSignal<string | null>;
  readonly pickedRisk: WritableSignal<UnderOne | null>;
  readonly riskIn3d: Signal<SeeIn3dLink | null>;
  readonly lit: Signal<LitRisk<DesignTab, Design, Place> | LitRisk<Tab, UnderOne, Place> | null>;
  readonly drawn: Signal<readonly Design[]>;
  choose(requested: RequestedRisk<DesignTab | Tab>): void;
}

export type RiskChoiceWithoutDesign<Tab extends string, UnderOne extends Risk, Place> = Pick<
  RiskChoice<never, never, Tab, UnderOne, Place>,
  'chosen' | 'pickedRisk' | 'lit' | 'choose'
>;

interface RiskChoiceWithoutDesignView<Tab extends string, UnderOne extends Risk, Place> {
  readonly snapshot: () => { id: string } | undefined;
  readonly openTab: () => string | undefined;
  readonly design?: undefined;
  readonly underOne: RisksUnderOne<Tab, UnderOne, Place>;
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
  readonly underOne: RisksUnderOne<Tab, UnderOne, Place> & LinkedUnderOne<UnderOne>;
}

export function riskChoice<
  DesignTab extends string,
  Design extends DesignRisk,
  Tab extends string,
  UnderOne extends Risk,
  Place,
>(
  view: RiskChoiceView<DesignTab, Design, Tab, UnderOne, Place>,
): RiskChoice<DesignTab, Design, Tab, UnderOne, Place>;
export function riskChoice<Tab extends string, UnderOne extends Risk, Place>(
  view: RiskChoiceWithoutDesignView<Tab, UnderOne, Place>,
): RiskChoiceWithoutDesign<Tab, UnderOne, Place>;
export function riskChoice<
  DesignTab extends string,
  Design extends DesignRisk,
  Tab extends string,
  UnderOne extends Risk,
  Place,
>(
  view:
    | RiskChoiceView<DesignTab, Design, Tab, UnderOne, Place>
    | RiskChoiceWithoutDesignView<Tab, UnderOne, Place>,
):
  | RiskChoice<DesignTab, Design, Tab, UnderOne, Place>
  | RiskChoiceWithoutDesign<Tab, UnderOne, Place> {
  const { snapshot, openTab, design, underOne } = view;
  const underOneChoice = underOneRiskChoice({ snapshot, ...underOne });
  const underOneOfATab = { tab: underOne.tab, placeOf: underOne.placeOf, ...underOneChoice };
  if (!design) {
    const { lit, choose } = riskOfTheOpenTab({ openTab, underOne: underOneOfATab });
    return { chosen: underOneChoice.chosen, pickedRisk: underOneChoice.picked, lit, choose };
  }

  const designChoice = designRiskChoice({ snapshot, ...design });
  const ofTheOpenTab = riskOfTheOpenTab({
    openTab,
    design: { tab: design.tab, placeOf: design.placeOf, ...designChoice },
    underOne: underOneOfATab,
  });

  return {
    showUnusedDesignRisks: designChoice.showUnused,
    untickedDesignRisks: designChoice.unticked,
    shownDesignRisks: designChoice.shown,
    pickedDesignRisk: designChoice.picked,
    designRiskIn3d: designChoice.in3d,
    chosen: underOneChoice.chosen,
    pickedRisk: underOneChoice.picked,
    riskIn3d: underOneChoice.in3d,
    ...ofTheOpenTab,
  };
}

interface FamilyOfATab<Tab extends string, R extends Risk, Place> {
  readonly tab: Tab;
  readonly picked: () => R | null;
  readonly placeOf: (risk: R) => Place;
  choose(requested: RiskUnderOne): void;
}

interface DesignFamilyOfATab<Tab extends string, R extends Risk, Place> extends FamilyOfATab<
  Tab,
  R,
  Place
> {
  readonly shown: () => readonly R[];
}

export interface RiskOfTheOpenTab<
  DesignTab extends string,
  Design extends Risk,
  Tab extends string,
  UnderOne extends Risk,
  Place,
> {
  readonly lit: Signal<LitRisk<DesignTab, Design, Place> | LitRisk<Tab, UnderOne, Place> | null>;
  readonly drawn: Signal<readonly Design[]>;
  choose(requested: RequestedRisk<DesignTab | Tab>): void;
}

export function riskOfTheOpenTab<
  Place,
  DesignTab extends string = never,
  Design extends Risk = never,
  Tab extends string = never,
  UnderOne extends Risk = never,
>(view: {
  readonly openTab: () => string | undefined;
  readonly design?: DesignFamilyOfATab<DesignTab, Design, Place>;
  readonly underOne?: FamilyOfATab<Tab, UnderOne, Place>;
}): RiskOfTheOpenTab<DesignTab, Design, Tab, UnderOne, Place> {
  const { design, underOne } = view;
  return {
    lit: computed(() => {
      const tab = view.openTab();
      if (design && tab === design.tab) {
        const risk = design.picked();
        return risk && { tab: design.tab, risk, place: design.placeOf(risk) };
      }
      const risk = underOne && tab === underOne.tab ? underOne.picked() : null;
      return risk && underOne ? { tab: underOne.tab, risk, place: underOne.placeOf(risk) } : null;
    }),
    drawn: computed(() => (design && view.openTab() === design.tab ? design.shown() : [])),
    choose: (choice) => {
      if (design && choice.tab === design.tab) design.choose(choice);
      else underOne?.choose(choice);
    },
  };
}

interface UnderOneRiskChoice<R extends Risk> {
  readonly chosen: WritableSignal<string | null>;
  readonly picked: WritableSignal<R | null>;
  readonly in3d: Signal<SeeIn3dLink | null>;
  choose(requested: RiskUnderOne): void;
}

interface UnderOneRiskChoiceView<R extends Risk>
  extends ListedUnderOne<R>, Partial<LinkedUnderOne<R>> {
  readonly snapshot: () => { id: string } | undefined;
}

function underOneRiskChoice<R extends Risk>(
  view: UnderOneRiskChoiceView<R>,
): UnderOneRiskChoice<R> {
  const chosen = signal<string | null>(null);
  const chosenOne = computed(() => view.listed()?.find((one) => one.id === chosen()));
  const pickedFrom = computed(() => ({ snapshot: view.snapshot()?.id, holder: chosenOne() }));
  const picked = linkedSignal<ReturnType<typeof pickedFrom>, R | null>({
    source: pickedFrom,
    computation: ({ snapshot, holder }, previous) =>
      previous?.value &&
      previous.source.snapshot === snapshot &&
      previous.source.holder?.id === holder?.id &&
      holder?.risks.includes(previous.value)
        ? previous.value
        : null,
  });

  const requested = signal<RiskUnderOne | null>(null);
  effect(() => {
    const [choice, listed] = [requested(), view.listed()];
    if (!choice || !listed) return;
    const found = listed.flatMap(({ id, risks }) => {
      const risk = pickedAmong(choice, risks);
      return risk ? { id, risk } : [];
    });
    const held = found.find(({ id }) => id === choice.chosen) ?? found.at(0);
    untracked(() => {
      chosen.set(held?.id ?? null);
      picked.set(held?.risk ?? null);
    });
    requested.set(null);
  });

  return {
    chosen,
    picked,
    in3d: computed(() => {
      const [risk, holder, snapshot] = [picked(), chosenOne(), view.snapshot()?.id];
      return risk && holder && snapshot && view.linkTo
        ? view.linkTo(pickOf(risk, holder.risks), snapshot, holder.id)
        : null;
    }),
    choose: (risk) => requested.set(risk),
  };
}

export interface DesignRiskChoice<R extends DesignRisk> {
  readonly showUnused: WritableSignal<boolean>;
  readonly unticked: WritableSignal<ReadonlySet<R['kind']>>;
  readonly shown: Signal<readonly R[]>;
  readonly picked: WritableSignal<R | null>;
  readonly in3d: Signal<SeeIn3dLink | null>;
  choose(requested: RiskPick): void;
}

interface DesignRiskChoiceView<R extends DesignRisk> extends ListedDesignRisks<R> {
  readonly snapshot: () => { id: string } | undefined;
}

export function designRiskChoice<R extends DesignRisk>(
  view: DesignRiskChoiceView<R>,
): DesignRiskChoice<R> {
  const showUnused = signal(false);
  const unticked = signal<ReadonlySet<R['kind']>>(new Set());
  const filter = computed(() => ({ showUnused: showUnused(), unticked: unticked() }));
  const listing = computed(() => {
    const [listedIn, wanted] = [view.report(), filter()];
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

  const requested = signal<RiskPick | null>(null);
  effect(() => {
    const [choice, report] = [requested(), view.report()];
    if (!choice || !report) return;
    const risk = pickedAmong(choice, report.risks);
    untracked(() => {
      if (risk?.unused) showUnused.set(true);
      if (risk && unticked().has(risk.kind))
        unticked.update((kinds) => new Set([...kinds].filter((kind) => kind !== risk.kind)));
      picked.set(risk);
    });
    requested.set(null);
  });

  return {
    showUnused,
    unticked,
    shown: computed(() => listing().shown),
    picked,
    in3d: computed(() => {
      const [risk, report, snapshot] = [picked(), view.report(), view.snapshot()?.id];
      return risk && report && snapshot ? view.linkTo(pickOf(risk, report.risks), snapshot) : null;
    }),
    choose: (risk) => requested.set(risk),
  };
}
