import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

interface Product { id: string; sku: string; name: string; unitPrice: number; }
interface Warehouse { id: string; name: string; address: string; }
interface StockItem { id: string; quantity: number; product?: Product; warehouse?: Warehouse; }
interface Bom {
  id: string; productId: string; lines: { componentProductId: string; quantity: number }[];
}
interface ProductionOrder {
  id: string; number: string; productId: string; quantity: number; status: string;
}
interface PurchaseOrder {
  id: string; number: string; supplierName: string; status: string;
  totalAmount?: number; lines: { productId: string; quantity: number; unitPrice: number }[];
}
interface WarehouseTransfer {
  id: string; number: string; fromWarehouseId: string; toWarehouseId: string;
  status: string; notes?: string;
  lines: { productId: string; quantity: number; unitCost?: number }[];
}

@Component({
  selector: 'app-logistics',
  imports: [FormsModule, DecimalPipe],
  template: `
    <section class="module-page">
      <h2>Logística</h2>

      <div class="tabs">
        @for (t of tabs; track t) {
          <button [class.active]="tab() === t" (click)="tab.set(t)">{{ t }}</button>
        }
      </div>

      @if (tab() === 'Productos') {
        <form class="inline-form" (ngSubmit)="createProduct()">
          <input [(ngModel)]="newProduct.sku" name="sku" placeholder="SKU" required />
          <input [(ngModel)]="newProduct.name" name="name" placeholder="Nombre" required />
          <input [(ngModel)]="newProduct.unitPrice" name="price" type="number" step="0.01" placeholder="Precio" />
          <button type="submit">Agregar</button>
        </form>
        <table>
          <thead><tr><th>SKU</th><th>Nombre</th><th>Precio</th></tr></thead>
          <tbody>
            @for (p of products(); track p.id) {
              <tr><td>{{ p.sku }}</td><td>{{ p.name }}</td><td>{{ p.unitPrice | number }}</td></tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Almacenes y Stock') {
        <form class="inline-form" (ngSubmit)="createWarehouse()">
          <input [(ngModel)]="newWarehouse.name" name="wname" placeholder="Nombre almacén" required />
          <input [(ngModel)]="newWarehouse.address" name="waddr" placeholder="Dirección" />
          <button type="submit">Agregar almacén</button>
        </form>
        <table>
          <thead><tr><th>Producto</th><th>Almacén</th><th>Stock</th></tr></thead>
          <tbody>
            @for (s of stock(); track s.id) {
              <tr>
                <td>{{ s.product?.name }}</td>
                <td>{{ s.warehouse?.name }}</td>
                <td>{{ s.quantity | number }}</td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Compras') {
        <form class="inline-form" (ngSubmit)="createPO()">
          <input [(ngModel)]="newPO.supplier" name="supplier" placeholder="Proveedor" required />
          <select [(ngModel)]="newPO.productId" name="product">
            <option value="">Producto…</option>
            @for (p of products(); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="newPO.quantity" name="qty" type="number" placeholder="Cant." />
          <input [(ngModel)]="newPO.price" name="pprice" type="number" step="0.01" placeholder="P. unit." />
          <button type="submit">Crear OC</button>
        </form>
        <table>
          <thead><tr><th>N°</th><th>Proveedor</th><th>Estado</th><th>Líneas</th><th></th></tr></thead>
          <tbody>
            @for (po of purchaseOrders(); track po.id) {
              <tr>
                <td>{{ po.number }}</td>
                <td>{{ po.supplierName }}</td>
                <td><span class="badge">{{ po.status }}</span></td>
                <td>{{ po.lines.length }}</td>
                <td>
                  @if (po.status === 'Draft') {
                    <button (click)="sendPo(po)">Enviar a aprobación</button>
                  }
                  @if (po.status === 'Ordered') {
                    <select [(ngModel)]="receiveWarehouse[po.id]" [name]="'wh' + po.id">
                      <option value="">Almacén…</option>
                      @for (w of warehouses(); track w.id) {
                        <option [value]="w.id">{{ w.name }}</option>
                      }
                    </select>
                    <button class="recv" (click)="receive(po)">Recibir</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }
      @if (tab() === 'Transferencias') {
        <form class="inline-form" (ngSubmit)="createTransfer()">
          <select [(ngModel)]="newTransfer.fromWarehouseId" name="tfrom" required>
            <option value="">Almacén origen…</option>
            @for (w of warehouses(); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <select [(ngModel)]="newTransfer.toWarehouseId" name="tto" required>
            <option value="">Almacén destino…</option>
            @for (w of warehouses(); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <select [(ngModel)]="newTransfer.productId" name="tprod" required>
            <option value="">Producto…</option>
            @for (p of products(); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="newTransfer.quantity" name="tqty" type="number" min="0.01" step="0.01" placeholder="Cant." required />
          <button type="submit">Crear transferencia</button>
        </form>
        <table>
          <thead><tr><th>N°</th><th>Origen</th><th>Destino</th><th>Líneas</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (t of transfers(); track t.id) {
              <tr>
                <td>{{ t.number }}</td>
                <td>{{ warehouseName(t.fromWarehouseId) }}</td>
                <td>{{ warehouseName(t.toWarehouseId) }}</td>
                <td>{{ t.lines.length }}</td>
                <td><span class="badge">{{ t.status }}</span></td>
                <td>
                  @if (t.status === 'Draft') {
                    <button (click)="dispatchTransfer(t)">Despachar</button>
                    <button class="cancel" (click)="cancelTransfer(t)">Anular</button>
                  }
                  @if (t.status === 'InTransit') {
                    <button class="recv" (click)="receiveTransfer(t)">Recibir</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Producción') {
        <form class="inline-form" (ngSubmit)="createBom()">
          <select [(ngModel)]="newBom.productId" name="bomp" required>
            <option value="">Producto terminado…</option>
            @for (p of products(); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <select [(ngModel)]="newBom.componentId" name="bomc" required>
            <option value="">Componente…</option>
            @for (p of products(); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="newBom.qty" name="bomq" type="number" step="0.01" placeholder="Cant./unidad" required />
          <button type="submit">Crear BOM</button>
        </form>
        <form class="inline-form" (ngSubmit)="createOrder()">
          <select [(ngModel)]="newOrder.productId" name="op" required>
            <option value="">Producto…</option>
            @for (p of products(); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="newOrder.quantity" name="oq" type="number" min="1" placeholder="Cantidad" required />
          <select [(ngModel)]="newOrder.warehouseId" name="ow" required>
            <option value="">Almacén…</option>
            @for (w of warehouses(); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <button type="submit">Orden de producción</button>
        </form>
        <table>
          <thead><tr><th>Número</th><th>Producto</th><th>Cantidad</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (o of productionOrders(); track o.id) {
              <tr>
                <td>{{ o.number }}</td>
                <td>{{ productName(o.productId) }}</td>
                <td>{{ o.quantity }}</td>
                <td><span class="badge">{{ o.status }}</span></td>
                <td>
                  @if (o.status === 'Planned') {
                    <button (click)="completeOrder(o)">Completar</button>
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
    .tabs { display: flex; gap: 0.5rem; margin-bottom: 1rem; }
    .tabs button { padding: 0.5rem 1rem; border: 1px solid #cbd5e1; background: #fff; border-radius: 0.4rem; cursor: pointer; }
    .tabs button.active { background: #3b82f6; color: #fff; border-color: #3b82f6; }
    .inline-form { display: flex; gap: 0.5rem; margin-bottom: 1rem; flex-wrap: wrap; }
    input, select { padding: 0.5rem; border: 1px solid #cbd5e1; border-radius: 0.35rem; }
    table { width: 100%; border-collapse: collapse; background: #fff; }
    th, td { padding: 0.6rem 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; font-size: 0.9rem; }
    .badge { background: #e0e7ff; color: #3730a3; padding: 0.15rem 0.5rem; border-radius: 1rem; font-size: 0.75rem; }
    .recv { background: #059669; color: #fff; border: none; padding: 0.35rem 0.6rem; border-radius: 0.3rem; cursor: pointer; margin-left: 0.4rem; }
    .cancel { background: #dc2626; color: #fff; border: none; padding: 0.35rem 0.6rem; border-radius: 0.3rem; cursor: pointer; margin-left: 0.4rem; }
    button[type='submit'] { background: #3b82f6; color: #fff; border: none; padding: 0.5rem 1rem; border-radius: 0.35rem; cursor: pointer; }
  `,
})
export class Logistics implements OnInit {
  private readonly http = inject(HttpClient);

