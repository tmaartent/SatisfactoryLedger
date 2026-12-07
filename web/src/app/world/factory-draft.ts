import {
  Injectable,
  Provider,
  Signal,
  computed,
  effect,
  inject,
  resource,
  signal,
} from '@angular/core';

import { Subject } from 'rxjs';

import { Api } from '../api/api';
import { defineFactory } from '../api/fn/world/define-factory';
import { editFactory } from '../api/fn/world/edit-factory';
import { previewFactory } from '../api/fn/world/preview-factory';
import { problemMessage } from '../shared/problem';

import { TracedFactory, blockedMachines, machineOwners } from './area/factory-outlines';
import { toggle } from './area/selection';

export interface DraftContext {
  snapshotId: Signal<string>;
  world: Signal<string | undefined>;
  factories: Signal<readonly TracedFactory[] | undefined>;
}

@Injectable()
export class FactoryDraft {
  private readonly api = inject(Api);
  private readonly context = signal<DraftContext | null>(null);

  private readonly _defining = signal(false);
  private readonly _editing = signal<string | null>(null);
  private readonly _chosen = signal<ReadonlySet<string>>(new Set());
  private readonly saving = signal(false);
  private readonly _saveError = signal<string | null>(null);
  private readonly saves = new Subject<string>();

  readonly defining = this._defining.asReadonly();
  readonly editing = this._editing.asReadonly();
  readonly chosen = this._chosen.asReadonly();
  readonly name = signal('');
  readonly saveError = this._saveError.asReadonly();
  readonly saved$ = this.saves.asObservable();
  readonly blocked = computed(() =>
    blockedMachines(machineOwners(this.context()?.factories() ?? []), this._editing()),
  );
  readonly canSave = computed(
    () => this._chosen().size > 0 && this.name().trim() !== '' && !this.saving(),
  );

  private readonly chosenOncePaused = signal<readonly string[]>([]);
  readonly preview = resource({
    params: () => {
      const snapshotId = this.context()?.snapshotId();
      return this._defining() && snapshotId && this.chosenOncePaused().length > 0
        ? { id: snapshotId, body: { machines: [...this.chosenOncePaused()] } }
        : undefined;
    },
    loader: ({ params }) => this.api.invoke(previewFactory, params),
  });

  constructor() {
    effect((onCleanup) => {
      const chosen = [...this._chosen()];
      const timer = setTimeout(() => this.chosenOncePaused.set(chosen), 300);
      onCleanup(() => clearTimeout(timer));
    });
  }

  within(context: DraftContext): void {
    this.context.set(context);
  }

  start(): void {
    this.reset(true, null, [], '');
  }

  edit(factoryId: string): void {
    const factory = this.context()
      ?.factories()
      ?.find((candidate) => candidate.factoryId === factoryId);
    if (!factory) return;
    this.reset(
      true,
      factoryId,
      factory.machines.map((machine) => machine.id),
      factory.name,
    );
  }

  choose(machineId: string): void {
    if (!this._defining() || this.blocked().has(machineId)) return;
    this._chosen.update((chosen) => toggle(chosen, machineId));
  }

  box(machineIds: readonly string[], mode: 'add' | 'remove'): void {
    if (!this._defining()) return;
    const blocked = this.blocked();
    const next = new Set(this._chosen());
    for (const id of machineIds.filter((id) => !blocked.has(id))) {
      if (mode === 'add') next.add(id);
      else next.delete(id);
    }
    this._chosen.set(next);
  }

  stop(): void {
    this.reset(false, null, [], '');
  }

  private reset(
    defining: boolean,
    editing: string | null,
    chosen: readonly string[],
    name: string,
  ): void {
    this._editing.set(editing);
    this._chosen.set(new Set(chosen));
    this.name.set(name);
    this.chosenOncePaused.set([]);
    this._saveError.set(null);
    this._defining.set(defining);
  }

  async save(): Promise<void> {
    const world = this.context()?.world();
    if (!world || !this.canSave()) return;
    this.saving.set(true);
    this._saveError.set(null);
    try {
      const name = this.name().trim();
      const machines = [...this._chosen()];
      const editing = this._editing();
      const factory = editing
        ? await this.api.invoke(editFactory, { id: editing, body: { name, machines } })
        : await this.api.invoke(defineFactory, { body: { world, name, machines } });
      this.stop();
      this.saves.next(factory.id);
    } catch (error) {
      this._saveError.set(problemMessage(error));
    } finally {
      this.saving.set(false);
    }
  }
}

export const ownDraftOrThePages: Provider = {
  provide: FactoryDraft,
  useFactory: () => inject(FactoryDraft, { skipSelf: true, optional: true }) ?? new FactoryDraft(),
};
