import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';

import { SeeIn3dLink } from '../area/see-in-3d';
import { RiskDetails, ShownRisk } from './risk-details';

@Component({
  selector: 'app-chosen-risk',
  imports: [MatButtonModule, RouterLink, RiskDetails],
  template: `
    <section [attr.aria-label]="'Chosen ' + kind()">
      <app-risk-details [details]="details()" />
      @if (seeIn3d(); as link) {
        <a mat-stroked-button [routerLink]="link.route" [queryParams]="link.query">See in 3D</a>
      }
      <button mat-button type="button" (click)="cleared.emit()">Clear</button>
    </section>
  `,
  styles: `
    :host {
      display: block;
      margin-bottom: 8px;
      padding-bottom: 8px;
      border-bottom: 1px solid rgb(128 128 128 / 25%);
    }

    a {
      margin: 6px 8px 0 0;
    }
  `,
})
export class ChosenRisk {
  readonly kind = input.required<string>();
  readonly details = input.required<ShownRisk>();
  readonly seeIn3d = input<SeeIn3dLink | null>(null);
  readonly cleared = output();
}
