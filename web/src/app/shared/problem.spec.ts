import { HttpErrorResponse } from '@angular/common/http';

import { problemMessage } from './problem';

describe('problemMessage', () => {
  it('tells the reason the API gave', () => {
    const error = new HttpErrorResponse({
      status: 500,
      error: { title: 'Analysis failed', detail: 'The service ran out of patience' },
    });

    expect(problemMessage(error)).toBe('The service ran out of patience');
  });
});
