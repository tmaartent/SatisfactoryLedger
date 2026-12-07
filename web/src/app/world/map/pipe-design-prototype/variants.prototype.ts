// PROTOTYPE (branch prototype/pipe-design-ui): the Pipe design tab's three variants. See design-risks.prototype.ts.
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';

import {
  PipeDesignPrototype,
  PrototypeRisk,
  machineSummary,
  metresLeft,
  ruleColours,
  ruleTexts,
} from './design-risks.prototype';

const shared = `
  :host { display: block; font-size: 13px; }
  .muted { opacity: .7; }
  .chip { display: inline-block; padding: 0 6px; border-radius: 8px; font-size: 11px; font-weight: 600; color: #000; }
  .unfed { display: inline-block; padding: 0 6px; border-radius: 8px; font-size: 11px; border: 1px dashed currentColor; opacity: .8; }
  a { color: inherit; }
  ul { list-style: none; margin: 0; padding: 0; }
`;

/** A: a checklist by rule. The manual's order, a count per rule, each hit one line. */
@Component({
  selector: 'app-pipe-design-by-rule',
  imports: [RouterLink],
  template: `
    <p class="muted">
      What the Pipeline Manual says will fail, by rule. {{ data.risks().length }} in all.
    </p>
    @for (group of data.byRule(); track group.rule) {
      <details>
        <summary>
          <span class="chip" [style.background]="colour(group.rule)">{{ group.risks.length }}</span>
          <strong>{{ group.name }}</strong>
          <span class="muted">· rule {{ group.rule }}, {{ group.pages }}</span>
        </summary>
        <ul>
          @for (risk of group.risks; track $index) {
            <li>
              <a
                [routerLink]="[]"
                [queryParams]="{ focus: risk.focus }"
                queryParamsHandling="merge"
                >{{ risk.pieceName }}</a
              >
              @if (risk.nothingFeeds) {
                <span class="unfed">nothing feeds it yet</span>
              }
              <div class="muted">{{ summary(risk.machines) }}</div>
              <div>{{ risk.what }}</div>
            </li>
          }
        </ul>
      </details>
    }
  `,
  styles:
    shared +
    `
    details { border-bottom: 1px solid rgb(128 128 128 / 25%); padding: 6px 0; }
    summary { cursor: pointer; display: flex; gap: 6px; align-items: baseline; }
    li { padding: 6px 0 6px 18px; }
  `,
})
export class PipeDesignByRule {
  protected readonly data = inject(PipeDesignPrototype);
  protected colour = (rule: string) => ruleColours[rule] ?? '#999';
  protected summary = machineSummary;
}

/** B: by network. The networks with the most to fix first, each named by its machines; unfinished ones apart. */
@Component({
  selector: 'app-pipe-design-by-network',
  imports: [RouterLink],
  template: `
    <p class="muted">
      Your pipe networks with something to fix, the most first. {{ running().length }} running,
      {{ unfinished().length }} unfinished.
    </p>
    <h4>Running</h4>
    @for (network of running(); track network.network) {
      <section>
        <div class="head">
          <strong>{{ network.fluid ?? 'Unknown fluid' }}</strong>
          <span class="muted">{{ summary(network.machines) }}</span>
        </div>
        <ul>
          @for (risk of network.risks; track $index) {
            <li>
              <span class="chip" [style.background]="colour(risk.rule)">{{ risk.rule }}</span>
              <a
                [routerLink]="[]"
                [queryParams]="{ focus: risk.focus }"
                queryParamsHandling="merge"
                >{{ risk.name }}</a
              >
              <span class="muted">· {{ risk.what }}</span>
            </li>
          }
        </ul>
      </section>
    }
    <h4>Unfinished: nothing feeds these yet</h4>
    @for (network of unfinished(); track network.network) {
      <section class="unfinished">
        <div class="head">
          <strong>{{ network.fluid ?? 'No fluid yet' }}</strong>
          <span class="muted">{{ summary(network.machines) }}</span>
        </div>
        <ul>
          @for (risk of network.risks; track $index) {
            <li>
              <span class="chip" [style.background]="colour(risk.rule)">{{ risk.rule }}</span>
              <a
                [routerLink]="[]"
                [queryParams]="{ focus: risk.focus }"
                queryParamsHandling="merge"
                >{{ risk.name }}</a
              >
            </li>
          }
        </ul>
      </section>
    }
  `,
  styles:
    shared +
    `
    h4 { margin: 14px 0 6px; }
    section { border: 1px solid rgb(128 128 128 / 30%); border-radius: 8px; padding: 8px; margin-bottom: 8px; }
    section.unfinished { border-style: dashed; opacity: .85; }
    .head { display: flex; flex-direction: column; margin-bottom: 4px; }
    li { padding: 2px 0; }
  `,
})
export class PipeDesignByNetwork {
  protected readonly data = inject(PipeDesignPrototype);
  protected colour = (rule: string) => ruleColours[rule] ?? '#999';
  protected summary = machineSummary;
  protected running = () => this.data.byNetwork().filter((network) => !network.unfed);
  protected unfinished = () => this.data.byNetwork().filter((network) => network.unfed);
}

