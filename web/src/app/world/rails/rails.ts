import { RailsResponse } from '../../api/models/rails-response';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';

export interface Train extends Omit<TrainResponse, 'riskIndexes'> {
  risks: TrainRiskResponse[];
}

export interface Rails extends Omit<RailsResponse, 'trains' | 'trainRisks'> {
  trains: Train[];
}

export function railsOf({ trains, trainRisks, ...rails }: RailsResponse): Rails {
  return {
    ...rails,
    trains: trains.map(({ riskIndexes, ...train }) => ({
      ...train,
      risks: riskIndexes.map((index) => trainRisks[index]),
    })),
  };
}
