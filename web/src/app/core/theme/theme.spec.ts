import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme';

describe('ThemeService', () => {
  afterEach(() => {
    localStorage.clear();
    document.documentElement.style.colorScheme = '';
  });

  it('follows the device by default', () => {
    const theme = TestBed.inject(ThemeService);

    expect(theme.mode()).toBe('system');
    expect(document.documentElement.style.colorScheme).toBe('light dark');
  });

  it('switches to dark and remembers it', () => {
    TestBed.inject(ThemeService).use('dark');

    expect(document.documentElement.style.colorScheme).toBe('dark');
    expect(localStorage.getItem('quites.theme')).toBe('dark');
  });

  it('starts with the remembered choice', () => {
    localStorage.setItem('quites.theme', 'light');

    expect(TestBed.inject(ThemeService).mode()).toBe('light');
    expect(document.documentElement.style.colorScheme).toBe('light');
  });
});
