import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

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

@Component({
  selector: 'app-accounting',
  imports: [FormsModule, DecimalPipe, DatePipe],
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
            @for (e of entries(); track e.id) {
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
            @for (a of assets(); track a.id) {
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
      }
      @if (tab() === 'Períodos') {
        <form class="inline-form" (ngSubmit)="closePeriod()">
          <input [(ngModel)]="periodToClose" name="pclose" placeholder="Período yyyy-MM" required />
          <button type="submit">Cerrar período</button>
        </form>
        <table>
          <thead><tr><th>Período</th><th>Estado</th><th>Cerrado</th><th>Por</th><th></th></tr></thead>
          <tbody>
            @for (p of periods(); track p.id) {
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
      }
    </section>
  `,
  styles: `
    .inline-form { display: flex; gap: 0.5rem; margin-bottom: 1rem; flex-wrap: wrap; }
    input { padding: 0.5rem; border: 1px solid #cbd5e1; border-radius: 0.35rem; }
    table { width: 100%; border-collapse: collapse; background: #fff; }
    th, td { padding: 0.6rem 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; font-size: 0.9rem; }
    .badge { background: #e0e7ff; color: #3730a3; padding: 0.15rem 0.5rem; border-radius: 1rem; font-size: 0.75rem; }
    button { border: 1px solid #cbd5e1; background: #fff; border-radius: 0.3rem; cursor: pointer; padding: 0.35rem 0.7rem; }
    button[type='submit'] { background: #3b82f6; color: #fff; border-color: #3b82f6; }
  `,
})
export class Accounting implements OnInit {
  private readonly http = inject(HttpClient);
  readonly tabs = ['Asientos', 'Períodos', 'Activos Fijos'];
  readonly tab = signal('Asientos');
  readonly entries = signal<JournalEntry[]>([]);
  readonly assets = signal<FixedAsset[]>([]);
  readonly periods = signal<AccountingPeriod[]>([]);
  periodToClose = '';
  newAsset = { code: '', name: '', category: 'General', cost: 0, usefulLifeMonths: 60, acquisitionDate: '' };
  period = '';

  ngOnInit(): void {
    this.load();
    this.period = new Date().toISOString().slice(0, 7);
  }

  load(): void {
    this.http.get<JournalEntry[]>('/accounting/api/journalentries').subscribe((e) => this.entries.set(e));
    this.http.get<FixedAsset[]>('/accounting/api/fixedassets').subscribe((a) => this.assets.set(a));
    this.http.get<AccountingPeriod[]>('/accounting/api/periods').subscribe((p) => this.periods.set(p));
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
