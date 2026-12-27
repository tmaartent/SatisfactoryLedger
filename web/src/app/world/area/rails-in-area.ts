import { CurvePointDocument } from '../../api/models/curve-point-document';
import { MapRails } from '../../api/models/map-rails';
import { TrackCurvePoint } from '../../api/models/track-curve-point';
import { TrackPosition } from '../../api/models/track-position';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { Train } from '../rails/rails';
import { Area, curveInArea, inArea, inCentimetres } from './area-model';

export function curveInCentimetres(curve: readonly TrackCurvePoint[]): CurvePointDocument[] {
  return curve.map((point) => ({
    location: inCentimetres(point.location),
    arriveTangent: inCentimetres(point.arriveTangent),
    leaveTangent: inCentimetres(point.leaveTangent),
  }));
}

export function trainsInArea(trains: readonly Train[], area: Area): Train[] {
  const inside = (risk: TrainRiskResponse) =>
    risk.position !== null && inArea(inCentimetres(risk.position), area);
  return trains
    .map((train) => ({ ...train, risks: train.risks.filter(inside) }))
    .filter((train) => train.risks.length > 0);
}

export function railsInArea(rails: MapRails, area: Area): MapRails {
  const inside = (position: TrackPosition) => inArea(inCentimetres(position), area);
  return {
    tracks: rails.tracks.filter((track) => curveInArea(curveInCentimetres(track.curve), area)),
    signals: rails.signals.filter((signal) => inside(signal.at)),
    bufferStops: rails.bufferStops.filter((stop) => inside(stop.at)),
    stations: rails.stations.filter((station) =>
      [station, ...station.platforms].some((piece) => inside(piece.from) || inside(piece.to)),
    ),
  };
}
