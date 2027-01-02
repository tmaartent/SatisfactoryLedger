import { HttpErrorResponse } from '@angular/common/http';

export function problemMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const problem: {
      title?: string;
      detail?: string;
      errors?: Record<string, string[]>;
    } | null = error.error;
    const validation = problem?.errors ? Object.values(problem.errors).flat().join(' ') : '';
    return (
      problem?.detail ?? (validation || problem?.title) ?? `${error.status} ${error.statusText}`
    );
  }
  return error instanceof Error ? error.message : String(error);
}
