import { DatePipe, formatDate } from '@angular/common';
import { Component, LOCALE_ID, computed, inject, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';

import { ArrangementSummary } from '../../api/models/arrangement-summary';
import { runStatus, runSummary } from './run-settings';

@Component({
  selector: 'app-run-picker',
  imports: [DatePipe, MatButtonModule, MatIconModule, MatMenuModule],
  templateUrl: './run-picker.html',
  styleUrl: './run-picker.scss',
})
export class RunPicker {
  readonly runs = input.required<readonly ArrangementSummary[]>();
  readonly selected = input.required<string | null>();

  readonly picked = output<string>();
  readonly deleted = output<ArrangementSummary>();

  protected readonly shown = computed(
    () => this.runs().find((run) => run.id === this.selected()) ?? null,
  );

  private readonly locale = inject(LOCALE_ID);

  protected readonly label = computed(() => {
    const run = this.shown();
    if (run)
      return `${formatDate(run.requestedAt, 'd MMM, HH:mm', this.locale)} · ${runStatus(run)}`;
    const count = this.runs().length;
    return count > 0 ? `${count} earlier ${count === 1 ? 'run' : 'runs'}` : 'No runs yet';
  });

  protected readonly summary = runSummary;
}
