import { CurvePointDocument } from '../../api/models/curve-point-document';
import { MapRails } from '../../api/models/map-rails';
import { TrackCurvePoint } from '../../api/models/track-curve-point';
import { TrackPosition } from '../../api/models/track-position';
import { Area, curveInArea, inArea, inCentimetres } from './area-model';

export function curveInCentimetres(curve: readonly TrackCurvePoint[]): CurvePointDocument[] {
  return curve.map((point) => ({
    location: inCentimetres(point.location),
    arriveTangent: inCentimetres(point.arriveTangent),
    leaveTangent: inCentimetres(point.leaveTangent),
  }));
}

export function railsInArea(rails: MapRails, area: Area): MapRails {
  const inside = (position: TrackPosition) => inArea(inCentimetres(position), area);
  return {
    tracks: rails.tracks.filter((track) => curveInArea(curveInCentimetres(track.curve), area)),
    signals: rails.signals.filter((signal) => inside(signal.at)),
    bufferStops: rails.bufferStops.filter((stop) => inside(stop.at)),
    stations: rails.stations.filter((station) => inside(station.from) || inside(station.to)),
  };
}
