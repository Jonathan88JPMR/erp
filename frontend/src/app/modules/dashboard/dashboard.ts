import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { TenantService } from '../../core/tenant.service';
import { TranslatePipe } from '../../core/translate.pipe';

interface StatCard {
  labelKey: string;
  value: number;
  route: string;
  color: string;
}

@Component({
  selector: 'app-dashboard',
  imports: [DecimalPipe, RouterLink, TranslatePipe],
  template: `
    <section class="module-page">
      <h2>{{ 'dashboard.title' | t }}</h2>
      <p class="subtitle">{{ tenant.currentCompany()?.name }} — {{ tenant.currentCompany()?.sector }}</p>

      <div class="cards">
        @for (c of cards(); track c.labelKey) {
          <a class="card" [routerLink]="c.route" [style.border-top-color]="c.color">
            <span class="value">{{ c.value | number }}</span>
            <span class="label">{{ c.labelKey | t }}</span>
          </a>
        }
      </div>
    </section>
  `,
  styles: `
    .subtitle { color: #64748b; margin-top: -0.5rem; }
    .cards { display: grid; grid-template-columns: repeat(auto-fill, minmax(200px, 1fr)); gap: 1rem; }
    .card {
      background: #fff; border-radius: 0.5rem; padding: 1.25rem;
      border-top: 4px solid var(--brand); text-decoration: none; color: inherit;
      box-shadow: 0 1px 3px rgb(0 0 0 / 0.08); display: flex; flex-direction: column; gap: 0.4rem;
    }
    .card:hover { box-shadow: 0 4px 12px rgb(0 0 0 / 0.12); }
    .value { font-size: 2rem; font-weight: 700; }
    .label { color: #64748b; font-size: 0.85rem; }
  `,
})
export class Dashboard implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly tenant = inject(TenantService);
  protected readonly cards = signal<StatCard[]>([]);

  ngOnInit(): void {
    forkJoin({
      customers: this.http.get<{ length: number }[]>('/crm/api/customers').pipe(
        map((x) => x.length), catchError(() => of(0))),
      opportunities: this.http.get<{ stage: string }[]>('/crm/api/opportunities').pipe(
        map((x) => x.filter((o) => o.stage !== 'Won' && o.stage !== 'Lost').length),
        catchError(() => of(0))),
      receivables: this.http.get<{ status: string }[]>('/finance/api/receivables').pipe(
        map((x) => x.filter((r) => r.status !== 'Paid').length),
        catchError(() => of(0))),
      employees: this.http.get<{ length: number }[]>('/hr/api/employees').pipe(
        map((x) => x.length), catchError(() => of(0))),
      entries: this.http.get<{ status: string }[]>('/accounting/api/journalentries?status=Draft').pipe(
        map((x) => x.length), catchError(() => of(0))),
      notifications: this.http.get<{ isRead: boolean }[]>('/systems/api/notifications?unreadOnly=true').pipe(
        map((x) => x.length), catchError(() => of(0))),
    }).subscribe((r) =>
      this.cards.set([
        { labelKey: 'dashboard.customers', value: r.customers, route: '/crm', color: 'var(--brand)' },
        { labelKey: 'dashboard.opportunities', value: r.opportunities, route: '/crm', color: '#8b5cf6' },
        { labelKey: 'dashboard.receivables', value: r.receivables, route: '/finanzas', color: '#f59e0b' },
        { labelKey: 'dashboard.employees', value: r.employees, route: '/rrhh', color: '#059669' },
        { labelKey: 'dashboard.draftEntries', value: r.entries, route: '/contabilidad', color: '#0ea5e9' },
        { labelKey: 'dashboard.notifications', value: r.notifications, route: '/sistemas', color: '#ef4444' },
      ]),
    );
  }
}
