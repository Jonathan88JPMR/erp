import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Pager, Pagers } from '../../shared/pager';

interface Receivable {
  id: string; description: string; customerId?: string; customerName?: string; amount: number;
  paidAmount: number; currency: string; dueDate: string; status: string;
}
interface Payable {
  id: string; description: string; supplierName?: string; amount: number;
  paidAmount: number; currency: string; dueDate: string; status: string;
  detractionRate: number; detractionConstancia?: string;
  detractionAmount: number; netPayableAmount: number;
}
interface AgingBucket { bucket: string; total: number; count: number; }
interface CashFlowBucket { weekStart: string; inflow: number; outflow: number; net: number; }
interface CashFlowProjection { from: string; weeks: number; buckets: CashFlowBucket[]; }
interface ProjectSummary {
  id: string; code: string; name: string; status: string;
  budget: number; totalCost: number; remaining: number; executedPercent: number;
}
interface Project {
  id: string; code: string; name: string; budget: number; status: string;
}
interface Budget {
  id: string; name: string; year: number; totalAmount: number;
  executedAmount: number; status: string;
}
interface ExchangeRate {
  id: string; fromCurrency: string; toCurrency: string; rate: number; date: string;
}

@Component({
  selector: 'app-finance',
  imports: [FormsModule, DecimalPipe, DatePipe, Pager],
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
            @for (b of pg.slice('aging', aging()); track b.bucket) {
              <span class="badge">{{ b.bucket }}: {{ b.total | number: '1.2-2' }} ({{ b.count }})</span>
            }
          </div>
        }
        <table>
          <thead><tr><th>Descripción</th><th>Cliente</th><th>Monto</th><th>Pagado</th><th>Vence</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (r of pg.slice('receivables', receivables()); track r.id) {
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
        <erp-pager [pg]="pg" key="receivables" [total]="receivables().length" />
      }

      @if (tab() === 'Cuentas por Pagar') {
        <form class="inline-form" (ngSubmit)="createPayable()">
          <input [(ngModel)]="newPayable.description" name="pdesc" placeholder="Descripción" required />
          <input [(ngModel)]="newPayable.supplierName" name="psup" placeholder="Proveedor" />
          <input [(ngModel)]="newPayable.amount" name="pamount" type="number" step="0.01" placeholder="Monto" style="width:110px" required />
          <input [(ngModel)]="newPayable.dueDate" name="pdue" type="date" required />
          <input [(ngModel)]="newPayable.detractionRate" name="pdet" type="number" min="0" max="100" step="0.5" placeholder="Detr. %" title="% detracción SPOT" style="width:80px" />
          <button type="submit">Registrar CxP</button>
        </form>
        <table>
          <thead><tr><th>Descripción</th><th>Proveedor</th><th>Monto</th><th class="num">Detracción</th><th class="num">Neto a pagar</th><th>Vence</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (p of pg.slice('payables', payables()); track p.id) {
              <tr>
                <td>{{ p.description }}</td>
                <td>{{ p.supplierName }}</td>
                <td>{{ p.amount | number: '1.2-2' }} {{ p.currency }}</td>
                <td class="num">
                  @if (p.detractionRate > 0) {
                    {{ p.detractionAmount | number: '1.2-2' }} ({{ p.detractionRate }}%)
                  } @else {
                    —
                  }
                </td>
                <td class="num">{{ p.netPayableAmount | number: '1.2-2' }}</td>
                <td>{{ p.dueDate | date: 'dd/MM/yyyy' }}</td>
                <td><span class="badge">{{ p.status }}</span></td>
                <td>
                  @if (p.detractionRate > 0 && !p.detractionConstancia) {
                    <button (click)="registerDetraction(p)">Constancia</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="payables" [total]="payables().length" />
      }

      @if (tab() === 'Detracciones') {
        <p class="hint">CxP con detracción SPOT — el monto detraído se deposita en la cuenta del proveedor en el Banco de la Nación.</p>
        <table>
          <thead><tr><th>Proveedor</th><th>Descripción</th><th class="num">Total</th><th class="num">% Detr.</th><th class="num">A depositar</th><th>Constancia</th><th></th></tr></thead>
          <tbody>
            @for (p of pg.slice('detractions', detractions()); track p.id) {
              <tr>
                <td>{{ p.supplierName }}</td>
                <td>{{ p.description }}</td>
                <td class="num">{{ p.amount | number: '1.2-2' }}</td>
                <td class="num">{{ p.detractionRate }}%</td>
                <td class="num"><strong>{{ p.detractionAmount | number: '1.2-2' }}</strong></td>
                <td>{{ p.detractionConstancia ?? 'Pendiente' }}</td>
                <td>
                  @if (!p.detractionConstancia) {
                    <button (click)="registerDetraction(p)">Registrar constancia</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="detractions" [total]="detractions().length" />
      }

      @if (tab() === 'Flujo de Caja') {
        <p class="hint">Proyección semanal: cobros esperados (CxC por vencer) menos pagos (CxP), acumulado sobre el saldo actual de caja y bancos ({{ cashBalance() | number: '1.2-2' }}).</p>
        <table>
          <thead><tr><th>Semana</th><th class="num">Cobros</th><th class="num">Pagos</th><th class="num">Neto</th><th class="num">Acumulado</th></tr></thead>
          <tbody>
            @for (w of pg.slice('cashflow', cashflow()); track w.weekStart; let i = $index) {
              <tr>
                <td>{{ w.weekStart | date: 'dd/MM/yyyy' }}</td>
                <td class="num"><span class="badge ok">{{ w.inflow | number: '1.2-2' }}</span></td>
                <td class="num"><span class="badge del">{{ w.outflow | number: '1.2-2' }}</span></td>
                <td class="num"><strong>{{ w.net | number: '1.2-2' }}</strong></td>
                <td class="num">{{ cumulative(i) | number: '1.2-2' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="cashflow" [total]="cashflow().length" />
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
            @for (p of pg.slice('projectSummary', projectSummary()); track p.id) {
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
        <erp-pager [pg]="pg" key="projectSummary" [total]="projectSummary().length" />
      }

      @if (tab() === 'Presupuestos') {
        <form class="inline-form" (ngSubmit)="createBudget()">
          <input [(ngModel)]="newBudget.name" name="bname" placeholder="Nombre (p.ej. Marketing)" required />
          <input [(ngModel)]="newBudget.year" name="byear" type="number" min="2020" placeholder="Año" required />
          <input [(ngModel)]="newBudget.totalAmount" name="bamt" type="number" step="0.01" placeholder="Monto" required />
          <button type="submit">Crear presupuesto</button>
        </form>
        <table>
          <thead><tr><th>Nombre</th><th>Año</th><th class="num">Asignado</th><th class="num">Ejecutado</th><th class="num">Disponible</th><th>Estado</th></tr></thead>
          <tbody>
            @for (b of pg.slice('budgets', budgets()); track b.id) {
              <tr>
                <td>{{ b.name }}</td>
                <td>{{ b.year }}</td>
                <td class="num">{{ b.totalAmount | number: '1.2-2' }}</td>
                <td class="num">{{ b.executedAmount | number: '1.2-2' }}</td>
                <td class="num">{{ b.totalAmount - b.executedAmount | number: '1.2-2' }}</td>
                <td><span class="badge">{{ b.status }}</span></td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="budgets" [total]="budgets().length" />
      }

      @if (tab() === 'Tipos de Cambio') {
        <form class="inline-form" (ngSubmit)="createRate()">
          <input [(ngModel)]="newRate.fromCurrency" name="from" placeholder="De (USD)" required maxlength="3" style="width:90px" />
          <input [(ngModel)]="newRate.toCurrency" name="to" placeholder="A (PEN)" required maxlength="3" style="width:90px" />
          <input [(ngModel)]="newRate.rate" name="rate" type="number" step="0.0001" placeholder="Tasa" required />
          <button type="submit">Registrar tasa</button>
        </form>
        <form class="inline-form" (ngSubmit)="convert()">
          <input [(ngModel)]="conv.amount" name="camt" type="number" step="0.01" placeholder="Monto" required />
          <input [(ngModel)]="conv.from" name="cfrom" placeholder="De" maxlength="3" style="width:70px" />
          <input [(ngModel)]="conv.to" name="cto" placeholder="A" maxlength="3" style="width:70px" />
          <button type="submit">Convertir</button>
          @if (convResult !== null) {
            <span class="badge ok">= {{ convResult | number: '1.2-2' }} {{ conv.to.toUpperCase() }}</span>
          }
        </form>
        <table>
          <thead><tr><th>De</th><th>A</th><th class="num">Tasa</th><th>Fecha</th></tr></thead>
          <tbody>
            @for (r of pg.slice('rates', rates()); track r.id) {
              <tr>
                <td>{{ r.fromCurrency }}</td>
                <td>{{ r.toCurrency }}</td>
                <td class="num">{{ r.rate | number: '1.4-4' }}</td>
                <td>{{ r.date | date: 'dd/MM/yyyy' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="rates" [total]="rates().length" />
      }
    </section>
  `,
})
export class Finance implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly pg = new Pagers();
  readonly tabs = ['Cuentas por Cobrar', 'Cuentas por Pagar', 'Detracciones', 'Flujo de Caja', 'Proyectos', 'Presupuestos', 'Tipos de Cambio'];
  readonly tab = signal('Cuentas por Cobrar');
  readonly receivables = signal<Receivable[]>([]);
  readonly payables = signal<Payable[]>([]);
  readonly detractions = signal<Payable[]>([]);
  readonly cashflow = signal<CashFlowBucket[]>([]);
  readonly cashBalance = signal(0);
  readonly aging = signal<AgingBucket[]>([]);
  readonly projectSummary = signal<ProjectSummary[]>([]);
  readonly budgets = signal<Budget[]>([]);
  readonly rates = signal<ExchangeRate[]>([]);
  newCx = { description: '', customerName: '', amount: 0, currency: 'PEN', dueDate: '' };
  newPayable = { description: '', supplierName: '', amount: 0, currency: 'PEN', dueDate: '', detractionRate: 0 };
  newProject = { code: '', name: '', budget: 0, currency: 'PEN' };
  newBudget = { name: '', year: new Date().getFullYear(), totalAmount: 0 };
  newRate = { fromCurrency: 'USD', toCurrency: 'PEN', rate: 0 };
  conv = { amount: 0, from: 'USD', to: 'PEN' };
  convResult: number | null = null;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.get<Receivable[]>('/finance/api/receivables').subscribe((r) => this.receivables.set(r));
    this.http.get<Payable[]>('/finance/api/payables').subscribe((p) => this.payables.set(p));
    this.http.get<Payable[]>('/finance/api/payables/detractions').subscribe((p) => this.detractions.set(p));
    this.http.get<CashFlowProjection>('/finance/api/cashflow/projection?weeks=8')
      .subscribe((x) => this.cashflow.set(x.buckets));
    this.http.get<{ balance: number }[]>('/treasury/api/bankaccounts')
      .subscribe((b) => this.cashBalance.set(b.reduce((s, x) => s + x.balance, 0)));
    this.http.get<AgingBucket[]>('/finance/api/receivables/aging').subscribe((a) => this.aging.set(a));
    this.http.get<ProjectSummary[]>('/finance/api/projects/summary').subscribe((s) => this.projectSummary.set(s));
    this.http.get<Budget[]>('/finance/api/budgets').subscribe((b) => this.budgets.set(b));
    this.http.get<ExchangeRate[]>('/finance/api/exchangerates').subscribe((r) => this.rates.set(r));
  }

  cumulative(index: number): number {
    return this.cashBalance() + this.cashflow().slice(0, index + 1).reduce((s, b) => s + b.net, 0);
  }

  createPayable(): void {
    this.http.post<Payable>('/finance/api/payables', this.newPayable).subscribe(() => {
      this.newPayable = { description: '', supplierName: '', amount: 0, currency: 'PEN', dueDate: '', detractionRate: 0 };
      this.load();
    });
  }

  registerDetraction(p: Payable): void {
    const constancia = prompt(`Constancia de depósito SPOT por S/ ${p.detractionAmount.toFixed(2)}:`) ?? '';
    if (!constancia) return;
    this.http.post(`/finance/api/payables/${p.id}/detraction`,
      { rate: p.detractionRate, constancia }).subscribe(() => this.load());
  }

  createBudget(): void {
    this.http.post<Budget>('/finance/api/budgets', this.newBudget).subscribe(() => {
      this.newBudget = { name: '', year: new Date().getFullYear(), totalAmount: 0 };
      this.load();
    });
  }

  createRate(): void {
    this.http.post<ExchangeRate>('/finance/api/exchangerates', {
      ...this.newRate,
      fromCurrency: this.newRate.fromCurrency.toUpperCase(),
      toCurrency: this.newRate.toCurrency.toUpperCase(),
    }).subscribe(() => {
      this.newRate = { fromCurrency: 'USD', toCurrency: 'PEN', rate: 0 };
      this.load();
    });
  }

  convert(): void {
    const q = `amount=${this.conv.amount}&from=${this.conv.from}&to=${this.conv.to}`;
    this.http.get<{ converted: number }>(`/finance/api/exchangerates/convert?${q}`)
      .subscribe((r) => (this.convResult = r.converted));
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
