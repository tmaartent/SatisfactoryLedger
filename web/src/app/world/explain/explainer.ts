import { inject, Injectable, signal } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';

import { CatalogNames } from '../../shared/catalog-names';
import { problemMessage } from '../../shared/problem';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { Assistant, ChatModel, Explanation, ExplanationRequest } from './assistant';

export interface HeldBackMachine {
  className: string;
  recipe?: string | null;
  limit: string;
}

export interface Question {
  finding: Omit<ExplanationRequest, 'model'>;
  machines: string;
}

@Injectable({ providedIn: 'root' })
export class Explainer {
  private readonly assistant = inject(Assistant);
  private readonly names = inject(CatalogNames);
  private readonly sidebar = inject(SidebarTabs);

  readonly question = signal<Question | null>(null);
  readonly models = signal<ChatModel[]>([]);
  readonly model = signal<string | null>(null);
  readonly asking = signal(false);
  readonly explanation = signal<Explanation | null>(null);
  readonly error = signal<string | null>(null);

  private questionsAsked = 0;
  private modelsLoaded: Promise<void> | null = null;

  constructor() {
    inject(Router).events.subscribe((event) => {
      if (!(event instanceof NavigationEnd)) return;
      const snapshot = /^\/snapshots\/([^/?#]+)/.exec(event.urlAfterRedirects)?.[1];
      if (snapshot && snapshot !== this.question()?.finding.snapshotId) this.close();
    });
  }

  explainable(machine: Pick<HeldBackMachine, 'limit'>): boolean {
    return machine.limit === 'starved' || machine.limit === 'outputBlocked';
  }

  explain(machine: HeldBackMachine, snapshotId: string): void {
    if (machine.limit !== 'starved' && machine.limit !== 'outputBlocked') return;
    const recipe = machine.recipe ? ` (${this.names.recipe(machine.recipe)})` : '';
    this.question.set({
      finding: {
        snapshotId,
        building: machine.className,
        recipe: machine.recipe ?? null,
        limit: machine.limit,
      },
      machines: `${this.names.building(machine.className)}${recipe}`,
    });
    this.sidebar.show('explanation');
    void this.start();
  }

  async ask(model: string | null = this.model()): Promise<void> {
    const question = this.question();
    if (!question) return;
    const asked = ++this.questionsAsked;
    this.model.set(model);
    this.asking.set(true);
    this.error.set(null);
    this.explanation.set(null);
    try {
      const explanation = await this.assistant.explain(
        model ? { ...question.finding, model } : question.finding,
      );
      if (asked === this.questionsAsked) this.explanation.set(explanation);
    } catch (error) {
      if (asked === this.questionsAsked) this.error.set(problemMessage(error));
    } finally {
      if (asked === this.questionsAsked) this.asking.set(false);
    }
  }

  close(): void {
    this.questionsAsked++;
    this.question.set(null);
    this.explanation.set(null);
    this.error.set(null);
    this.asking.set(false);
  }

  private async start(): Promise<void> {
    this.modelsLoaded ??= this.loadModels();
    await this.modelsLoaded;
    await this.ask();
  }

  private async loadModels(): Promise<void> {
    try {
      const models = await this.assistant.models();
      this.models.set(models);
      this.model.set(models[0]?.key ?? null);
    } catch {
      this.modelsLoaded = null;
    }
  }
}