  protected readonly tabs = ['Productos', 'Almacenes y Stock', 'Compras', 'Transferencias', 'Producción'];
  protected readonly tab = signal('Productos');
  protected readonly products = signal<Product[]>([]);
  protected readonly warehouses = signal<Warehouse[]>([]);
  protected readonly stock = signal<StockItem[]>([]);
  protected readonly purchaseOrders = signal<PurchaseOrder[]>([]);
  protected readonly transfers = signal<WarehouseTransfer[]>([]);
  protected newTransfer = { fromWarehouseId: '', toWarehouseId: '', productId: '', quantity: 1 };
  protected receiveWarehouse: Record<string, string> = {};

  protected newProduct = { sku: '', name: '', unitPrice: 0 };
  protected newWarehouse = { name: '', address: '' };
  protected newPO = { supplier: '', productId: '', quantity: 1, price: 0 };

  ngOnInit(): void {
    this.loadAll();
  }

  protected readonly productionOrders = signal<ProductionOrder[]>([]);
  protected newBom = { productId: '', componentId: '', qty: 1 };
  protected newOrder = { productId: '', quantity: 1, warehouseId: '' };

  private loadAll(): void {
    this.http.get<Product[]>('/logistics/api/products').subscribe((x) => this.products.set(x));
    this.http.get<Warehouse[]>('/logistics/api/warehouses').subscribe((x) => this.warehouses.set(x));
    this.http.get<StockItem[]>('/logistics/api/stock').subscribe((x) => this.stock.set(x));
    this.http.get<PurchaseOrder[]>('/logistics/api/purchaseorders').subscribe((x) => this.purchaseOrders.set(x));
    this.http.get<WarehouseTransfer[]>('/logistics/api/transfers').subscribe((x) => this.transfers.set(x));
  }

