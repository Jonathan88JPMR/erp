import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Pager, Pagers } from '../../shared/pager';
import { TenantService } from '../../core/tenant.service';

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
interface ElectronicDoc {
  id: string;
  invoiceId: string;
  invoiceNumber: string;
  documentType: string;
  customerName: string;
  provider: string;
  status: string;
  responseCode: string;
  responseDescription: string;
  ticket?: string;
  sentAtUtc?: string;
}
interface Product {
  id: string;
  sku: string;
  name: string;
  unitPrice: number;
}
interface PosLine {
  productId?: string;
  description: string;
  quantity: number;
  unitPrice: number;
  taxCode: string;
}

@Component({
  selector: 'app-sales',
  imports: [FormsModule, DecimalPipe, DatePipe, Pager],
  template: `
    <section class="module-page">
      <h2>Ventas</h2>

      <div class="tabs">
        @for (t of tabs(); track t) {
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
            @for (t of pg.slice('taxes', taxes()); track t.code) {
              <option [value]="t.code">{{ t.name }} ({{ t.rate * 100 }}%)</option>
            }
          </select>
          <button type="submit">Crear cotización</button>
        </form>
        <table>
          <thead><tr><th>Número</th><th>Cliente</th><th>Total</th><th>Estado</th><th>Acciones</th></tr></thead>
          <tbody>
            @for (q of pg.slice('quotes', quotes()); track q.id) {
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
        <erp-pager [pg]="pg" key="quotes" [total]="quotes().length" />
      }

      @if (tab() === 'Pedidos') {
        <table>
          <thead><tr><th>Número</th><th>Cliente</th><th>Total</th><th>Estado</th><th>Acciones</th></tr></thead>
          <tbody>
            @for (o of pg.slice('orders', orders()); track o.id) {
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
        <erp-pager [pg]="pg" key="orders" [total]="orders().length" />
      }

      @if (tab() === 'Comprobantes') {
        <table>
          <thead><tr><th>Número</th><th>Tipo</th><th>Cliente</th><th>Neto</th><th>Impuesto</th><th>Total</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (i of pg.slice('invoices', invoices()); track i.id) {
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
                    <button (click)="printInvoice(i)">Imprimir</button>
                    @if (i.documentType !== 'NotaCredito') {
                      <button (click)="creditNote(i)">N. Crédito</button>
                    }
                    <button class="btn-del" (click)="voidInvoice(i)">Anular</button>
                  }
                  @if (i.status === 'Void') {
                    <button (click)="printInvoice(i)">Imprimir</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="invoices" [total]="invoices().length" />
      }

      @if (tab() === 'SUNAT') {
        <h3>Pendientes de envío</h3>
        <p class="hint">Comprobantes emitidos aún no enviados a SUNAT/OSE.</p>
        <table>
          <thead><tr><th>Número</th><th>Tipo</th><th>Cliente</th><th>Total</th><th></th></tr></thead>
          <tbody>
            @for (i of pendingSunat(); track i.id) {
              <tr>
                <td>{{ i.number }}</td>
                <td>{{ i.documentType }}</td>
                <td>{{ i.customerName }}</td>
                <td>{{ i.total | number: '1.2-2' }}</td>
                <td><button class="btn-ok" (click)="sendToSunat(i)">Enviar a SUNAT</button></td>
              </tr>
            }
            @empty {
              <tr><td colspan="5"><span class="empty">Sin pendientes</span></td></tr>
            }
          </tbody>
        </table>

        <h3>Documentos electrónicos</h3>
        <table>
          <thead><tr><th>Comprobante</th><th>Tipo</th><th>Cliente</th><th>Proveedor</th><th>Estado</th><th>Respuesta</th><th>Enviado</th><th></th></tr></thead>
          <tbody>
            @for (d of pg.slice('edocs', electronicDocs()); track d.id) {
              <tr>
                <td>{{ d.invoiceNumber }}</td>
                <td>{{ d.documentType }}</td>
                <td>{{ d.customerName }}</td>
                <td><span class="badge">{{ d.provider }}</span></td>
                <td>
                  <span class="badge" [class.ok]="d.status === 'Accepted'" [class.del]="d.status === 'Rejected' || d.status === 'Error'">{{ d.status }}</span>
                </td>
                <td>{{ d.responseCode }} {{ d.responseDescription }}</td>
                <td>{{ d.sentAtUtc | date: 'dd/MM/yy HH:mm' }}</td>
                <td>
                  <button (click)="downloadXml(d)">XML</button>
                  @if (d.status !== 'Accepted') {
                    <button (click)="sendToSunat({ id: d.invoiceId })">Reenviar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="edocs" [total]="electronicDocs().length" />

        <h3>Libro electrónico PLE 14.01 (Registro de Ventas)</h3>
        <form class="inline-form" (ngSubmit)="downloadPle()">
          <input [(ngModel)]="plePeriod" name="plep" type="month" required />
          <button type="submit">Descargar PLE ventas</button>
        </form>
      }

      @if (tab() === 'POS') {
        <form class="inline-form" (ngSubmit)="addPosLine()">
          <select [(ngModel)]="posProductId" name="pprod" (change)="posProductChanged()">
            <option value="">— producto —</option>
            @for (p of pg.slice('products', products()); track p.id) {
              <option [value]="p.id">{{ p.sku }} · {{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="posLine.description" name="pdesc" placeholder="Descripción" required />
          <input [(ngModel)]="posLine.quantity" name="pqty" type="number" min="1" step="1" placeholder="Cant." style="width:80px" required />
          <input [(ngModel)]="posLine.unitPrice" name="pprice" type="number" min="0" step="0.01" placeholder="Precio" style="width:110px" required />
          <select [(ngModel)]="posLine.taxCode" name="ptax">
            @for (t of pg.slice('taxes', taxes()); track t.code) {
              <option [value]="t.code">{{ t.name }}</option>
            }
          </select>
          <button type="submit">Agregar</button>
        </form>

        @if (posLines().length > 0) {
          <table>
            <thead><tr><th>Descripción</th><th class="num">Cant.</th><th class="num">P. Unit.</th><th class="num">Total</th><th></th></tr></thead>
            <tbody>
              @for (l of pg.slice('posLines', posLines()); track l.description; let ix = $index) {
                <tr>
                  <td>{{ l.description }}</td>
                  <td class="num">{{ l.quantity }}</td>
                  <td class="num">{{ l.unitPrice | number: '1.2-2' }}</td>
                  <td class="num">{{ l.quantity * l.unitPrice | number: '1.2-2' }}</td>
                  <td><button class="btn-del" (click)="removePosLine(ix)">Quitar</button></td>
                </tr>
              }
              <tr>
                <td colspan="3"><strong>Total</strong></td>
                <td class="num"><strong>{{ posTotal() | number: '1.2-2' }}</strong></td>
                <td></td>
              </tr>
            </tbody>
          </table>
        <erp-pager [pg]="pg" key="posLines" [total]="posLines().length" />

          <form class="inline-form" (ngSubmit)="checkout()">
            <input [(ngModel)]="posCustomer" name="pcust" placeholder="Cliente (opcional)" />
            <select [(ngModel)]="posDocType" name="pdoc">
              <option>Boleta</option>
              <option>Factura</option>
            </select>
            <button type="submit">Cobrar y emitir</button>
          </form>
        }
      }
    </section>
  `,
})
export class Sales implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly pg = new Pagers();
  private readonly tenant = inject(TenantService);
  readonly tabs = computed(() => {
    const t = ['Cotizaciones', 'Pedidos', 'Comprobantes', 'SUNAT'];
    if (this.tenant.isModuleEnabled('pos')) t.push('POS');
    return t;
  });
  readonly tab = signal('Cotizaciones');
  readonly quotes = signal<Quote[]>([]);
  readonly orders = signal<SalesOrder[]>([]);
  readonly invoices = signal<Invoice[]>([]);
  readonly taxes = signal<TaxRule[]>([]);
  readonly products = signal<Product[]>([]);
  readonly posLines = signal<PosLine[]>([]);
  readonly electronicDocs = signal<ElectronicDoc[]>([]);

  /** Facturas emitidas cuyo documento electrónico aún no está aceptado. */
  readonly pendingSunat = computed(() => {
    const accepted = new Set(
      this.electronicDocs().filter((d) => d.status === 'Accepted').map((d) => d.invoiceId));
    return this.invoices().filter((i) => i.status === 'Issued' && !accepted.has(i.id));
  });
  posProductId = '';
  posLine: PosLine = { description: '', quantity: 1, unitPrice: 0, taxCode: 'GRAVADA' };
  posCustomer = '';
  posDocType = 'Boleta';
  newQuote = { customerName: '', description: '', quantity: 1, unitPrice: 0, taxCode: 'GRAVADA' };

  ngOnInit(): void {
    this.load();
    this.http.get<TaxRule[]>('/sales/api/sales/taxes').subscribe((t) => this.taxes.set(t));
    this.http.get<Product[]>('/logistics/api/products').subscribe((p) => this.products.set(p));
  }

  load(): void {
    this.http.get<Quote[]>('/sales/api/quotes').subscribe((q) => this.quotes.set(q));
    this.http.get<SalesOrder[]>('/sales/api/salesorders').subscribe((o) => this.orders.set(o));
    this.http.get<Invoice[]>('/sales/api/invoices').subscribe((i) => this.invoices.set(i));
    this.http.get<ElectronicDoc[]>('/sales/api/einvoicing').subscribe((d) => this.electronicDocs.set(d));
  }

  sendToSunat(i: { id: string }): void {
    this.http.post(`/sales/api/einvoicing/${i.id}/send`, {}).subscribe({
      next: () => this.load(),
      error: (e) => alert(e.error?.error ?? 'Error al enviar a SUNAT'),
    });
  }

  plePeriod = new Date().toISOString().slice(0, 7);

  downloadPle(): void {
    this.http.get(`/sales/api/reports/ple/sales?period=${this.plePeriod}`, { responseType: 'text' })
      .subscribe((txt) => {
        const url = URL.createObjectURL(new Blob([txt], { type: 'text/plain' }));
        const a = document.createElement('a');
        a.href = url;
        a.download = `PLE-ventas-${this.plePeriod}.txt`;
        a.click();
        URL.revokeObjectURL(url);
      });
  }

  downloadXml(d: ElectronicDoc): void {
    this.http.get(`/sales/api/einvoicing/${d.invoiceId}/xml`, { responseType: 'text' })
      .subscribe((xml) => {
        const url = URL.createObjectURL(new Blob([xml], { type: 'application/xml' }));
        const a = document.createElement('a');
        a.href = url;
        a.download = `${d.invoiceNumber || 'documento'}.xml`;
        a.click();
        URL.revokeObjectURL(url);
      });
  }

  posProductChanged(): void {
    const p = this.products().find((x) => x.id === this.posProductId);
    if (p) {
      this.posLine.description = p.name;
      this.posLine.unitPrice = p.unitPrice;
    }
  }

  addPosLine(): void {
    this.posLines.update((l) => [...l, { ...this.posLine, productId: this.posProductId || undefined }]);
    this.posProductId = '';
    this.posLine = { description: '', quantity: 1, unitPrice: 0, taxCode: 'GRAVADA' };
  }

  removePosLine(ix: number): void {
    this.posLines.update((l) => l.filter((_, i) => i !== ix));
  }

  posTotal(): number {
    return this.posLines().reduce((s, l) => s + l.quantity * l.unitPrice, 0);
  }

  checkout(): void {
    this.http.post<Invoice>('/sales/api/pos/checkout', {
      customerName: this.posCustomer,
      documentType: this.posDocType,
      currency: 'PEN',
      lines: this.posLines(),
    }).subscribe({
      next: (inv) => {
        this.posLines.set([]);
        this.posCustomer = '';
        this.tab.set('Comprobantes');
        this.load();
        alert(`Comprobante emitido: ${inv.number}`);
      },
      error: (e) => alert(e.error?.error ?? 'Error al cobrar'),
    });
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

  printInvoice(i: Invoice): void {
    window.open(`/ventas/documento/${i.id}`, '_blank');
  }

  creditNote(i: Invoice): void {
    const reason = prompt(`Motivo de la nota de crédito para ${i.number}:`, 'Anulación de la operación');
    if (reason === null) return;
    this.http.post(`/sales/api/invoices/${i.id}/credit-note`, { reason }).subscribe({
      next: () => this.load(),
      error: (e) => alert(e.error?.error ?? 'Error al crear la nota de crédito'),
    });
  }
}
