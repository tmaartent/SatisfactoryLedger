import { MachineLimit } from '../api/models/machine-limit';

export type ShownStatus =
  { of: 'machines' | 'generators'; limit: MachineLimit } | { of: 'bottlenecks' };
