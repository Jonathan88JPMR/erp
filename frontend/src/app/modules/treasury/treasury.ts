import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

interface Payment {
  id: string; reference: string; amount: number; currency: string;
  method: string; customerName?: string; receivableId?: string;
  paymentDate: string; status: string;
}
interface BankAccount {
  id: string; bankName: string; accountNumber: string;
  currency: string; balance: number;
}
interface BankMovement {
  id: string; date: string; type: string; amount: number; reference: string;
}

const METHODS = ['Efectivo', 'Transferencia', 'Cheque', 'Tarjeta'];

@Component({
  selector: 'app-treasury',
  imports: [FormsModule, DecimalPipe, DatePipe],
  template: `
    <section class="module-page">
      <h2>Tesorería</h2>

      <div class="tabs">
        @for (t of tabs; track t) {
          <button [class.active]="tab() === t" (click)="tab.set(t)">{{ t }}</button>
        }
      </div>

      @if (tab() === 'Pagos y Cobros') {
        <form class="inline-form" (ngSubmit)="createPayment()">
          <input [(ngModel)]="newPayment.reference" name="ref" placeholder="Referencia (C-001)" required />
          <input [(ngModel)]="newPayment.customerName" name="cust" placeholder="Cliente" />
          <input [(ngModel)]="newPayment.amount" name="amt" type="number" step="0.01" min="0.01" placeholder="Monto" required />
          <select [(ngModel)]="newPayment.method" name="method">
            @for (m of methods; track m) { <option [value]="m">{{ m }}</option> }
          </select>
          <input [(ngModel)]="newPayment.receivableId" name="receivableId" placeholder="CxC (guid, opcional)" />
          <button type="submit">Registrar cobro</button>
        </form>
        <p class="hint">Si indicas el guid de una CxC, el cobro se imputa a ese documento; el excedente se aplica por antigüedad.</p>
        <table>
          <thead><tr><th>Referencia</th><th>Cliente</th><th>Monto</th><th>Método</th><th>Fecha</th><th>Estado</th></tr></thead>
          <tbody>
            @for (p of payments(); track p.id) {
              <tr>
                <td>{{ p.reference }}</td>
                <td>{{ p.customerName }}</td>
                <td>{{ p.amount | number: '1.2-2' }} {{ p.currency }}</td>
                <td>{{ p.method }}</td>
                <td>{{ p.paymentDate | date: 'dd/MM/yyyy HH:mm' }}</td>
                <td><span class="badge">{{ p.status }}</span></td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Bancos') {
        <form class="inline-form" (ngSubmit)="createAccount()">
          <input [(ngModel)]="newAccount.bankName" name="bank" placeholder="Banco" required />
          <input [(ngModel)]="newAccount.accountNumber" name="acct" placeholder="N° cuenta" required />
          <select [(ngModel)]="newAccount.currency" name="cur">
            <option value="PEN">PEN</option><option value="USD">USD</option>
          </select>
          <button type="submit">Agregar cuenta</button>
        </form>
        <table>
          <thead><tr><th>Banco</th><th>Cuenta</th><th>Saldo</th><th></th></tr></thead>
          <tbody>
            @for (a of accounts(); track a.id) {
              <tr>
                <td>{{ a.bankName }}</td>
                <td>{{ a.accountNumber }}</td>
                <td>{{ a.balance | number: '1.2-2' }} {{ a.currency }}</td>
                <td><button (click)="selectAccount(a.id)">Ver movimientos</button></td>
              </tr>
            }
          </tbody>
        </table>
        @if (selectedAccountId) {
          <form class="inline-form" (ngSubmit)="addMovement()">
            <select [(ngModel)]="newMovement.type" name="mtype">
              <option value="Credit">Abono</option><option value="Debit">Cargo</option>
            </select>
            <input [(ngModel)]="newMovement.amount" name="mamt" type="number" step="0.01" min="0.01" placeholder="Monto" required />
            <input [(ngModel)]="newMovement.reference" name="mref" placeholder="Referencia" required />
            <button type="submit">Registrar movimiento</button>
          </form>
          <table>
            <thead><tr><th>Fecha</th><th>Tipo</th><th>Monto</th><th>Referencia</th></tr></thead>
            <tbody>
              @for (m of movements(); track m.id) {
                <tr>
                  <td>{{ m.date | date: 'dd/MM/yyyy' }}</td>
                  <td>{{ m.type }}</td>
                  <td>{{ m.amount | number: '1.2-2' }}</td>
                  <td>{{ m.reference }}</td>
                </tr>
              }
            </tbody>
          </table>
        }
      }
    </section>
  `,
  styles: `
    .tabs { display: flex; gap: 0.5rem; margin-bottom: 1rem; }
    .tabs button { padding: 0.5rem 1rem; border: 1px solid #cbd5e1; background: #fff; border-radius: 0.4rem; cursor: pointer; }
    .tabs button.active { background: #3b82f6; color: #fff; border-color: #3b82f6; }
    .inline-form { display: flex; gap: 0.5rem; margin-bottom: 0.5rem; flex-wrap: wrap; }
    .hint { font-size: 0.8rem; color: #64748b; margin-bottom: 1rem; }
    input, select { padding: 0.5rem; border: 1px solid #cbd5e1; border-radius: 0.35rem; }
    table { width: 100%; border-collapse: collapse; background: #fff; margin-bottom: 1rem; }
    th, td { padding: 0.6rem 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; font-size: 0.9rem; }
    .badge { background: #e0e7ff; color: #3730a3; padding: 0.15rem 0.5rem; border-radius: 1rem; font-size: 0.75rem; }
    button[type='submit'] { background: #3b82f6; color: #fff; border: none; padding: 0.5rem 1rem; border-radius: 0.35rem; cursor: pointer; }
  `,
})
export class Treasury implements OnInit {
  private readonly http = inject(HttpClient);

