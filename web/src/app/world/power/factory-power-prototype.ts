// PROTOTYPE (#565), throwaway: power on a factory's page, ?variant=A|B|C.
import { Component, computed, input, resource } from '@angular/core';
import { RouterLink } from '@angular/router';
import { inject } from '@angular/core';
import { Api } from '../../api/api';
import { getSnapshot } from '../../api/fn/world/get-snapshot';
import { loaded } from '../../shared/loaded';
import { PrototypeSwitcher } from '../../shared/prototype-switcher';
import { loadPower, PowerSwitch, sidesWithout, switchName, variantOf, Variants, watts } from './power-prototype-data';

@Component({
  selector: 'app-factory-power-prototype',
  imports: [RouterLink, PrototypeSwitcher],
  template: `
    @if (own(); as f) {
      @if (variant() === 'A') {
        <p>Uses: <b>{{ watts(f.now) }}</b> now · {{ watts(f.all) }} with everything running <span class="muted">· {{ watts(f.peak) }} at peak</span>
          @for (g of f.grids; track g.grid) { · on @if (g.grid < 0) { <span class="bad">no grid: {{ g.n }} not connected</span> } @else { <a [routerLink]="['/snapshots', id(), 'map']" [queryParams]="{ variant: 'A' }">{{ power()!.grids[g.grid].name }}</a> } @if (f.grids.length > 1) { ({{ watts(g.now) }}) } }
        </p>
      }
      @if (variant() === 'B') {
        <h2>Power</h2>
        <div class="path">
          @if (grid(); as g) { <div class="box"><b>{{ g.name }}</b><span>{{ watts(g.now) }} of {{ watts(g.makeNow) }}</span></div> }
          @for (s of way(); track s.id) { <span class="arrow">→</span><div class="box switch"><b>◆ {{ name(s) }}</b><span>{{ s.priority ? 'group ' + s.priority + ': off by itself, ' + before(s) + ' before it' : 'never off by itself' }}</span></div> }
          <span class="arrow">→</span><div class="box own"><b>{{ f.name }}</b><span>{{ watts(f.now) }} now · {{ watts(f.all) }} running</span></div>
        </div>
        @if (!way().length) { <p class="muted">No switch cuts this factory off by itself.</p> }
        @if (sharing().length) { <p class="muted">Behind the same switch: {{ sharing().join(', ') }}</p> }
      }
      @if (variant() === 'C') {
        <h2>Power</h2>
        <table><tr><th>Name</th><th>Now</th><th>Everything running</th><th>Peak</th></tr>
          @for (k of f.kinds; track k.name) { <tr><td>{{ k.n }} × {{ k.name }}</td><td>{{ watts(k.now) }}</td><td>{{ watts(k.all) }}</td><td>{{ watts(k.peak) }}</td></tr> }
          <tr class="sum"><td>Total</td><td>{{ watts(f.now) }}</td><td>{{ watts(f.all) }}</td><td>{{ watts(f.peak) }}</td></tr>
          @for (g of f.grids; track g.grid) { @if (g.grid >= 0) { <tr class="muted"><td>Share of {{ power()!.grids[g.grid].name }}</td><td>{{ share(g.now, power()!.grids[g.grid].now) }}</td><td>{{ share(g.all, power()!.grids[g.grid].all) }}</td><td></td></tr> } }
        </table>
      }
    }
    <app-prototype-switcher [variants]="variants" [current]="variant()" />
  `,
  styles: `
    .muted { color: var(--mat-sys-on-surface-variant); } .bad { color: var(--mat-sys-error); } a { color: var(--mat-sys-primary); }
    .path { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
    .box { display: grid; padding: 8px 12px; border: 1px solid var(--mat-sys-outline-variant); border-radius: 8px; }
    .switch { border-color: #ba68c8; } .own { border-color: #ffca28; }
    table { border-collapse: collapse; margin-bottom: 16px; } td, th { padding: 6px 16px 6px 0; text-align: right; border-bottom: 1px solid var(--mat-sys-outline-variant); } td:first-child, th:first-child { text-align: left; } .sum { font-weight: 600; }
  `,
})
export class FactoryPowerPrototype {
  private readonly api = inject(Api);
  readonly id = input.required<string>();
  readonly factoryId = input.required<string>();
  readonly key = input<string>();
  protected readonly variants = Variants;
  protected readonly variant = computed(() => variantOf(this.key()));
  protected readonly watts = watts;
  protected readonly name = switchName;
  private readonly file = resource({ params: () => this.id(), loader: async ({ params }) => loadPower((await this.api.invoke(getSnapshot, { id: params })).sessionName) });
  protected readonly power = computed(() => loaded(this.file) ?? null);
  protected readonly own = computed(() => this.power()?.factories[this.factoryId()] ?? null);
  protected readonly grid = computed(() => { const g = this.own()?.grids[0]?.grid; return g === undefined || g < 0 ? null : this.power()!.grids[g]; });
  protected readonly way = computed((): PowerSwitch[] => {
    const power = this.power(); const grid = this.grid(); const parts = this.own()?.parts ?? [];
    if (!power || !grid) return [];
    return power.switches.filter((s) => s.on && grid.parts.includes(s.a ?? -1))
      .map((s) => ({ s, cut: sidesWithout(power, grid, new Set([s.id]))[1] }))
      .filter(({ cut }) => cut && cut.makeNow === 0 && parts.every((p) => cut.parts.includes(p)))
      .sort((a, b) => b.cut.parts.length - a.cut.parts.length).map(({ s }) => s);
  });
  protected readonly sharing = computed(() => {
    const s = this.way().at(-1); const power = this.power(); const grid = this.grid();
    if (!s || !power || !grid) return [];
    const cut = sidesWithout(power, grid, new Set([s.id]))[1].parts;
    return [...new Set(cut.flatMap((p) => power.parts[p].factories.filter((f) => f.id !== this.factoryId()).map((f) => f.name)))];
  });
  protected before(s: PowerSwitch): string {
    const n = this.power()!.switches.filter((o) => o.on && o.priority > s.priority).length;
    return n === 1 ? '1 switch goes' : `${n} switches go`;
  }
  protected share(n: number, of: number): string { return of ? `${((100 * n) / of).toFixed(1)}%` : ''; }
}
