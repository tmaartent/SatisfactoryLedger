import { RailDesignRiskKind } from '../../api/models/rail-design-risk-kind';
import { RailDesignRiskOrder } from '../../api/models/rail-design-risk-order';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailRiskSite } from '../../api/models/rail-risk-site';
import { DesignRiskFamily } from '../risks/design-listing';
import { place } from '../risks/place';
import { trainName } from './train-name';

export const onNoTrack = 'on no track the save still holds';

const siteTitles: Record<RailRiskSite, string> = {
  trackEnd: 'Track end',
  signal: 'Signal',
  block: 'Block',
  stretch: 'Stretch',
  station: 'Train station',
};

const colours: Record<RailDesignRiskKind, string> = {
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

export const railDesign: DesignRiskFamily<RailDesignRiskResponse, RailDesignRiskOrder> = {
  orderTitles: {
    stopsTrains: 'Stops trains',
    canLockOrCollide: 'Can lock or collide',
    minor: 'Minor',
  },
  colourOf: (kind) => colours[kind],
  named: 'rail design risks',
  noneText: 'No rail design risks stand here.',
  unusedWord: 'unused',
  unusedText: (count) => `Show ${count} more on unused rail networks (no train stops on them)`,
  placeOf: (risk) => place(siteTitles[risk.site], risk.position, onNoTrack),
  concernsOf: (risk) =>
    risk.trains.length > 0 ? `trains: ${risk.trains.map(trainName).join(', ')}` : null,
};
