import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [App], providers: [provideRouter([])] }).compileComponents();
  });

  it('shows navigation and the synthetic-data disclaimer', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('nav')?.textContent).toContain('Patients');
    expect(el.querySelector('nav')?.textContent).toContain('Devices');
    expect(el.querySelector('.disclaimer')?.textContent).toContain('synthetic data');
  });
});
