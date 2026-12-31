import * as L from 'leaflet';

import { Strength } from './layers-by-tab';

export const FadedOpacity = 0.15;

export function fadePanes(map: L.Map, panes: readonly string[], strength: Strength): void {
  for (const name of panes) {
    const pane = map.getPane(name);
    if (!pane) continue;
    pane.style.transition = 'opacity 0.2s';
    pane.classList.toggle('faded', strength === 'faded');
    pane.style.opacity = strength === 'faded' ? `${FadedOpacity}` : '';
  }
}
