import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme.service';

describe('ThemeService', () => {
  let systemDark: boolean;
  let listeners: ((event: { matches: boolean }) => void)[];

  beforeEach(() => {
    localStorage.clear();
    delete document.documentElement.dataset['theme'];
    systemDark = false;
    listeners = [];
    // jsdom has no matchMedia: give the service a fake operating-system preference.
    Object.defineProperty(window, 'matchMedia', {
      configurable: true,
      writable: true,
      value: (query: string) =>
        ({
          matches: systemDark,
          media: query,
          addEventListener: (_: string, listener: (event: { matches: boolean }) => void) => listeners.push(listener),
        }) as unknown as MediaQueryList,
    });
  });

  afterEach(() => {
    Reflect.deleteProperty(window, 'matchMedia');
  });

  const create = () => TestBed.inject(ThemeService);
  const applied = () => document.documentElement.dataset['theme'];

  it('is dark by default and applies it at once', () => {
    const service = create();
    expect(service.theme()).toBe('dark');
    expect(applied()).toBe('dark');
  });

  it('remembers the choice', () => {
    create().set('light');
    TestBed.tick();
    expect(applied()).toBe('light');
    expect(localStorage.getItem('sr.theme')).toBe('light');
  });

  it('starts from the stored choice', () => {
    localStorage.setItem('sr.theme', 'light');
    expect(create().theme()).toBe('light');
  });

  it('ignores a stored value it does not know', () => {
    localStorage.setItem('sr.theme', 'purple');
    expect(create().preference()).toBe('dark');
  });

  it('«حسب الجهاز» follows the operating system, live', () => {
    const service = create();
    service.set('system');
    expect(service.theme()).toBe('light');
    listeners.forEach((listener) => listener({ matches: true }));
    TestBed.tick();
    expect(service.theme()).toBe('dark');
    expect(applied()).toBe('dark');
  });
});
