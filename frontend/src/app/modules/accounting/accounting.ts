import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Pager, Pagers } from '../../shared/pager';

interface JournalLine {
  accountCode: string;
  accountName: string;
  debit: number;
  credit: number;
}
interface JournalEntry {
  id: string;
  number: string;
  description: string;
  status: string;
  createdAtUtc: string;
  lines: JournalLine[];
}
interface FixedAsset {
  id: string;
  code: string;
  name: string;
  category: string;
  cost: number;
  bookValue: number;
  monthlyDepreciation: number;
  status: string;
}
interface AccountingPeriod {
  id: string;
  period: string;
  status: string;
  closedAtUtc?: string;
  closedBy?: string;
}
interface Account {
  id: string;
  code: string;
  name: string;
  type: string;
  parentId?: string;
  isPostable: boolean;
}
interface CostCenter {
  id: string;
  code: string;
  name: string;
  parentId?: string;
  isActive: boolean;
}
interface TrialBalanceRow {
  accountCode: string;
  accountName: string;
  debit: number;
  credit: number;
  balance: number;
}
interface TrialBalance {
  rows: TrialBalanceRow[];
  totalDebit: number;
  totalCredit: number;
}
interface LedgerLine {
  number: string;
  entryDate: string;
  description: string;
  debit: number;
  credit: number;
}