  protected readonly tabs = ['Pagos y Cobros', 'Bancos'];
  protected readonly tab = signal('Pagos y Cobros');
  protected readonly methods = METHODS;
  protected readonly payments = signal<Payment[]>([]);
  protected readonly accounts = signal<BankAccount[]>([]);
  protected readonly movements = signal<BankMovement[]>([]);

  protected newPayment = { reference: '', customerName: '', amount: 0, method: 'Transferencia', currency: 'PEN', receivableId: '' };
  protected newAccount = { bankName: '', accountNumber: '', currency: 'PEN' };
  protected newMovement = { type: 'Credit', amount: 0, reference: '', date: '' };
  protected selectedAccountId = '';

  ngOnInit(): void {
    this.load();
  }

  private load(): void {
    this.http.get<Payment[]>('/treasury/api/payments').subscribe((x) => this.payments.set(x));
    this.http.get<BankAccount[]>('/treasury/api/bankaccounts').subscribe((x) => this.accounts.set(x));
  }

  protected createPayment(): void {
    const body = {
      ...this.newPayment,
      receivableId: this.newPayment.receivableId || null,
    };
    this.http.post<Payment>('/treasury/api/payments', body).subscribe({
      next: () => {
        this.newPayment = { reference: '', customerName: '', amount: 0, method: 'Transferencia', currency: 'PEN', receivableId: '' };
        this.load();
      },
      error: (e) => alert(e.error?.error ?? 'Error al registrar el cobro'),
    });
  }

  protected createAccount(): void {
    this.http.post<BankAccount>('/treasury/api/bankaccounts', this.newAccount).subscribe(() => {
      this.newAccount = { bankName: '', accountNumber: '', currency: 'PEN' };
      this.load();
    });
  }

  protected selectAccount(id: string): void {
    this.selectedAccountId = id;
    this.http
      .get<{ movements: BankMovement[] }>(`/treasury/api/bankaccounts/${id}/statement`)
      .subscribe((s) => this.movements.set(s.movements ?? []));
  }

  protected addMovement(): void {
    if (!this.selectedAccountId) return;
    const body = {
      ...this.newMovement,
      date: this.newMovement.date || new Date().toISOString(),
    };
    this.http
      .post(`/treasury/api/bankaccounts/${this.selectedAccountId}/movements`, body)
      .subscribe(() => {
        this.newMovement = { type: 'Credit', amount: 0, reference: '', date: '' };
        this.selectAccount(this.selectedAccountId);
        this.load();
      });
  }
}
