import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';

import { Api } from '../api/api';
import { deleteFactory } from '../api/fn/world/delete-factory';
import { FactoryDeletion } from './factory-deletion';

describe('deleting a factory, its machines belonging to no factory again (BR-W5)', () => {
  function deletion(confirmed: boolean) {
    const api = { invoke: vi.fn(() => Promise.resolve(undefined)) };
    const dialog = { open: vi.fn(() => ({ afterClosed: () => of(confirmed) })) };
    TestBed.configureTestingModule({
      providers: [
        { provide: Api, useValue: api },
        { provide: MatDialog, useValue: dialog },
      ],
    });
    return { factoryDeletion: TestBed.inject(FactoryDeletion), api, dialog };
  }

  const rubber = { factoryId: 'f-1', name: 'Rubber' };

  it('tells the player its machines stay and belong to no factory again, then deletes it', async () => {
    const { factoryDeletion, api, dialog } = deletion(true);

    const deleted = await factoryDeletion.confirmAndDelete(rubber);

    expect(dialog.open).toHaveBeenCalledWith(expect.anything(), {
      data: expect.objectContaining({
        title: 'Delete the factory Rubber?',
        message: expect.stringContaining('Its machines stay, and belong to no factory again.'),
      }),
    });
    expect(api.invoke).toHaveBeenCalledWith(deleteFactory, { id: 'f-1' });
    expect(deleted).toBe(true);
  });

  it('keeps the factory when the player cancels', async () => {
    const { factoryDeletion, api } = deletion(false);

    const deleted = await factoryDeletion.confirmAndDelete(rubber);

    expect(api.invoke).not.toHaveBeenCalled();
    expect(deleted).toBe(false);
  });
});
