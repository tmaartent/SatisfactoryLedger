import { Purity } from '../../api/models/purity';
import { ResourceNodeResponse } from '../../api/models/resource-node-response';

export const Purities: readonly Purity[] = ['impure', 'normal', 'pure'];

export interface NodeKind {
  resource: string;
  counts: Record<Purity, number>;
}

export function nodeKey(resource: string, purity: Purity): string {
  return `${resource}:${purity}`;
}

export function nodeKinds(
  nodes: readonly ResourceNodeResponse[],
  name: (resource: string) => string,
): NodeKind[] {
  const kinds = new Map<string, NodeKind>();
  for (const node of nodes) {
    const kind = kinds.get(node.resource) ?? {
      resource: node.resource,
      counts: { impure: 0, normal: 0, pure: 0 },
    };
    kind.counts[node.purity] += 1;
    kinds.set(node.resource, kind);
  }
  return [...kinds.values()].sort((a, b) => name(a.resource).localeCompare(name(b.resource)));
}

export function shownNodes(
  nodes: readonly ResourceNodeResponse[],
  hidden: ReadonlySet<string>,
): ResourceNodeResponse[] {
  return nodes.filter((node) => !hidden.has(nodeKey(node.resource, node.purity)));
}
