import { MapTrack } from '../../api/models/map-track';
import { TrackResponse } from '../../api/models/track-response';

const blockColours = [
  '#42a5f5',
  '#66bb6a',
  '#ffa726',
  '#ec407a',
  '#26c6da',
  '#ab47bc',
  '#ffee58',
  '#8d6e63',
];

export const trackKeyColours = {
  block: blockColours[0],
  neutral: '#9e9e9e',
  unused: '#555b60',
};

export type Blocks =
  | { state: 'pending' }
  | { state: 'ready'; tracks: TrackResponse[] }
  | { state: 'failed'; reason: string };

export interface TrackLook {
  colour: string;
  block: number | null;
  pathBlock: boolean;
}

export interface TrackNetwork {
  offLargest: boolean;
  text: string;
}

export interface TrackLooks {
  readonly legend: string | null;
  of(track: string): TrackLook;
  network(track: string): TrackNetwork;
}

const LargestRailNetwork = 0;

const neutral: TrackLook = { colour: trackKeyColours.neutral, block: null, pathBlock: false };

export function trackLooks(tracks: readonly MapTrack[], blocks: Blocks): TrackLooks {
  const blockOf = new Map(
    blocks.state === 'ready' ? blocks.tracks.map((track) => [track.id, track]) : [],
  );
  const looks = new Map(
    tracks.map((track): [string, TrackLook] => {
      const inBlock = blockOf.get(track.id);
      const block = inBlock?.block ?? null;
      const pathBlock = inBlock?.pathBlock ?? false;
      if (track.unused) return [track.id, { colour: trackKeyColours.unused, block, pathBlock }];
      if (!inBlock) return [track.id, neutral];
      return [
        track.id,
        {
          colour: blockColours[inBlock.blockColour % blockColours.length],
          block,
          pathBlock,
        },
      ];
    }),
  );
  const networks = Math.max(0, ...tracks.map((track) => track.railNetwork + 1));
  const byId = new Map(tracks.map((track) => [track.id, track]));
  return {
    legend:
      blocks.state === 'pending'
        ? 'Blocks: being worked out'
        : blocks.state === 'failed'
          ? `Blocks: not worked out, ${blocks.reason}`
          : null,
    of: (track) => looks.get(track) ?? neutral,
    network: (id) => {
      const track = byId.get(id);
      return {
        offLargest: track !== undefined && track.railNetwork !== LargestRailNetwork,
        text: track
          ? `Rail network ${track.railNetwork + 1} of ${networks}` +
            (track.unused ? ', unused: no train stops on it' : '')
          : '',
      };
    },
  };
}
