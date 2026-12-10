import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/** At most `digits` decimal places: 2 for most currencies, 0 for those without cents. */
export function maxDecimals(digits: number): ValidatorFn {
  const factor = 10 ** digits;
  return (control: AbstractControl<number | null>): ValidationErrors | null => {
    const value = control.value;
    return value === null || Math.round(value * factor) / factor === value
      ? null
      : { decimals: true };
  };
}
