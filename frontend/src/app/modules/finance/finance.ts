import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

interface Receivable {
  id: string; description: string; customerId?: string; customerName?: string; amount: number;
  paidAmount: number; currency: string; dueDate: string; status: string;
}
interface Payable {
  id: string; description: string; supplierName?: string; amount: number;
  paidAmount: number; currency: string; dueDate: string; status: string;
}
interface AgingBucket { bucket: string; total: number; count: number; }
interface ProjectSummary {
  id: string; code: string; name: string; status: string;
  budget: number; totalCost: number; remaining: number; executedPercent: number;
}
interface Project {
  id: string; code: string; name: string; budget: number; status: string;
}

@Component({
  selector: 'app-finance',
  imports: [FormsModule, DecimalPipe, DatePipe],
  template: `
    <section class="module-page">
      <h2>Finanzas</h2>

      <div class="tabs">
        @for (t of tabs; track t) {
          <button [class.active]="tab() === t" (click)="tab.set(t)">{{ t }}</button>
        }
      </div>

      @if (tab() === 'Cuentas por Cobrar') {
        <form class="inline-form" (ngSubmit)="createReceivable()">
          <input [(ngModel)]="newCx.description" name="desc" placeholder="Descripción" required />
          <input [(ngModel)]="newCx.customerName" name="cust" placeholder="Cliente" required />
          <input [(ngModel)]="newCx.amount" name="amt" type="number" step="0.01" placeholder="Monto" required />
          <input [(ngModel)]="newCx.dueDate" name="due" type="date" required />
          <button type="submit">Registrar CxC</button>
        </form>
        @if (aging().length) {
          <div class="aging">
            @for (b of aging(); track b.bucket) {
              <span class="badge">{{ b.bucket }}: {{ b.total | number: '1.2-2' }} ({{ b.count }})</span>
            }
          </div>
        }
        <table>
          <thead><tr><th>Descripción</th><th>Cliente</th><th>Monto</th><th>Pagado</th><th>Vence</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (r of receivables(); track r.id) {
              <tr>
                <td>{{ r.description }}</td>
                <td>{{ r.customerName }}</td>
                <td>{{ r.amount | number: '1.2-2' }} {{ r.currency }}</td>
                <td>{{ r.paidAmount | number: '1.2-2' }}</td>
                <td>{{ r.dueDate | date: 'dd/MM/yyyy' }}</td>
                <td><span class="badge">{{ r.status }}</span></td>
                <td>
                  @if (r.status !== 'Paid' && r.amount - r.paidAmount > 0) {
                    <button (click)="collect(r)">Cobrar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Cuentas por Pagar') {
        <table>
          <thead><tr><th>Descripción</th><th>Proveedor</th><th>Monto</th><th>Vence</th><th>Estado</th></tr></thead>
          <tbody>
            @for (p of payables(); track p.id) {
              <tr>
                <td>{{ p.description }}</td>
                <td>{{ p.supplierName }}</td>
                <td>{{ p.amount | number: '1.2-2' }} {{ p.currency }}</td>
                <td>{{ p.dueDate | date: 'dd/MM/yyyy' }}</td>
                <td>{{ p.status }}</td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Proyectos') {
        <form class="inline-form" (ngSubmit)="createProject()">
          <input [(ngModel)]="newProject.code" name="code" placeholder="Código" required />
          <input [(ngModel)]="newProject.name" name="name" placeholder="Nombre" required />
          <input [(ngModel)]="newProject.budget" name="budget" type="number" step="0.01" placeholder="Presupuesto" required />
          <button type="submit">Crear proyecto</button>
        </form>
        <table>
          <thead><tr><th>Código</th><th>Nombre</th><th>Presupuesto</th><th>Ejecutado</th><th>Restante</th><th>%</th><th>Estado</th></tr></thead>
          <tbody>
            @for (p of projectSummary(); track p.id) {
              <tr>
                <td>{{ p.code }}</td>
                <td>{{ p.name }}</td>
                <td>{{ p.budget | number: '1.2-2' }}</td>
                <td>{{ p.totalCost | number: '1.2-2' }}</td>
                <td>{{ p.remaining | number: '1.2-2' }}</td>
                <td>{{ p.executedPercent }}%</td>
                <td>{{ p.status }}</td>
              </tr>
            }
          </tbody>
        </table>
      }
    </section>
  `,
})
export class Finance implements OnInit {
  private readonly http = inject(HttpClient);
  readonly tabs = ['Cuentas por Cobrar', 'Cuentas por Pagar', 'Proyectos'];
  readonly tab = signal('Cuentas por Cobrar');
  readonly receivables = signal<Receivable[]>([]);
  readonly payables = signal<Payable[]>([]);
  readonly aging = signal<AgingBucket[]>([]);
  readonly projectSummary = signal<ProjectSummary[]>([]);
  newCx = { description: '', customerName: '', amount: 0, currency: 'PEN', dueDate: '' };
  newProject = { code: '', name: '', budget: 0, currency: 'PEN' };

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.get<Receivable[]>('/finance/api/receivables').subscribe((r) => this.receivables.set(r));
    this.http.get<Payable[]>('/finance/api/payables').subscribe((p) => this.payables.set(p));
    this.http.get<AgingBucket[]>('/finance/api/receivables/aging').subscribe((a) => this.aging.set(a));
    this.http.get<ProjectSummary[]>('/finance/api/projects/summary').subscribe((s) => this.projectSummary.set(s));
  }

  createReceivable(): void {
    this.http.post('/finance/api/receivables', this.newCx).subscribe(() => {
      this.newCx = { description: '', customerName: '', amount: 0, currency: 'PEN', dueDate: '' };
      this.load();
    });
  }

  createProject(): void {
    this.http.post<Project>('/finance/api/projects', this.newProject).subscribe(() => {
      this.newProject = { code: '', name: '', budget: 0, currency: 'PEN' };
      this.load();
    });
  }

  /// <summary>Registra el cobro en Tesorería imputado a esta CxC (monto = saldo pendiente).</summary>
  collect(r: Receivable): void {
    const pending = r.amount - r.paidAmount;
    const input = prompt(`Monto a cobrar de ${r.description} (pendiente ${pending.toFixed(2)} ${r.currency}):`, pending.toFixed(2));
    if (input === null) return;
    const amount = Number(input);
    if (!amount || amount <= 0) return;

    this.http.post('/treasury/api/payments', {
      reference: `COB-${r.description}`,
      amount,
      currency: r.currency,
      method: 'Transferencia',
      customerName: r.customerName,
      customerId: r.customerId ?? null,
      receivableId: r.id,
    }).subscribe({
      next: () => this.load(),
      error: (e) => alert(e.error?.error ?? 'Error al registrar el cobro'),
    });
  }
}
