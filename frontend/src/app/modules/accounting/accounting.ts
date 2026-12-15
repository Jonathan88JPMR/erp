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
    </section>
  `,
})
export class Accounting implements OnInit {
  private readonly http = inject(HttpClient);
  readonly tabs = ['Asientos', 'Activos Fijos'];
  readonly tab = signal('Asientos');
  readonly entries = signal<JournalEntry[]>([]);
  readonly assets = signal<FixedAsset[]>([]);
  newAsset = { code: '', name: '', category: 'General', cost: 0, usefulLifeMonths: 60, acquisitionDate: '' };
  period = '';

  ngOnInit(): void {
    this.load();
    this.period = new Date().toISOString().slice(0, 7);
  }

  load(): void {
    this.http.get<JournalEntry[]>('/accounting/api/journalentries').subscribe((e) => this.entries.set(e));
    this.http.get<FixedAsset[]>('/accounting/api/fixedassets').subscribe((a) => this.assets.set(a));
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