/** C: on the map. A marker per design risk, coloured by rule; the tab is only the legend and its switches. */
@Component({
  selector: 'app-pipe-design-on-map',
  template: `
    <p class="muted">
      Each marker on the map is a design risk; click one for what it is. Switch rules on and off
      here.
    </p>
    <ul>
      @for (group of data.byRule(); track group.rule) {
        <li>
          <label>
            <input
              type="checkbox"
              [checked]="data.shownRules().has(group.rule)"
              (change)="data.toggle(group.rule)"
            />
            <span class="dot" [style.background]="colour(group.rule)"></span>
            {{ group.name }} <span class="muted">· {{ group.risks.length }}</span>
          </label>
        </li>
      }
    </ul>
    <label class="unfed-switch">
      <input
        type="checkbox"
        [checked]="data.showUnfed()"
        (change)="data.showUnfed.set(!data.showUnfed())"
      />
      Show networks nothing feeds yet
    </label>
    <p class="muted">{{ data.onMap().length }} on the map.</p>
  `,
  styles:
    shared +
    `
    li { padding: 3px 0; }
    label { display: flex; gap: 6px; align-items: center; cursor: pointer; }
    .dot { width: 12px; height: 12px; border-radius: 50%; border: 1px solid #000; }
    .unfed-switch { margin-top: 10px; }
  `,
})
export class PipeDesignOnMap {
  protected readonly data = inject(PipeDesignPrototype);
  protected colour = (rule: string) => ruleColours[rule] ?? '#999';
}

/** D: A's detail with C's switches: per rule a summary and its hits, a checkbox to show them on the map, unconnected networks hidden. */
@Component({
  selector: 'app-pipe-design-combined',
  imports: [RouterLink],
  template: `
    <p class="muted">
      What the Pipeline Manual says will fail. Tick a kind to show it on the map.
      {{ visible().length }} shown.
    </p>
    <label class="switch">
      <input
        type="checkbox"
        [checked]="data.showUnconnected()"
        (change)="data.showUnconnected.set(!data.showUnconnected())"
      />
      Show unconnected networks (no machine on them yet)
    </label>
    @for (group of groups(); track group.rule) {
      <details>
        <summary>
          <input
            type="checkbox"
            [checked]="data.shownRules().has(group.rule)"
            (click)="$event.stopPropagation()"
            (change)="data.toggle(group.rule)"
            aria-label="Show on the map"
          />
          <span class="dot" [style.background]="colour(group.rule)"></span>
          <strong>{{ text(group.rule).title }}</strong>
          <span class="muted">· {{ group.risks.length }}</span>
        </summary>
        <p class="about">
          {{ text(group.rule).summary }}
          <span class="muted">Pipeline Manual, {{ group.pages }}.</span>
        </p>
        <ul>
          @for (risk of group.risks; track $index) {
            <li>
              <a
                [routerLink]="[]"
                [queryParams]="{ focus: risk.focus }"
                queryParamsHandling="merge"
                >{{ risk.pieceName }}</a
              >
              <span class="muted"> · {{ summary(risk.machines) }}</span>
              <div>{{ detail(risk) }}</div>
            </li>
          }
        </ul>
      </details>
    }
  `,
  styles:
    shared +
    `
    .switch { display: flex; gap: 6px; align-items: center; margin: 6px 0 10px; cursor: pointer; }
    details { border-bottom: 1px solid rgb(128 128 128 / 25%); padding: 6px 0; }
    summary { cursor: pointer; display: flex; gap: 6px; align-items: center; }
    .dot { width: 12px; height: 12px; border-radius: 50%; border: 1px solid #000; flex: none; }
    .about { margin: 6px 0 4px 18px; }
    li { padding: 5px 0 5px 18px; }
  `,
})
export class PipeDesignCombined {
  protected readonly data = inject(PipeDesignPrototype);
  protected colour = (rule: string) => ruleColours[rule] ?? '#999';
  protected text = (rule: string) => ruleTexts[rule] ?? { title: rule, summary: '' };
  protected summary = machineSummary;
  protected visible = () => this.data.connected();
  protected groups = () => {
    const groups = new Map<string, PrototypeRisk[]>();
    for (const risk of this.data.connected())
      groups.set(risk.rule, [...(groups.get(risk.rule) ?? []), risk]);
    return [...groups.entries()].map(([rule, risks]) => ({ rule, pages: risks[0].pages, risks }));
  };
  /** The numbers, shorter: near the limit as the height left, the rest as the probe said it. */
  protected detail = (risk: PrototypeRisk) =>
    (risk.rule === '10' ? metresLeft(risk) : null) ?? risk.what;
}
