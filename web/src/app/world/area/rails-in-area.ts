import { CurvePointDocument } from '../../api/models/curve-point-document';
import { MapRails } from '../../api/models/map-rails';
import { TrackCurvePoint } from '../../api/models/track-curve-point';
import { TrackPosition } from '../../api/models/track-position';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { Area, curveInArea, inArea, inCentimetres } from './area-model';

export function curveInCentimetres(curve: readonly TrackCurvePoint[]): CurvePointDocument[] {
  return curve.map((point) => ({
    location: inCentimetres(point.location),
    arriveTangent: inCentimetres(point.arriveTangent),
    leaveTangent: inCentimetres(point.leaveTangent),
  }));
}

export function trainsInArea(trains: readonly TrainResponse[], area: Area): TrainResponse[] {
  const inside = (risk: TrainRiskResponse) =>
    risk.position !== null && inArea(inCentimetres(risk.position), area);
  const concerned = new Set(
    trains
      .flatMap((train) => train.risks.filter(inside))
      .flatMap((risk) => [...risk.trains, ...risk.heldUp]),
  );
  return trains
    .filter((train) => concerned.has(train.id))
    .map((train) => {
      const risks = train.risks.filter(inside);
      return { ...train, risks, riskCount: risks.length };
    });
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
