import { Component, input } from '@angular/core';

@Component({
  selector: 'app-tab-icon',
  template: `
    @if (name() === 'rail_track') {
      <svg viewBox="0 0 24 24" fill="currentColor">
        <path
          d="M7 2h2v20H7zM15 2h2v20h-2zM4 3.5h16v2H4zM4 8.5h16v2H4zM4 13.5h16v2H4zM4 18.5h16v2H4z"
        />
      </svg>
    } @else {
      {{ name() }}
    }
  `,
  styles: `
    :host {
      display: contents;
    }
  `,
})
export class TabIcon {
  readonly name = input.required<string>();
}
