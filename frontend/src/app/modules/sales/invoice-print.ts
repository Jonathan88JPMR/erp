import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe, DatePipe, UpperCasePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';

interface InvoiceLine {
  description: string;
  quantity: number;
  unitPrice: number;
  taxName: string;
  taxRate: number;
  netAmount: number;
  taxAmount: number;
}
interface InvoiceDetail {
  id: string;
  number: string;
  documentType: string;
  customerName: string;
  customerTaxId: string;
  currency: string;
  taxName: string;
  subtotal: number;
  taxAmount: number;
  total: number;
  status: string;
  issuedAtUtc?: string;
  sunatStatus?: string;
  lines: InvoiceLine[];
}

@Component({
  selector: 'app-invoice-print',
  imports: [DecimalPipe, DatePipe, UpperCasePipe],
  template: `
    @if (invoice(); as i) {
      <article class="doc">
        <header class="doc-header">
          <div>
            <h1>{{ companyName }}</h1>
            <p>RUC: {{ companyRuc }}</p>
          </div>
          <div class="doc-box">
            <strong>{{ i.documentType | uppercase }}</strong>
            <span>{{ i.number }}</span>
            <small>Emitida: {{ i.issuedAtUtc | date: 'dd/MM/yyyy' }}</small>
          </div>
        </header>

        <section class="doc-customer">
          <div><strong>Cliente:</strong> {{ i.customerName }}</div>
          <div><strong>Doc.:</strong> {{ i.customerTaxId || '—' }}</div>
          <div><strong>Moneda:</strong> {{ i.currency }}</div>
        </section>

        <table class="doc-lines">
          <thead>
            <tr><th>Descripción</th><th class="num">Cant.</th><th class="num">P. Unit.</th><th class="num">Importe</th></tr>
          </thead>
          <tbody>
            @for (l of i.lines; track l.description) {
              <tr>
                <td>{{ l.description }}</td>
                <td class="num">{{ l.quantity | number: '1.0-2' }}</td>
                <td class="num">{{ l.unitPrice | number: '1.2-2' }}</td>
                <td class="num">{{ l.netAmount + l.taxAmount | number: '1.2-2' }}</td>
              </tr>
            }
          </tbody>
        </table>

        <footer class="doc-totals">
          <div><span>Op. gravada/inafecta:</span><b>{{ i.subtotal | number: '1.2-2' }} {{ i.currency }}</b></div>
          <div><span>{{ i.taxName }}:</span><b>{{ i.taxAmount | number: '1.2-2' }} {{ i.currency }}</b></div>
          <div class="grand"><span>Total:</span><b>{{ i.total | number: '1.2-2' }} {{ i.currency }}</b></div>
        </footer>

        @if (i.status === 'Void') {
          <p class="void-stamp">ANULADO</p>
        }
        <p class="doc-note">Representación impresa del comprobante electrónico{{ i.sunatStatus ? ' — SUNAT: ' + i.sunatStatus : '' }}.</p>
      </article>

      <div class="actions">
        <button (click)="print()">Imprimir / Guardar PDF</button>
        <button (click)="close()">Cerrar</button>
      </div>
    } @else {
      <p class="loading">Cargando comprobante…</p>
    }
  `,
  styles: `
    :host { display: block; background: #f1f5f9; min-height: 100vh; padding: 2rem; font-family: Arial, sans-serif; }
    .doc { max-width: 800px; margin: 0 auto; background: #fff; padding: 2.5rem; box-shadow: 0 1px 4px rgb(0 0 0 / 15%); position: relative; }
    .doc-header { display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 1.5rem; }
    .doc-header h1 { font-size: 1.4rem; margin: 0 0 0.25rem; }
    .doc-header p { margin: 0; color: #475569; }
    .doc-box { border: 2px solid #0f172a; border-radius: 0.5rem; padding: 0.75rem 1.25rem; text-align: center; display: flex; flex-direction: column; gap: 0.25rem; }
    .doc-box strong { letter-spacing: 0.1em; }
    .doc-box span { font-size: 1.2rem; font-weight: 700; }
    .doc-customer { border-top: 1px solid #e2e8f0; border-bottom: 1px solid #e2e8f0; padding: 0.75rem 0; margin-bottom: 1rem; display: flex; gap: 2rem; flex-wrap: wrap; }
    .doc-lines { width: 100%; border-collapse: collapse; margin-bottom: 1rem; }
    .doc-lines th { border-bottom: 2px solid #0f172a; padding: 0.5rem; text-align: left; font-size: 0.85rem; }
    .doc-lines td { padding: 0.5rem; border-bottom: 1px solid #e2e8f0; }
    .num { text-align: right; }
    .doc-totals { margin-left: auto; width: 280px; }
    .doc-totals div { display: flex; justify-content: space-between; padding: 0.25rem 0; }
    .doc-totals .grand { border-top: 2px solid #0f172a; font-size: 1.15rem; padding-top: 0.5rem; }
    .void-stamp { position: absolute; top: 45%; left: 50%; transform: translate(-50%, -50%) rotate(-20deg); font-size: 4rem; color: rgb(220 38 38 / 30%); font-weight: 800; border: 6px solid rgb(220 38 38 / 30%); padding: 0.25rem 1.5rem; border-radius: 0.5rem; }
    .doc-note { margin-top: 1.5rem; font-size: 0.8rem; color: #64748b; }
    .actions { max-width: 800px; margin: 1rem auto 0; display: flex; gap: 0.75rem; }
    .actions button { padding: 0.6rem 1.25rem; border: 1px solid #cbd5e1; border-radius: 0.4rem; cursor: pointer; background: #fff; }
    .actions button:first-child { background: #3b82f6; color: #fff; border-color: #3b82f6; }
    .loading { text-align: center; color: #64748b; }
    @media print {
      :host { background: #fff; padding: 0; }
      .doc { box-shadow: none; max-width: none; }
      .actions { display: none; }
    }
  `,
})
export class InvoicePrint implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly route = inject(ActivatedRoute);
  protected readonly invoice = signal<InvoiceDetail | null>(null);
  protected readonly companyName = 'Inmobiliaria Demo S.A.C.';
  protected readonly companyRuc = '20100000001';

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    this.http.get<InvoiceDetail>(`/sales/api/invoices/${id}`)
      .subscribe((i) => this.invoice.set(i));
  }

  print(): void {
    window.print();
  }

  close(): void {
    window.close();
  }
}
