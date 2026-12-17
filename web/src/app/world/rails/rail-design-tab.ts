import { Component, computed, input, model } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';

import { RailDesignRiskKind } from '../../api/models/rail-design-risk-kind';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { numberText } from '../risk-number';
import { SeeIn3dLink } from '../area/see-in-3d';
import { railDesignListing, railDesignPlace } from './rail-design-listing';
import { trainName } from './train-name';

export const railDesignColours: Record<RailDesignRiskKind, string> = {
  noExitSignal: '#b71c1c',
  signalLoopsIntoItself: '#d81b60',
  mixedEntrySignals: '#8e24aa',
  stationInAPathBlock: '#5e35b1',
  signalOnNoTrack: '#6d4c41',
  deadEnd: '#e53935',
  trackEndsNotJoined: '#fb8c00',
  stationReachedOnlyBackwards: '#c0ca33',
  twoWayTrackSignalledOneWay: '#1e88e5',
  junctionGuardedByBlockSignals: '#00897b',
  deadEndStation: '#3949ab',
  twoWayTrackSplitIntoBlocks: '#f4511e',
  ringOfBlocks: '#00acc1',
  pathSignalWhereABlockSignalWouldDo: '#757575',
};

@Component({
  selector: 'app-rail-design-tab',
  imports: [MatButtonModule, RouterLink],
  templateUrl: './rail-design-tab.html',
  styleUrl: './rail-design-tab.scss',
})
export class RailDesignTab {
  readonly report = input.required<RailDesignRisksResponse>();
  readonly picked = model<RailDesignRiskResponse | null>(null);
  readonly seeIn3d = input<SeeIn3dLink | null>(null);

  readonly showUnused = model(false);

  protected readonly listing = computed(() => railDesignListing(this.report(), this.showUnused()));

  protected colourOf(kind: RailDesignRiskKind): string {
    return railDesignColours[kind];
  }

  protected readonly numberText = numberText;

  protected place(risk: RailDesignRiskResponse): string {
    return railDesignPlace(risk);
  }

  protected trainNames(risk: RailDesignRiskResponse): string {
    return risk.trains.map(trainName).join(', ');
  }
}