  protected warehouseName(id: string): string {
    return this.warehouses().find((w) => w.id === id)?.name ?? id.slice(0, 8);
  }

  protected createTransfer(): void {
    const t = this.newTransfer;
    if (!t.fromWarehouseId || !t.toWarehouseId || !t.productId) return;
    this.http
      .post<WarehouseTransfer>('/logistics/api/transfers', {
        fromWarehouseId: t.fromWarehouseId,
        toWarehouseId: t.toWarehouseId,
        lines: [{ productId: t.productId, quantity: t.quantity }],
      })
      .subscribe((x) => {
        this.transfers.update((l) => [x, ...l]);
        this.newTransfer = { fromWarehouseId: '', toWarehouseId: '', productId: '', quantity: 1 };
      });
  }

  protected dispatchTransfer(t: WarehouseTransfer): void {
    this.http.post(`/logistics/api/transfers/${t.id}/dispatch`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error al despachar') });
  }

  protected receiveTransfer(t: WarehouseTransfer): void {
    this.http.post(`/logistics/api/transfers/${t.id}/receive`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error al recibir') });
  }

  protected cancelTransfer(t: WarehouseTransfer): void {
    this.http.post(`/logistics/api/transfers/${t.id}/cancel`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error al anular') });
  }

  protected createProduct(): void {
    this.http.post<Product>('/logistics/api/products', this.newProduct).subscribe((p) => {
      this.products.update((l) => [...l, p]);
      this.newProduct = { sku: '', name: '', unitPrice: 0 };
    });
  }

  protected createWarehouse(): void {
    this.http.post<Warehouse>('/logistics/api/warehouses', this.newWarehouse).subscribe((w) => {
      this.warehouses.update((l) => [...l, w]);
      this.newWarehouse = { name: '', address: '' };
    });
  }

  protected createPO(): void {
    if (!this.newPO.productId) return;
    this.http
      .post<PurchaseOrder>('/logistics/api/purchaseorders', {
        supplierName: this.newPO.supplier,
        lines: [{ productId: this.newPO.productId, quantity: this.newPO.quantity, unitPrice: this.newPO.price }],
      })
      .subscribe((po) => {
        this.purchaseOrders.update((l) => [po, ...l]);
        this.newPO = { supplier: '', productId: '', quantity: 1, price: 0 };
      });
  }

  protected productName(id: string): string {
    return this.products().find((p) => p.id === id)?.name ?? id.slice(0, 8);
  }

  protected createBom(): void {
    const body = {
      productId: this.newBom.productId,
      lines: [{ componentProductId: this.newBom.componentId, quantity: this.newBom.qty }],
    };
    this.http.post('/logistics/api/production/boms', body).subscribe(() => {
      this.newBom = { productId: '', componentId: '', qty: 1 };
    });
  }

  protected createOrder(): void {
    this.http.post('/logistics/api/production/orders', this.newOrder).subscribe(() => {
      this.newOrder = { productId: '', quantity: 1, warehouseId: '' };
      this.loadAll();
    });
  }

  protected completeOrder(o: ProductionOrder): void {
    this.http.post(`/logistics/api/production/orders/${o.id}/complete`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error al completar') });
  }

  protected sendPo(po: PurchaseOrder): void {
    this.http
      .post(`/logistics/api/purchaseorders/${po.id}/send`, {})
      .subscribe(() => this.loadAll());
  }

  protected receive(po: PurchaseOrder): void {
    const warehouseId = this.receiveWarehouse[po.id];
    if (!warehouseId) return;
    this.http
      .post(`/logistics/api/purchaseorders/${po.id}/receive`, { warehouseId })
      .subscribe(() => this.loadAll());
  }
}
