import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { TranslatePipe } from '../../core/translate.pipe';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, TranslatePipe],
  template: `
    <div class="login-page">
      <form class="login-card" [formGroup]="form" (ngSubmit)="submit()">
        <h1>ERP</h1>
        <p class="subtitle">{{ 'login.subtitle' | t }}</p>

        <label>
          {{ 'login.user' | t }}
          <input type="text" formControlName="username" autocomplete="username" />
        </label>

        <label>
          {{ 'login.password' | t }}
          <input type="password" formControlName="password" autocomplete="current-password" />
        </label>

        @if (error()) {
          <p class="error">{{ error() }}</p>
        }

        <button type="submit" [disabled]="form.invalid || loading()">
          {{ loading() ? ('login.loading' | t) : ('login.submit' | t) }}
        </button>
      </form>
    </div>
  `,
  styles: `
    .login-page {
      height: 100vh;
      display: flex;
      align-items: center;
      justify-content: center;
      background: linear-gradient(135deg, var(--sidebar-bg) 0%, var(--brand) 140%);
      padding: 1rem;
    }
    .login-card {
      background: #fff;
      padding: 2.5rem;
      border-radius: 1rem;
      width: 100%;
      max-width: 380px;
      display: flex;
      flex-direction: column;
      gap: 1rem;
      box-shadow: 0 20px 60px rgb(0 0 0 / 0.4);
    }
    .login-card h1 { margin: 0; text-align: center; color: var(--brand); font-size: 1.8rem; }
    .subtitle { margin: 0; text-align: center; color: #64748b; font-size: 0.9rem; }
    label { display: flex; flex-direction: column; gap: 0.35rem; font-size: 0.85rem; color: #334155; }
    input {
      padding: 0.6rem 0.75rem;
      border: 1px solid #e2e8f0;
      border-radius: 0.5rem;
      font-size: 1rem;
      transition: border-color 0.15s, box-shadow 0.15s;
    }
    input:focus {
      outline: none;
      border-color: var(--brand);
      box-shadow: 0 0 0 3px color-mix(in srgb, var(--brand) 15%, transparent);
    }
    button {
      padding: 0.75rem;
      background: var(--brand);
      color: #fff;
      border: none;
      border-radius: 0.5rem;
      font-size: 1rem;
      font-weight: 600;
      cursor: pointer;
      transition: background 0.15s;
    }
    button:hover:not(:disabled) { background: var(--brand-dark); }
    button:disabled { opacity: 0.5; cursor: default; }
    .error { color: #dc2626; font-size: 0.85rem; margin: 0; }
  `,
})
export class Login {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = this.fb.group({
    username: ['', Validators.required],
    password: ['', Validators.required],
  });
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.error.set(null);
    const { username, password } = this.form.getRawValue();
    this.auth.login(username!, password!).subscribe({
      next: () => this.router.navigate(['/dashboard']),
      error: () => {
        this.loading.set(false);
        this.error.set('Credenciales inválidas.');
      },
    });
  }
}