@Component({
  selector: 'app-accounting',
  imports: [FormsModule, DecimalPipe, DatePipe, Pager],
  template: `
    <section class="module-page">
      <h2>Contabilidad</h2>

      <div class="tabs">
        @for (t of tabs; track t) {
          <button [class.active]="tab() === t" (click)="tab.set(t)">{{ t }}</button>
        }
      </div>

      @if (tab() === 'Asientos') {
        <table>
          <thead><tr><th>Número</th><th>Descripción</th><th>Estado</th><th>Fecha</th><th>Debe</th><th>Haber</th><th></th></tr></thead>
          <tbody>
            @for (e of pg.slice('entries', entries()); track e.id) {
              <tr>
                <td>{{ e.number }}</td>
                <td>{{ e.description }}</td>
                <td>{{ e.status }}</td>
                <td>{{ e.createdAtUtc | date: 'dd/MM/yyyy' }}</td>
                <td>{{ sumDebit(e) | number: '1.2-2' }}</td>
                <td>{{ sumCredit(e) | number: '1.2-2' }}</td>
                <td>
                  @if (e.status === 'Draft') {
                    <button (click)="post(e)">Contabilizar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="entries" [total]="entries().length" />
      }

      @if (tab() === 'Activos Fijos') {
        <form class="inline-form" (ngSubmit)="createAsset()">
          <input [(ngModel)]="newAsset.code" name="code" placeholder="Código" required />
          <input [(ngModel)]="newAsset.name" name="name" placeholder="Nombre" required />
          <input [(ngModel)]="newAsset.category" name="cat" placeholder="Categoría" />
          <input [(ngModel)]="newAsset.cost" name="cost" type="number" step="0.01" placeholder="Costo" required />
          <input [(ngModel)]="newAsset.usefulLifeMonths" name="life" type="number" min="1" placeholder="Vida (meses)" required />
          <button type="submit">Registrar activo</button>
        </form>
        <form class="inline-form" (ngSubmit)="depreciate()">
          <input [(ngModel)]="period" name="period" placeholder="Período yyyy-MM" required />
          <button type="submit">Correr depreciación</button>
        </form>
        <table>
          <thead><tr><th>Código</th><th>Nombre</th><th>Categoría</th><th>Costo</th><th>Valor en libros</th><th>Dep. mensual</th><th>Estado</th></tr></thead>
          <tbody>
            @for (a of pg.slice('assets', assets()); track a.id) {
              <tr>
                <td>{{ a.code }}</td>
                <td>{{ a.name }}</td>
                <td>{{ a.category }}</td>
                <td>{{ a.cost | number: '1.2-2' }}</td>
                <td>{{ a.bookValue | number: '1.2-2' }}</td>
                <td>{{ a.monthlyDepreciation | number: '1.2-2' }}</td>
                <td>{{ a.status }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="assets" [total]="assets().length" />
      }
      @if (tab() === 'Períodos') {
        <form class="inline-form" (ngSubmit)="closePeriod()">
          <input [(ngModel)]="periodToClose" name="pclose" placeholder="Período yyyy-MM" required />
          <button type="submit">Cerrar período</button>
        </form>
        <table>
          <thead><tr><th>Período</th><th>Estado</th><th>Cerrado</th><th>Por</th><th></th></tr></thead>
          <tbody>
            @for (p of pg.slice('periods', periods()); track p.id) {
              <tr>
                <td>{{ p.period }}</td>
                <td><span class="badge">{{ p.status }}</span></td>
                <td>{{ p.closedAtUtc | date: 'dd/MM/yyyy HH:mm' }}</td>
                <td>{{ p.closedBy }}</td>
                <td>
                  @if (p.status === 'Closed') {
                    <button (click)="reopenPeriod(p)">Reabrir</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="periods" [total]="periods().length" />
      }

      @if (tab() === 'Plan de Cuentas') {
        <form class="inline-form" (ngSubmit)="createAccount()">
          <input [(ngModel)]="newAccount.code" name="acode" placeholder="Código" required />
          <input [(ngModel)]="newAccount.name" name="aname" placeholder="Nombre" required />
          <select [(ngModel)]="newAccount.type" name="atype">
            <option>Activo</option><option>Pasivo</option><option>Patrimonio</option>
            <option>Ingreso</option><option>Gasto</option>
          </select>
          <label class="hint"><input type="checkbox" [(ngModel)]="newAccount.isPostable" name="apost" /> Imputable</label>
          <button type="submit">Agregar cuenta</button>
        </form>
        <table>
          <thead><tr><th>Código</th><th>Nombre</th><th>Tipo</th><th>Imputable</th></tr></thead>
          <tbody>
            @for (a of pg.slice('accounts', accounts()); track a.id) {
              <tr>
                <td>{{ a.code }}</td>
                <td>{{ a.name }}</td>
                <td><span class="badge">{{ a.type || '—' }}</span></td>
                <td>{{ a.isPostable ? 'Sí' : 'No' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="accounts" [total]="accounts().length" />
      }

      @if (tab() === 'Centros de Costo') {
        <form class="inline-form" (ngSubmit)="createCostCenter()">
          <input [(ngModel)]="newCc.code" name="ccode" placeholder="Código" required />
          <input [(ngModel)]="newCc.name" name="cname" placeholder="Nombre" required />
          <button type="submit">Agregar centro</button>
        </form>
        <table>
          <thead><tr><th>Código</th><th>Nombre</th><th>Activo</th></tr></thead>
          <tbody>
            @for (c of pg.slice('costCenters', costCenters()); track c.id) {
              <tr>
                <td>{{ c.code }}</td>
                <td>{{ c.name }}</td>
                <td>{{ c.isActive ? 'Sí' : 'No' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="costCenters" [total]="costCenters().length" />
      }

      @if (tab() === 'Reportes') {
        <div class="inline-form">
          <button (click)="loadTrialBalance()">Balance de comprobación</button>
          <a href="/accounting/api/reports/trial-balance?format=csv"><button type="button">Exportar CSV</button></a>
          <input [(ngModel)]="ledgerAccount" name="ledger" placeholder="Cuenta (p.ej. 101)" />
          <button (click)="loadLedger()">Libro mayor</button>
        </div>

        @if (trial(); as tb) {
          <h3>Balance de comprobación</h3>
          <table>
            <thead><tr><th>Cuenta</th><th>Nombre</th><th class="num">Debe</th><th class="num">Haber</th><th class="num">Saldo</th></tr></thead>
            <tbody>
              @for (r of pg.slice('tbrows', tb.rows); track r.accountCode) {
                <tr>
                  <td>{{ r.accountCode }}</td>
                  <td>{{ r.accountName }}</td>
                  <td class="num">{{ r.debit | number: '1.2-2' }}</td>
                  <td class="num">{{ r.credit | number: '1.2-2' }}</td>
                  <td class="num">{{ r.balance | number: '1.2-2' }}</td>
                </tr>
              }
              <tr>
                <td colspan="2"><strong>TOTALES</strong></td>
                <td class="num"><strong>{{ tb.totalDebit | number: '1.2-2' }}</strong></td>
                <td class="num"><strong>{{ tb.totalCredit | number: '1.2-2' }}</strong></td>
                <td></td>
              </tr>
            </tbody>
          </table>
          <erp-pager [pg]="pg" key="tbrows" [total]="tb.rows.length" />
        }

        @if (ledger().length > 0) {
          <h3>Libro mayor — cuenta {{ ledgerAccount }}</h3>
          <table>
            <thead><tr><th>Asiento</th><th>Fecha</th><th>Descripción</th><th class="num">Debe</th><th class="num">Haber</th></tr></thead>
            <tbody>
              @for (l of pg.slice('ledger', ledger()); track l.number) {
                <tr>
                  <td>{{ l.number }}</td>
                  <td>{{ l.entryDate | date: 'dd/MM/yyyy' }}</td>
                  <td>{{ l.description }}</td>
                  <td class="num">{{ l.debit | number: '1.2-2' }}</td>
                  <td class="num">{{ l.credit | number: '1.2-2' }}</td>
                </tr>
              }
            </tbody>
          </table>
        <erp-pager [pg]="pg" key="ledger" [total]="ledger().length" />
        }
      }
    </section>
  `,
  // Estilos compartidos en styles.scss global (.module-page, .tabs, .badge, .btn-*)
})
export class Accounting implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly pg = new Pagers();
  readonly tabs = ['Asientos', 'Plan de Cuentas', 'Centros de Costo', 'Períodos', 'Activos Fijos', 'Reportes'];
  readonly tab = signal('Asientos');
  readonly entries = signal<JournalEntry[]>([]);
  readonly assets = signal<FixedAsset[]>([]);
  readonly periods = signal<AccountingPeriod[]>([]);
  readonly accounts = signal<Account[]>([]);
  readonly costCenters = signal<CostCenter[]>([]);
  readonly trial = signal<TrialBalance | null>(null);
  readonly ledger = signal<LedgerLine[]>([]);
  ledgerAccount = '101';
  periodToClose = '';
  newAsset = { code: '', name: '', category: 'General', cost: 0, usefulLifeMonths: 60, acquisitionDate: '' };
  newAccount = { code: '', name: '', type: 'Activo', isPostable: true };
  newCc = { code: '', name: '' };
  period = '';

  ngOnInit(): void {
    this.load();
    this.period = new Date().toISOString().slice(0, 7);
  }

  load(): void {
    this.http.get<JournalEntry[]>('/accounting/api/journalentries').subscribe((e) => this.entries.set(e));
    this.http.get<FixedAsset[]>('/accounting/api/fixedassets').subscribe((a) => this.assets.set(a));
    this.http.get<AccountingPeriod[]>('/accounting/api/periods').subscribe((p) => this.periods.set(p));
    this.http.get<Account[]>('/accounting/api/accounts').subscribe((a) => this.accounts.set(a));
    this.http.get<CostCenter[]>('/accounting/api/costcenters').subscribe((c) => this.costCenters.set(c));
  }

  createAccount(): void {
    this.http.post<Account>('/accounting/api/accounts', this.newAccount).subscribe((a) => {
      this.accounts.update((l) => [...l, a].sort((x, y) => x.code.localeCompare(y.code)));
      this.newAccount = { code: '', name: '', type: 'Activo', isPostable: true };
    });
  }

  createCostCenter(): void {
    this.http.post<CostCenter>('/accounting/api/costcenters', this.newCc).subscribe((c) => {
      this.costCenters.update((l) => [...l, c]);
      this.newCc = { code: '', name: '' };
    });
  }

  loadTrialBalance(): void {
    this.http.get<TrialBalance>('/accounting/api/reports/trial-balance').subscribe((t) => this.trial.set(t));
  }

  loadLedger(): void {
    this.http.get<{ lines: LedgerLine[] }>(`/accounting/api/reports/ledger/${this.ledgerAccount}`)
      .subscribe((r) => this.ledger.set(r.lines));
  }

  closePeriod(): void {
    this.http.post('/accounting/api/periods/close', { period: this.periodToClose }).subscribe({
      next: () => { this.periodToClose = ''; this.load(); },
      error: (e) => alert(e.error?.error ?? 'Error al cerrar el período'),
    });
  }

  reopenPeriod(p: AccountingPeriod): void {
    this.http.post(`/accounting/api/periods/${p.period}/reopen`, {}).subscribe({
      next: () => this.load(),
      error: (e) => alert(e.error?.error ?? 'Error al reabrir el período'),
    });
  }

  sumDebit(e: JournalEntry): number {
    return e.lines?.reduce((s, l) => s + l.debit, 0) ?? 0;
  }
  sumCredit(e: JournalEntry): number {
    return e.lines?.reduce((s, l) => s + l.credit, 0) ?? 0;
  }

  post(e: JournalEntry): void {
    this.http.post(`/accounting/api/journalentries/${e.id}/post`, {}).subscribe(() => this.load());
  }

  createAsset(): void {
    const body = {
      ...this.newAsset,
      acquisitionDate: this.newAsset.acquisitionDate || new Date().toISOString().slice(0, 10),
      salvageValue: 0,
    };
    this.http.post('/accounting/api/fixedassets', body).subscribe(() => {
      this.newAsset = { code: '', name: '', category: 'General', cost: 0, usefulLifeMonths: 60, acquisitionDate: '' };
      this.load();
    });
  }

  depreciate(): void {
    this.http.post(`/accounting/api/fixedassets/depreciate?period=${this.period}`, {}).subscribe(() => this.load());
  }
}
