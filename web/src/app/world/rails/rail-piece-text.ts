import { BufferStopResponse } from '../../api/models/buffer-stop-response';
import { MapTrack } from '../../api/models/map-track';
import { PlatformResponse } from '../../api/models/platform-response';
import { SignalResponse } from '../../api/models/signal-response';
import { StationResponse } from '../../api/models/station-response';
import { SwitchResponse } from '../../api/models/switch-response';
import { TrackLooks } from './track-looks';

export interface RailPieceText {
  title: string;
  status: string | null;
  lines: string[];
}

export type RailPiece =
  | { kind: 'track'; track: MapTrack }
  | { kind: 'bufferStop'; stop: BufferStopResponse }
  | { kind: 'signal'; signal: SignalResponse }
  | { kind: 'station'; station: StationResponse }
  | { kind: 'platform'; station: StationResponse; platform: PlatformResponse }
  | { kind: 'switch'; junction: SwitchResponse };

export interface RailPieceFacts {
  tracks: readonly MapTrack[];
  looks: TrackLooks;
  signalErrors: ReadonlyMap<string, readonly string[]>;
}

const signalNames = { block: 'Block signal', path: 'Path signal' };

const platformNames = {
  freight: 'Freight platform',
  fluid: 'Fluid platform',
  empty: 'Empty platform',
};

export function railPieceText(piece: RailPiece, facts: RailPieceFacts): RailPieceText {
  switch (piece.kind) {
    case 'track':
      return described('Track', [
        `${metres(piece.track)} m long`,
        ...blockAndNetwork(piece.track, facts.looks),
      ]);
    case 'bufferStop': {
      const track = facts.tracks.find((track) => track.id === piece.stop.track);
      return described(
        'Buffer stop',
        track
          ? [`Closes the end of a ${metres(track)} m track`, ...blockAndNetwork(track, facts.looks)]
          : ['Closes a track end'],
      );
    }
    case 'signal': {
      const [status = null, ...errors] = (facts.signalErrors.get(piece.signal.id) ?? []).map(
        (error) => `${error}: see Rail design`,
      );
      return described(
        signalNames[piece.signal.kind],
        [...errors, ...(piece.signal.twoWay ? ['One of a two-way pair'] : [])],
        status,
      );
    }
    case 'station':
      return described('Train station', [piece.station.name, platformRow(piece.station)]);
    case 'platform': {
      const { station, platform } = piece;
      const at = station.platforms.indexOf(platform) + 1;
      return described(
        `${platformNames[platform.kind]} ${at} of ${station.platforms.length} of ${station.name}`,
        [
          ...(platform.turnedRound
            ? ['Built turned round, facing the other way to its station']
            : []),
          platformRow(station),
        ],
      );
    }
    case 'switch':
      return described('Switch', [`Leads to ${piece.junction.tracks} tracks`]);
  }
}

function platformRow(station: StationResponse): string {
  const kinds = station.platforms.map((platform) => platform.kind).join(', ');
  return kinds ? `Platforms in their row: ${kinds}` : 'No platforms';
}

function described(title: string, lines: string[], status: string | null = null): RailPieceText {
  return { title, status, lines };
}

function metres(track: MapTrack): number {
  return Math.round(track.lengthMetres);
}

function blockAndNetwork(track: MapTrack, looks: TrackLooks): string[] {
  const look = looks.of(track.id);
  return [
    look.block === null
      ? (looks.legend ?? 'In no block')
      : `${look.pathBlock ? 'Path block' : 'Block'} ${look.block + 1}`,
    looks.network(track.id).text,
  ];
}
