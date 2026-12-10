import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Notifier } from './notifier';

describe('Notifier', () => {
  it('shows successes in green, closing by themselves, and failures in red until dismissed', () => {
    const open = vi.fn();
    TestBed.configureTestingModule({ providers: [{ provide: MatSnackBar, useValue: { open } }] });
    const notifier = TestBed.inject(Notifier);

    notifier.success('Saved.');
    notifier.error('It failed.');

    expect(open).toHaveBeenNthCalledWith(1, 'Saved.', undefined, {
      duration: 3000,
      panelClass: 'snack-success',
    });
    expect(open).toHaveBeenNthCalledWith(2, 'It failed.', 'Dismiss', { panelClass: 'snack-error' });
  });
});
