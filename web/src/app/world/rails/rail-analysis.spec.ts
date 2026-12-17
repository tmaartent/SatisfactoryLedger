import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { trainChoice } from './rail-analysis';

describe('trainChoice: the chosen train and its picked risk', () => {
  const risk: TrainRiskResponse = {
    kind: 'waitCycle',
    site: 'blocks',
    sitsAt: 'block-1',
    trains: ['shuttle'],
    tracks: [],
    position: null,
    numbers: [],
    heldUp: [],
    from: null,
    to: null,
    standing: null,
  };

  it('keeps a picked risk while the same train stays chosen', () => {
    const choice = trainChoice();
    choice.chosenTrain.set('shuttle');
    choice.pickedTrainRisk.set(risk);

    expect(choice.pickedTrainRisk()).toBe(risk);
  });

  it('lets go of the picked risk when another train is chosen', () => {
    const choice = trainChoice();
    choice.chosenTrain.set('shuttle');
    choice.pickedTrainRisk.set(risk);

    choice.chosenTrain.set('ore-run');

    expect(choice.pickedTrainRisk()).toBeNull();
  });
});
