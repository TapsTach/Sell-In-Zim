import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { SessionResponse } from '../../core/auth/auth-api';
import { SignIn } from './sign-in';

const session: SessionResponse = {
  accessToken: 'access-1',
  accessTokenExpiresAtUtc: '2026-06-13T12:00:00Z',
  refreshToken: 'refresh-1',
  userId: 7,
  email: 'owner@shop.example',
  username: 'owner',
  role: 'Owner',
};

describe('SignIn', () => {
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [SignIn],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  function fill(fixture: ComponentFixture<SignIn>, email: string, password: string) {
    const host = fixture.nativeElement as HTMLElement;
    const emailInput = host.querySelector<HTMLInputElement>('#email')!;
    const passwordInput = host.querySelector<HTMLInputElement>('#password')!;
    emailInput.value = email;
    emailInput.dispatchEvent(new Event('input'));
    passwordInput.value = password;
    passwordInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function submit(fixture: ComponentFixture<SignIn>) {
    (fixture.nativeElement as HTMLElement)
      .querySelector('form')!
      .dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  }

  /** Lets the async submit continuation settle after the HTTP response is flushed. */
  function settle() {
    return new Promise((resolve) => setTimeout(resolve));
  }

  it('shows inline validation and sends no request when fields are empty', async () => {
    const fixture = TestBed.createComponent(SignIn);
    fixture.detectChanges();

    submit(fixture);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Email is required');
    expect(text).toContain('Password is required');
    httpMock.expectNone('/api/auth/sign-in');
  });

  it('signs in and routes an Owner to /dashboard', async () => {
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(SignIn);
    fixture.detectChanges();

    fill(fixture, 'owner@shop.example', 'correct-password');
    submit(fixture);

    httpMock.expectOne('/api/auth/sign-in').flush(session);
    await fixture.whenStable();
    await settle();

    expect(navigateSpy).toHaveBeenCalledWith('/dashboard');
  });

  it('honors returnUrl over the role landing page', async () => {
    await router.navigate([], { queryParams: { returnUrl: '/users' } });
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    const fixture = TestBed.createComponent(SignIn);
    fixture.detectChanges();

    fill(fixture, 'owner@shop.example', 'correct-password');
    submit(fixture);

    httpMock.expectOne('/api/auth/sign-in').flush(session);
    await fixture.whenStable();
    await settle();

    expect(navigateSpy).toHaveBeenCalledWith('/users');
  });

  it('shows a generic failure message on rejected credentials', async () => {
    const fixture = TestBed.createComponent(SignIn);
    fixture.detectChanges();

    fill(fixture, 'owner@shop.example', 'wrong-password');
    submit(fixture);

    httpMock
      .expectOne('/api/auth/sign-in')
      .flush(null, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();
    await settle();
    fixture.detectChanges();

    const alert = (fixture.nativeElement as HTMLElement).querySelector('[role="alert"]');
    expect(alert?.textContent).toContain('Sign-in failed');
    expect(alert?.textContent).not.toContain('exist');
  });

  it('disables the button while the request is in flight', async () => {
    const fixture = TestBed.createComponent(SignIn);
    fixture.detectChanges();

    fill(fixture, 'owner@shop.example', 'pw-123456');
    submit(fixture);
    fixture.detectChanges();

    const button = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      'button[type="submit"]',
    )!;
    expect(button.disabled).toBe(true);
    expect(button.textContent).toContain('Signing in');

    httpMock.expectOne('/api/auth/sign-in').flush(session);
    await fixture.whenStable();
  });
});
