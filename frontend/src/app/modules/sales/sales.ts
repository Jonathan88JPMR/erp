import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

interface DocLine {
  description: string;
  quantity: number;
  unitPrice: number;
  taxCode: string;
  netAmount: number;
  taxAmount: number;
}
interface Quote {
  id: string;
  number: string;
  customerName: string;
  total: number;
  currency: string;
  status: string;
  lines: DocLine[];
}
interface SalesOrder {
  id: string;
  number: string;
  customerName: string;
  total: number;
  status: string;
}
interface Invoice {
  id: string;
  number: string;
  documentType: string;
  customerName: string;
  subtotal: number;
  taxAmount: number;
  total: number;
  status: string;
}
interface TaxRule {
  code: string;
  name: string;
  rate: number;
}

@Component({
  selector: 'app-sales',
  imports: [FormsModule, DecimalPipe],
  template: `
    <section class="module-page">
      <h2>Ventas</h2>

      <div class="tabs">
        @for (t of tabs; track t) {
          <button [class.active]="tab() === t" (click)="tab.set(t)">{{ t }}</button>
        }
      </div>

      @if (tab() === 'Cotizaciones') {
        <form class="inline-form" (ngSubmit)="createQuote()">
          <input [(ngModel)]="newQuote.customerName" name="cust" placeholder="Cliente" required />
          <input [(ngModel)]="newQuote.description" name="desc" placeholder="Descripción" required />
          <input [(ngModel)]="newQuote.quantity" name="qty" type="number" min="1" placeholder="Cant." required />
          <input [(ngModel)]="newQuote.unitPrice" name="price" type="number" step="0.01" placeholder="Precio" required />
          <select [(ngModel)]="newQuote.taxCode" name="tax">
            @for (t of taxes(); track t.code) {
              <option [value]="t.code">{{ t.name }} ({{ t.rate * 100 }}%)</option>
            }
          </select>
          <button type="submit">Crear cotización</button>
        </form>
        <table>
          <thead><tr><th>Número</th><th>Cliente</th><th>Total</th><th>Estado</th><th>Acciones</th></tr></thead>
          <tbody>
            @for (q of quotes(); track q.id) {
              <tr>
                <td>{{ q.number }}</td>
                <td>{{ q.customerName }}</td>
                <td>{{ q.total | number: '1.2-2' }} {{ q.currency }}</td>
                <td>{{ q.status }}</td>
                <td>
                  @if (q.status === 'Draft') {
                    <button (click)="quoteAction(q, 'send')">Enviar</button>
                  }
                  @if (q.status === 'Sent') {
                    <button (click)="quoteAction(q, 'accept')">Aceptar</button>
                    <button (click)="quoteAction(q, 'reject')">Rechazar</button>
                  }
                  @if (q.status === 'Accepted') {
                    <button (click)="convertQuote(q)">→ Pedido</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Pedidos') {
        <table>
          <thead><tr><th>Número</th><th>Cliente</th><th>Total</th><th>Estado</th><th>Acciones</th></tr></thead>
          <tbody>
            @for (o of orders(); track o.id) {
              <tr>
                <td>{{ o.number }}</td>
                <td>{{ o.customerName }}</td>
                <td>{{ o.total | number: '1.2-2' }}</td>
                <td>{{ o.status }}</td>
                <td>
                  @if (o.status === 'Draft') {
                    <button (click)="orderAction(o, 'confirm')">Confirmar</button>
                  }
                  @if (o.status === 'Confirmed') {
                    <button (click)="invoiceOrder(o, 'Factura')">Factura</button>
                    <button (click)="invoiceOrder(o, 'Boleta')">Boleta</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Comprobantes') {
        <table>
          <thead><tr><th>Número</th><th>Tipo</th><th>Cliente</th><th>Neto</th><th>Impuesto</th><th>Total</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (i of invoices(); track i.id) {
              <tr>
                <td>{{ i.number || '—' }}</td>
                <td>{{ i.documentType }}</td>
                <td>{{ i.customerName }}</td>
                <td>{{ i.subtotal | number: '1.2-2' }}</td>
                <td>{{ i.taxAmount | number: '1.2-2' }}</td>
                <td>{{ i.total | number: '1.2-2' }}</td>
                <td>{{ i.status }}</td>
                <td>
                  @if (i.status === 'Draft') {
                    <button (click)="issue(i)">Emitir</button>
                  }
                  @if (i.status === 'Issued') {
                    <button (click)="voidInvoice(i)">Anular</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }
    </section>
  `,
})
export class Sales implements OnInit {
  private readonly http = inject(HttpClient);
  readonly tabs = ['Cotizaciones', 'Pedidos', 'Comprobantes'];
  readonly tab = signal('Cotizaciones');
  readonly quotes = signal<Quote[]>([]);
  readonly orders = signal<SalesOrder[]>([]);
  readonly invoices = signal<Invoice[]>([]);
  readonly taxes = signal<TaxRule[]>([]);
  newQuote = { customerName: '', description: '', quantity: 1, unitPrice: 0, taxCode: 'GRAVADA' };

  ngOnInit(): void {
    this.load();
    this.http.get<TaxRule[]>('/sales/api/sales/taxes').subscribe((t) => this.taxes.set(t));
  }

  load(): void {
    this.http.get<Quote[]>('/sales/api/quotes').subscribe((q) => this.quotes.set(q));
    this.http.get<SalesOrder[]>('/sales/api/salesorders').subscribe((o) => this.orders.set(o));
    this.http.get<Invoice[]>('/sales/api/invoices').subscribe((i) => this.invoices.set(i));
  }

  createQuote(): void {
    const body = {
      customerName: this.newQuote.customerName,
      currency: 'PEN',
      lines: [{
        description: this.newQuote.description,
        quantity: this.newQuote.quantity,
        unitPrice: this.newQuote.unitPrice,
        taxCode: this.newQuote.taxCode,
      }],
    };
    this.http.post<Quote>('/sales/api/quotes', body).subscribe(() => {
      this.newQuote = { customerName: '', description: '', quantity: 1, unitPrice: 0, taxCode: 'GRAVADA' };
      this.load();
    });
  }

  quoteAction(q: Quote, action: string): void {
    this.http.post(`/sales/api/quotes/${q.id}/${action}`, {}).subscribe(() => this.load());
  }

  convertQuote(q: Quote): void {
    this.http.post(`/sales/api/quotes/${q.id}/convert`, {}).subscribe(() => {
      this.tab.set('Pedidos');
      this.load();
    });
  }

  orderAction(o: SalesOrder, action: string): void {
    this.http.post(`/sales/api/salesorders/${o.id}/${action}`, {}).subscribe(() => this.load());
  }

  invoiceOrder(o: SalesOrder, documentType: string): void {
    this.http.post(`/sales/api/salesorders/${o.id}/invoice?documentType=${documentType}`, {}).subscribe(() => {
      this.tab.set('Comprobantes');
      this.load();
    });
  }

  issue(i: Invoice): void {
    this.http.post(`/sales/api/invoices/${i.id}/issue`, {}).subscribe(() => this.load());
  }

  voidInvoice(i: Invoice): void {
    this.http.post(`/sales/api/invoices/${i.id}/void`, {}).subscribe(() => this.load());
  }
}
