import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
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
interface Kpi {
  label: string;
  value: string;
  hint?: string;
  route?: string;
}
interface Invoice { id: string; total: number; status: string; }
interface Receivable { id: string; status: string; pendingAmount: number; dueDate: string; }
interface Payable { id: string; status: string; amount: number; paidAmount: number; dueDate: string; }
interface Opportunity { id: string; stage: string; estimatedValue: number; }
interface BankAccount { id: string; balance: number; }
interface Stock { id: string; quantity: number; unitCost: number; }
interface Notif { id: string; title: string; createdAtUtc: string; }

@Component({
  selector: 'app-dashboard',
  imports: [DecimalPipe, DatePipe, RouterLink, TranslatePipe],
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

      <h3 class="section-title">Gerencia</h3>
      <div class="cards kpis">
        @for (k of kpis(); track k.label) {
          <a class="card kpi" [routerLink]="k.route || '/'">
            <span class="label">{{ k.label }}</span>
            <span class="kvalue">{{ k.value }}</span>
            @if (k.hint) { <span class="hint">{{ k.hint }}</span> }
          </a>
        }
      </div>

      <div class="cols">
        <div>
          <h3 class="section-title">Últimas facturas</h3>
          <table>
            <thead><tr><th>Nro.</th><th>Cliente</th><th class="num">Total</th><th>Estado</th></tr></thead>
            <tbody>
              @for (i of recentInvoices(); track i.id) {
                <tr>
                  <td>{{ i.number }}</td>
                  <td>{{ i.customerName }}</td>
                  <td class="num">S/ {{ i.total | number: '1.2-2' }}</td>
                  <td><span class="badge">{{ i.status }}</span></td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <div>
          <h3 class="section-title">Últimas notificaciones</h3>
          <table>
            <thead><tr><th>Título</th><th>Fecha</th></tr></thead>
            <tbody>
              @for (n of recentNotifs(); track n.id) {
                <tr>
                  <td>{{ n.title }}</td>
                  <td>{{ n.createdAtUtc | date: 'dd/MM HH:mm' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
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
    .section-title { margin: 1.75rem 0 0.75rem; font-size: 1rem; color: #334155; }
    .kpi .kvalue { font-size: 1.6rem; font-weight: 700; }
    .kpi .hint { color: #64748b; font-size: 0.75rem; }
    .cols { display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 1.5rem; }
    .cols .section-title { margin-top: 0; }
  `,
})
export class Dashboard implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly tenant = inject(TenantService);
  protected readonly cards = signal<StatCard[]>([]);
  protected readonly kpis = signal<Kpi[]>([]);
  protected readonly recentInvoices = signal<(Invoice & { number: string; customerName: string })[]>([]);
  protected readonly recentNotifs = signal<Notif[]>([]);

  ngOnInit(): void {
    forkJoin({
      customers: this.http.get<{ length: number }[]>('/crm/api/customers').pipe(
        map((x) => x.length), catchError(() => of(0))),
      opportunities: this.http.get<Opportunity[]>('/crm/api/opportunities').pipe(
        catchError(() => of([] as Opportunity[]))),
      receivables: this.http.get<Receivable[]>('/finance/api/receivables').pipe(
        catchError(() => of([] as Receivable[]))),
      payables: this.http.get<Payable[]>('/finance/api/payables').pipe(
        catchError(() => of([] as Payable[]))),
      invoices: this.http.get<(Invoice & { number: string; customerName: string })[]>('/sales/api/invoices').pipe(
        catchError(() => of([] as (Invoice & { number: string; customerName: string })[]))),
      bankAccounts: this.http.get<BankAccount[]>('/treasury/api/bankaccounts').pipe(
        catchError(() => of([] as BankAccount[]))),
      stocks: this.http.get<Stock[]>('/logistics/api/stock').pipe(
        catchError(() => of([] as Stock[]))),
      employees: this.http.get<{ length: number }[]>('/hr/api/employees').pipe(
        map((x) => x.length), catchError(() => of(0))),
      entries: this.http.get<{ status: string }[]>('/accounting/api/journalentries?status=Draft').pipe(
        map((x) => x.length), catchError(() => of(0))),
      notifications: this.http.get<Notif[]>('/systems/api/notifications?unreadOnly=true').pipe(
        map((x) => x.length), catchError(() => of(0))),
      allNotifs: this.http.get<Notif[]>('/systems/api/notifications').pipe(
        catchError(() => of([] as Notif[]))),
    }).subscribe((r) => {
      const openOpps = r.opportunities.filter((o) => o.stage !== 'Won' && o.stage !== 'Lost');
      const now = Date.now();
      const salesTotal = r.invoices
        .filter((i) => i.status !== 'Void')
        .reduce((s, i) => s + i.total, 0);
      const cxcBalance = r.receivables
        .filter((x) => x.status !== 'Paid')
        .reduce((s, x) => s + x.pendingAmount, 0);
      const cxcOverdue = r.receivables
        .filter((x) => x.status !== 'Paid' && new Date(x.dueDate).getTime() < now)
        .reduce((s, x) => s + x.pendingAmount, 0);
      const cxpBalance = r.payables
        .filter((x) => x.status !== 'Paid')
        .reduce((s, x) => s + (x.amount - x.paidAmount), 0);
      const pipeline = openOpps.reduce((s, o) => s + o.estimatedValue, 0);
      const cash = r.bankAccounts.reduce((s, b) => s + b.balance, 0);
      const stockValue = r.stocks.reduce((s, x) => s + x.quantity * x.unitCost, 0);

      this.cards.set([
        { labelKey: 'dashboard.customers', value: r.customers, route: '/crm', color: 'var(--brand)' },
        { labelKey: 'dashboard.opportunities', value: openOpps.length, route: '/crm', color: '#8b5cf6' },
        { labelKey: 'dashboard.receivables', value: r.receivables.filter((x) => x.status !== 'Paid').length, route: '/finanzas', color: '#f59e0b' },
        { labelKey: 'dashboard.employees', value: r.employees, route: '/rrhh', color: '#059669' },
        { labelKey: 'dashboard.draftEntries', value: r.entries, route: '/contabilidad', color: '#0ea5e9' },
        { labelKey: 'dashboard.notifications', value: r.notifications, route: '/sistemas', color: '#ef4444' },
      ]);

      const fmt = (n: number) => `S/ ${n.toLocaleString('es-PE', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
      this.kpis.set([
        { label: 'Ventas totales', value: fmt(salesTotal), hint: `${r.invoices.length} comprobantes`, route: '/ventas' },
        { label: 'CxC pendiente', value: fmt(cxcBalance), hint: `vencidas: ${fmt(cxcOverdue)}`, route: '/finanzas' },
        { label: 'CxP pendiente', value: fmt(cxpBalance), route: '/finanzas' },
        { label: 'Caja y bancos', value: fmt(cash), hint: `${r.bankAccounts.length} cuentas`, route: '/tesoreria' },
        { label: 'Pipeline CRM', value: fmt(pipeline), hint: `${openOpps.length} oportunidades`, route: '/crm' },
        { label: 'Stock valorizado', value: fmt(stockValue), route: '/logistica' },
      ]);

      this.recentInvoices.set(
        [...r.invoices]
          .sort((a, b) => b.number.localeCompare(a.number))
          .slice(0, 6),
      );
      this.recentNotifs.set(
        [...r.allNotifs]
          .sort((a, b) => b.createdAtUtc.localeCompare(a.createdAtUtc))
          .slice(0, 6),
      );
    });
  }
}
