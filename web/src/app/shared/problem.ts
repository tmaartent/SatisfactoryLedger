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

export async function delay(milliseconds: number, abortSignal: AbortSignal): Promise<void> {
  abortSignal.throwIfAborted();
  return new Promise((resolve, reject) => {
    const timer = setTimeout(resolve, milliseconds);
    abortSignal.addEventListener('abort', () => {
      clearTimeout(timer);
      reject(abortSignal.reason);
    });
  });
}

export async function whenAnalysed<T>(
  call: () => Promise<{ status: number; body: T }>,
  abortSignal: AbortSignal,
): Promise<T> {
  for (;;) {
    const response = await call();
    if (response.status !== 202) return response.body;
    await delay(2000, abortSignal);
  }
}
