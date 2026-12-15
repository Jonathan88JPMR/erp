import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Pager, Pagers } from '../../shared/pager';
import { TenantService } from '../../core/tenant.service';

interface Product { id: string; sku: string; name: string; unitPrice: number; }
interface Warehouse { id: string; name: string; address: string; }
interface StockItem { id: string; quantity: number; product?: Product; warehouse?: Warehouse; bin?: string; }
interface Location {
  id: string; warehouseId: string; warehouse?: { name: string };
  code: string; description?: string;
}
interface Asset {
  id: string; code: string; name: string; serialNo?: string;
  warehouseId?: string; warehouse?: { name: string }; status: string;
}
interface MaintenanceOrder {
  id: string; number: string; assetId: string; asset?: { code: string; name: string };
  type: string; description: string; scheduledAtUtc: string;
  technician?: string; cost: number; status: string;
}
interface QualityCheck {
  id: string; number: string; productId: string; product?: { name: string; sku: string };
  type: string; reference?: string; quantity: number;
  result: string; inspector?: string; notes?: string;
}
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
interface Supplier {
  id: string; name: string; taxId: string; contactName?: string;
  phone?: string; email?: string; currency: string; isActive: boolean;
}
interface DispatchGuide {
  id: string; number: string; guideType: string; recipientName: string; destinationAddress: string;
  status: string; vehiclePlate?: string; reference?: string; carrierName?: string;
  lines: { description: string; quantity: number }[];
}
interface StockMovement {
  id: string; type: string; quantity: number; unitCost?: number; reference: string; date: string;
}
interface PhysicalCount {
  id: string; number: string; warehouseId: string; warehouse?: { name: string };
  status: string; notes?: string;
  lines: { id: string; productId: string; product?: { name: string; sku: string };
    systemQuantity: number; countedQuantity: number; difference: number }[];
}
interface WarehouseTransfer {
  id: string; number: string; fromWarehouseId: string; toWarehouseId: string;
  status: string; notes?: string;
  lines: { productId: string; quantity: number; unitCost?: number }[];
}

@Component({
  selector: 'app-logistics',
  imports: [FormsModule, DecimalPipe, DatePipe, Pager],
  template: `
    <section class="module-page">
      <h2>Logística</h2>

      <div class="tabs">
        @for (t of tabs(); track t) {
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
            @for (p of pg.slice('products', products()); track p.id) {
              <tr><td>{{ p.sku }}</td><td>{{ p.name }}</td><td>{{ p.unitPrice | number }}</td></tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="products" [total]="products().length" />
      }

      @if (tab() === 'Almacenes y Stock') {
        <form class="inline-form" (ngSubmit)="createWarehouse()">
          <input [(ngModel)]="newWarehouse.name" name="wname" placeholder="Nombre almacén" required />
          <input [(ngModel)]="newWarehouse.address" name="waddr" placeholder="Dirección" />
          <button type="submit">Agregar almacén</button>
        </form>
        <form class="inline-form" (ngSubmit)="createMovement()">
          <select [(ngModel)]="newMovement.type" name="mvtype">
            <option value="In">Entrada</option><option value="Out">Salida</option>
          </select>
          <select [(ngModel)]="newMovement.productId" name="mvprod" required>
            <option value="">Producto…</option>
            @for (p of products(); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <select [(ngModel)]="newMovement.warehouseId" name="mvwh" required>
            <option value="">Almacén…</option>
            @for (w of warehouses(); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <input [(ngModel)]="newMovement.quantity" name="mvqty" type="number" min="0.01" step="0.01" placeholder="Cant." style="width:80px" required />
          <input [(ngModel)]="newMovement.unitCost" name="mvcost" type="number" min="0" step="0.01" placeholder="Costo" style="width:80px" />
          <input [(ngModel)]="newMovement.bin" name="mvbin" placeholder="Ubicación" list="bins" style="width:100px" />
          <input [(ngModel)]="newMovement.reference" name="mvref" placeholder="Referencia" style="width:110px" />
          <button type="submit">Ajuste de stock</button>
        </form>
        <datalist id="bins">
          @for (l of locations(); track l.id) {
            <option [value]="l.code"></option>
          }
        </datalist>
        <table>
          <thead><tr><th>Producto</th><th>Almacén</th><th>Ubicación</th><th>Stock</th></tr></thead>
          <tbody>
            @for (s of pg.slice('stock', stock()); track s.id) {
              <tr>
                <td>{{ s.product?.name }}</td>
                <td>{{ s.warehouse?.name }}</td>
                <td>{{ s.bin ?? '—' }}</td>
                <td>{{ s.quantity | number }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="stock" [total]="stock().length" />
      }

      @if (tab() === 'Ubicaciones') {
        <form class="inline-form" (ngSubmit)="createLocation()">
          <select [(ngModel)]="newLocation.warehouseId" name="lwh" required>
            <option value="">Almacén…</option>
            @for (w of warehouses(); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <input [(ngModel)]="newLocation.code" name="lcode" placeholder="Código (A-01-03)" required />
          <input [(ngModel)]="newLocation.description" name="ldesc" placeholder="Descripción" />
          <button type="submit">Agregar ubicación</button>
        </form>
        <table>
          <thead><tr><th>Almacén</th><th>Código</th><th>Descripción</th></tr></thead>
          <tbody>
            @for (l of pg.slice('locations', locations()); track l.id) {
              <tr>
                <td>{{ l.warehouse?.name }}</td>
                <td><span class="badge">{{ l.code }}</span></td>
                <td>{{ l.description }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="locations" [total]="locations().length" />
      }

      @if (tab() === 'Mantenimiento') {
        <h3>Activos</h3>
        <form class="inline-form" (ngSubmit)="createAsset()">
          <input [(ngModel)]="newAsset.code" name="acode" placeholder="Código" required style="width:90px" />
          <input [(ngModel)]="newAsset.name" name="aname" placeholder="Nombre del activo" required />
          <input [(ngModel)]="newAsset.serialNo" name="aser" placeholder="Serie" />
          <select [(ngModel)]="newAsset.warehouseId" name="awh">
            <option value="">Almacén…</option>
            @for (w of warehouses(); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <button type="submit">Agregar</button>
        </form>
        <table>
          <thead><tr><th>Código</th><th>Activo</th><th>Serie</th><th>Almacén</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (a of pg.slice('assets', assets()); track a.id) {
              <tr>
                <td>{{ a.code }}</td>
                <td>{{ a.name }}</td>
                <td>{{ a.serialNo }}</td>
                <td>{{ a.warehouse?.name }}</td>
                <td><span class="badge" [class.warn]="a.status === 'InMaintenance'">{{ a.status }}</span></td>
                <td>
                  <button (click)="newMaintOrder.assetId = a.id">Nueva orden</button>
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="assets" [total]="assets().length" />

        <h3>Órdenes de mantenimiento</h3>
        <form class="inline-form" (ngSubmit)="createMaintOrder()">
          <select [(ngModel)]="newMaintOrder.assetId" name="moasset" required>
            <option value="">Activo…</option>
            @for (a of assets(); track a.id) {
              <option [value]="a.id">{{ a.code }} — {{ a.name }}</option>
            }
          </select>
          <select [(ngModel)]="newMaintOrder.type" name="motype">
            <option>Preventivo</option><option>Correctivo</option>
          </select>
          <input [(ngModel)]="newMaintOrder.description" name="modesc" placeholder="Trabajo a realizar" required />
          <input [(ngModel)]="newMaintOrder.scheduledAtUtc" name="modate" type="date" required />
          <input [(ngModel)]="newMaintOrder.technician" name="motech" placeholder="Técnico" style="width:130px" />
          <button type="submit">Crear orden</button>
        </form>
        <table>
          <thead><tr><th>N°</th><th>Activo</th><th>Tipo</th><th>Descripción</th><th>Programada</th><th>Técnico</th><th class="num">Costo</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (o of pg.slice('maintOrders', maintOrders()); track o.id) {
              <tr>
                <td>{{ o.number }}</td>
                <td>{{ o.asset?.code }}</td>
                <td><span class="badge" [class.warn]="o.type === 'Correctivo'">{{ o.type }}</span></td>
                <td>{{ o.description }}</td>
                <td>{{ o.scheduledAtUtc | date: 'dd/MM/yyyy' }}</td>
                <td>{{ o.technician }}</td>
                <td class="num">{{ o.cost | number: '1.2-2' }}</td>
                <td><span class="badge" [class.ok]="o.status === 'Done'" [class.del]="o.status === 'Cancelled'">{{ o.status }}</span></td>
                <td>
                  @if (o.status === 'Open') {
                    <button (click)="startMaintOrder(o)">Iniciar</button>
                    <button class="btn-del" (click)="cancelMaintOrder(o)">Anular</button>
                  }
                  @if (o.status === 'InProgress') {
                    <button class="btn-ok" (click)="completeMaintOrder(o)">Completar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="maintOrders" [total]="maintOrders().length" />
      }

      @if (tab() === 'Calidad') {
        <form class="inline-form" (ngSubmit)="createQuality()">
          <select [(ngModel)]="newQuality.productId" name="qprod" required>
            <option value="">Producto…</option>
            @for (p of products(); track p.id) {
              <option [value]="p.id">{{ p.sku }} — {{ p.name }}</option>
            }
          </select>
          <select [(ngModel)]="newQuality.type" name="qtype">
            <option>Recepcion</option><option>Produccion</option>
          </select>
          <input [(ngModel)]="newQuality.reference" name="qref" placeholder="Ref (OC/OP)" style="width:110px" />
          <input [(ngModel)]="newQuality.quantity" name="qqty" type="number" min="0.01" step="0.01" placeholder="Cant." style="width:80px" required />
          <input [(ngModel)]="newQuality.inspector" name="qinsp" placeholder="Inspector" style="width:110px" />
          <input [(ngModel)]="newQuality.notes" name="qnotes" placeholder="Notas" />
          <button type="submit">Registrar inspección</button>
        </form>
        <table>
          <thead><tr><th>N°</th><th>Producto</th><th>Tipo</th><th>Ref.</th><th class="num">Cant.</th><th>Inspector</th><th>Resultado</th><th>Notas</th><th></th></tr></thead>
          <tbody>
            @for (c of pg.slice('qualityChecks', qualityChecks()); track c.id) {
              <tr>
                <td>{{ c.number }}</td>
                <td>{{ c.product?.name }}</td>
                <td><span class="badge">{{ c.type }}</span></td>
                <td>{{ c.reference }}</td>
                <td class="num">{{ c.quantity }}</td>
                <td>{{ c.inspector }}</td>
                <td><span class="badge" [class.ok]="c.result === 'Passed'" [class.del]="c.result === 'Failed'" [class.warn]="c.result === 'Pending'">{{ c.result }}</span></td>
                <td>{{ c.notes }}</td>
                <td>
                  @if (c.result === 'Pending') {
                    <button class="btn-ok" (click)="resolveQuality(c, true)">Aprobar</button>
                    <button class="btn-del" (click)="resolveQuality(c, false)">Rechazar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="qualityChecks" [total]="qualityChecks().length" />
      }

      @if (tab() === 'Proveedores') {
        <form class="inline-form" (ngSubmit)="createSupplier()">
          <input [(ngModel)]="newSupplier.name" name="sname" placeholder="Razón social" required />
          <input [(ngModel)]="newSupplier.taxId" name="stax" placeholder="RUC" required />
          <input [(ngModel)]="newSupplier.contactName" name="scontact" placeholder="Contacto" />
          <input [(ngModel)]="newSupplier.phone" name="sphone" placeholder="Teléfono" />
          <input [(ngModel)]="newSupplier.email" name="semail" placeholder="Email" />
          <select [(ngModel)]="newSupplier.currency" name="scur">
            <option>PEN</option><option>USD</option><option>EUR</option>
          </select>
          <button type="submit">Agregar</button>
        </form>
        <table>
          <thead><tr><th>Proveedor</th><th>RUC</th><th>Contacto</th><th>Teléfono</th><th>Moneda</th><th>Estado</th></tr></thead>
          <tbody>
            @for (s of pg.slice('suppliers', suppliers()); track s.id) {
              <tr>
                <td>{{ s.name }}</td>
                <td>{{ s.taxId }}</td>
                <td>{{ s.contactName }}</td>
                <td>{{ s.phone }}</td>
                <td>{{ s.currency }}</td>
                <td><span class="badge">{{ s.isActive ? 'Activo' : 'Inactivo' }}</span></td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="suppliers" [total]="suppliers().length" />
      }

      @if (tab() === 'Compras') {
        <form class="inline-form" (ngSubmit)="createPO()">
          <select [(ngModel)]="newPO.supplierId" name="supplier" required>
            <option value="">Proveedor…</option>
            @for (s of pg.slice('suppliers', suppliers()); track s.id) {
              <option [value]="s.id">{{ s.name }}</option>
            }
          </select>
          <select [(ngModel)]="newPO.productId" name="product">
            <option value="">Producto…</option>
            @for (p of pg.slice('products', products()); track p.id) {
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
            @for (po of pg.slice('purchaseOrders', purchaseOrders()); track po.id) {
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
                      @for (w of pg.slice('warehouses', warehouses()); track w.id) {
                        <option [value]="w.id">{{ w.name }}</option>
                      }
                    </select>
                    <button class="btn-ok" (click)="receive(po)">Recibir</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="purchaseOrders" [total]="purchaseOrders().length" />

        <h3>Libro electrónico PLE 08.01 (Registro de Compras)</h3>
        <form class="inline-form" (ngSubmit)="downloadPleCompras()">
          <input [(ngModel)]="plePeriod" name="plepc" type="month" required />
          <button type="submit">Descargar PLE compras</button>
        </form>
      }
      @if (tab() === 'Operaciones') {
        <h3>Cola de operaciones</h3>
        <p class="hint">Todo lo pendiente de mover en almacén: recepciones, despachos y entregas.</p>

        <table>
          <thead><tr><th>Operación</th><th>Documento</th><th>Detalle</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (po of opsPos(); track po.id) {
              <tr>
                <td><span class="badge">Recepción compra</span></td>
                <td>{{ po.number }}</td>
                <td>{{ po.supplierName }} — {{ po.lines.length }} líneas</td>
                <td><span class="badge">{{ po.status }}</span></td>
                <td><button class="btn-ok" (click)="tab.set('Compras')">Ir a Compras</button></td>
              </tr>
            }
            @for (t of opsTransfers(); track t.id) {
              <tr>
                <td><span class="badge">Transferencia</span></td>
                <td>{{ t.number }}</td>
                <td>{{ warehouseName(t.fromWarehouseId) }} → {{ warehouseName(t.toWarehouseId) }}</td>
                <td><span class="badge">{{ t.status }}</span></td>
                <td>
                  @if (t.status === 'Draft') {
                    <button (click)="dispatchTransfer(t)">Despachar</button>
                  }
                  @if (t.status === 'InTransit') {
                    <button class="btn-ok" (click)="receiveTransfer(t)">Recibir</button>
                  }
                </td>
              </tr>
            }
            @for (g of opsGuides(); track g.id) {
              <tr>
                <td><span class="badge">Guía {{ g.guideType }}</span></td>
                <td>{{ g.number }}</td>
                <td>{{ g.recipientName }} → {{ g.destinationAddress }}</td>
                <td><span class="badge">{{ g.status }}</span></td>
                <td>
                  @if (g.status === 'Issued') {
                    <button (click)="dispatchGuide(g)">Despachar</button>
                  }
                  @if (g.status === 'InTransit') {
                    <button class="btn-ok" (click)="deliverGuide(g)">Entregar</button>
                  }
                </td>
              </tr>
            }
            @for (o of opsProduction(); track o.id) {
              <tr>
                <td><span class="badge">Producción</span></td>
                <td>{{ o.number }}</td>
                <td>{{ productName(o.productId) }} × {{ o.quantity }}</td>
                <td><span class="badge">{{ o.status }}</span></td>
                <td><button class="btn-ok" (click)="completeOrder(o)">Completar</button></td>
              </tr>
            }
            @if (!opsPending()) {
              <tr><td colspan="5"><span class="empty">Sin operaciones pendientes</span></td></tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Guías') {
        <form class="inline-form" (ngSubmit)="createGuide()">
          <select [(ngModel)]="newGuide.guideType" name="gtype">
            <option value="Remitente">Remitente</option>
            <option value="Transportista">Transportista</option>
          </select>
          <select [(ngModel)]="newGuide.warehouseId" name="gwh" required>
            <option value="">Almacén origen…</option>
            @for (w of pg.slice('warehouses', warehouses()); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <input [(ngModel)]="newGuide.recipientName" name="gname" placeholder="Destinatario" required />
          <input [(ngModel)]="newGuide.recipientTaxId" name="gtax" placeholder="RUC" required />
          <input [(ngModel)]="newGuide.originAddress" name="gorig" placeholder="Dirección origen" />
          <input [(ngModel)]="newGuide.destinationAddress" name="gaddr" placeholder="Dirección destino" required />
          <select [(ngModel)]="newGuide.productId" name="gprod" required>
            <option value="">Producto…</option>
            @for (p of pg.slice('products', products()); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="newGuide.quantity" name="gqty" type="number" placeholder="Cant." style="width:80px" />
          <input [(ngModel)]="newGuide.vehiclePlate" name="gplate" placeholder="Placa" style="width:90px" />
          <input [(ngModel)]="newGuide.reference" name="gref" placeholder="Ref (F001-…)" style="width:110px" />
          @if (newGuide.guideType === 'Transportista') {
            <input [(ngModel)]="newGuide.carrierName" name="gcarrier" placeholder="Transportista" required />
            <input [(ngModel)]="newGuide.carrierRuc" name="gcruc" placeholder="RUC transp." style="width:110px" required />
            <input [(ngModel)]="newGuide.driverName" name="gdriver" placeholder="Conductor" style="width:110px" />
            <input [(ngModel)]="newGuide.driverLicense" name="glic" placeholder="Licencia" style="width:100px" />
          }
          <button type="submit">Emitir guía</button>
        </form>
        <table>
          <thead><tr><th>N°</th><th>Tipo</th><th>Destinatario</th><th>Destino</th><th>Ref.</th><th>Placa</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (g of pg.slice('guides', guides()); track g.id) {
              <tr>
                <td>{{ g.number }}</td>
                <td><span class="badge" [class.warn]="g.guideType === 'Transportista'">{{ g.guideType }}</span></td>
                <td>{{ g.recipientName }}</td>
                <td>{{ g.destinationAddress }}</td>
                <td>{{ g.reference }}</td>
                <td>{{ g.vehiclePlate }}</td>
                <td><span class="badge" [class.del]="g.status === 'Cancelled'">{{ g.status }}</span></td>
                <td>
                  @if (g.status === 'Issued') {
                    <button (click)="dispatchGuide(g)">Despachar</button>
                    <button class="btn-del" (click)="cancelGuide(g)">Anular</button>
                  }
                  @if (g.status === 'InTransit') {
                    <button class="btn-ok" (click)="deliverGuide(g)">Entregar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="guides" [total]="guides().length" />
      }

      @if (tab() === 'Transferencias') {
        <form class="inline-form" (ngSubmit)="createTransfer()">
          <select [(ngModel)]="newTransfer.fromWarehouseId" name="tfrom" required>
            <option value="">Almacén origen…</option>
            @for (w of pg.slice('warehouses', warehouses()); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <select [(ngModel)]="newTransfer.toWarehouseId" name="tto" required>
            <option value="">Almacén destino…</option>
            @for (w of pg.slice('warehouses', warehouses()); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <select [(ngModel)]="newTransfer.productId" name="tprod" required>
            <option value="">Producto…</option>
            @for (p of pg.slice('products', products()); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="newTransfer.quantity" name="tqty" type="number" min="0.01" step="0.01" placeholder="Cant." required />
          <button type="submit">Crear transferencia</button>
        </form>
        <table>
          <thead><tr><th>N°</th><th>Origen</th><th>Destino</th><th>Líneas</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (t of pg.slice('transfers', transfers()); track t.id) {
              <tr>
                <td>{{ t.number }}</td>
                <td>{{ warehouseName(t.fromWarehouseId) }}</td>
                <td>{{ warehouseName(t.toWarehouseId) }}</td>
                <td>{{ t.lines.length }}</td>
                <td><span class="badge">{{ t.status }}</span></td>
                <td>
                  @if (t.status === 'Draft') {
                    <button (click)="dispatchTransfer(t)">Despachar</button>
                    <button class="btn-del" (click)="cancelTransfer(t)">Anular</button>
                  }
                  @if (t.status === 'InTransit') {
                    <button class="btn-ok" (click)="receiveTransfer(t)">Recibir</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="transfers" [total]="transfers().length" />
      }

      @if (tab() === 'Kardex') {
        <div class="inline-form">
          <select [(ngModel)]="kardexProductId" name="kprod" (change)="loadKardex()">
            <option value="">— producto —</option>
            @for (p of products(); track p.id) {
              <option [value]="p.id">{{ p.sku }} · {{ p.name }}</option>
            }
          </select>
        </div>
        <table>
          <thead><tr><th>Fecha</th><th>Tipo</th><th class="num">Cantidad</th><th class="num">Costo</th><th>Referencia</th></tr></thead>
          <tbody>
            @for (m of pg.slice('kardex', kardex()); track m.id) {
              <tr>
                <td>{{ m.date | date: 'dd/MM/yyyy HH:mm' }}</td>
                <td><span class="badge" [class.ok]="m.type === 'In'" [class.del]="m.type === 'Out'">{{ m.type }}</span></td>
                <td class="num">{{ m.quantity }}</td>
                <td class="num">{{ m.unitCost | number: '1.2-2' }}</td>
                <td>{{ m.reference }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="kardex" [total]="kardex().length" />
      }

      @if (tab() === 'Conteo') {
        <form class="inline-form" (ngSubmit)="createCount()">
          <select [(ngModel)]="newCount.warehouseId" name="cwh" required>
            <option value="">Almacén…</option>
            @for (w of warehouses(); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <input [(ngModel)]="newCount.notes" name="cnotes" placeholder="Notas" />
          <button type="submit">Iniciar conteo</button>
        </form>
        <table>
          <thead><tr><th>N°</th><th>Almacén</th><th>Items</th><th>Notas</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (c of pg.slice('counts', counts()); track c.id) {
              <tr>
                <td>{{ c.number }}</td>
                <td>{{ c.warehouse?.name }}</td>
                <td>{{ c.lines.length }}</td>
                <td>{{ c.notes }}</td>
                <td><span class="badge" [class.ok]="c.status === 'Applied'" [class.del]="c.status === 'Cancelled'">{{ c.status }}</span></td>
                <td>
                  @if (c.status === 'Open') {
                    <button (click)="openCount(c)">Contar</button>
                    <button class="btn-del" (click)="cancelCount(c)">Anular</button>
                  } @else {
                    <button (click)="openCount(c)">Ver</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="counts" [total]="counts().length" />

        @if (activeCount(); as ac) {
          <h3>{{ ac.number }} — {{ ac.warehouse?.name }}
            <span class="badge">{{ ac.status }}</span>
          </h3>
          <table>
            <thead><tr><th>SKU</th><th>Producto</th><th class="num">Sistema</th><th class="num">Contado</th><th class="num">Dif.</th></tr></thead>
            <tbody>
              @for (l of ac.lines; track l.id) {
                <tr>
                  <td>{{ l.product?.sku }}</td>
                  <td>{{ l.product?.name }}</td>
                  <td class="num">{{ l.systemQuantity }}</td>
                  <td class="num">
                    @if (ac.status === 'Open') {
                      <input type="number" [(ngModel)]="l.countedQuantity" [name]="'cnt-' + l.id" style="width:90px" />
                    } @else {
                      {{ l.countedQuantity }}
                    }
                  </td>
                  <td class="num">
                    @if (l.countedQuantity - l.systemQuantity !== 0) {
                      <span class="badge" [class.warn]="l.countedQuantity < l.systemQuantity">{{ l.countedQuantity - l.systemQuantity }}</span>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
          @if (ac.status === 'Open') {
            <div class="inline-form">
              <button (click)="saveCountLines()">Guardar conteo</button>
              <button class="btn-ok" (click)="applyCount()">Aplicar ajustes</button>
              <button class="btn-del" (click)="activeCount.set(null)">Cerrar</button>
            </div>
          } @else {
            <button (click)="activeCount.set(null)">Cerrar</button>
          }
        }
      }

      @if (tab() === 'Producción') {
        <form class="inline-form" (ngSubmit)="createBom()">
          <select [(ngModel)]="newBom.productId" name="bomp" required>
            <option value="">Producto terminado…</option>
            @for (p of pg.slice('products', products()); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <select [(ngModel)]="newBom.componentId" name="bomc" required>
            <option value="">Componente…</option>
            @for (p of pg.slice('products', products()); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="newBom.qty" name="bomq" type="number" step="0.01" placeholder="Cant./unidad" required />
          <button type="submit">Crear BOM</button>
        </form>
        <form class="inline-form" (ngSubmit)="createOrder()">
          <select [(ngModel)]="newOrder.productId" name="op" required>
            <option value="">Producto…</option>
            @for (p of pg.slice('products', products()); track p.id) {
              <option [value]="p.id">{{ p.name }}</option>
            }
          </select>
          <input [(ngModel)]="newOrder.quantity" name="oq" type="number" min="1" placeholder="Cantidad" required />
          <select [(ngModel)]="newOrder.warehouseId" name="ow" required>
            <option value="">Almacén…</option>
            @for (w of pg.slice('warehouses', warehouses()); track w.id) {
              <option [value]="w.id">{{ w.name }}</option>
            }
          </select>
          <button type="submit">Orden de producción</button>
        </form>
        <table>
          <thead><tr><th>Número</th><th>Producto</th><th>Cantidad</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (o of pg.slice('productionOrders', productionOrders()); track o.id) {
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
        <erp-pager [pg]="pg" key="productionOrders" [total]="productionOrders().length" />
      }
    </section>
  `,
  // Estilos compartidos en styles.scss global
})
export class Logistics implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly pg = new Pagers();

  private readonly tenant = inject(TenantService);
  protected readonly tabs = computed(() => {
    const t = ['Operaciones', 'Productos', 'Almacenes y Stock', 'Ubicaciones', 'Conteo', 'Proveedores', 'Compras', 'Transferencias', 'Guías', 'Kardex', 'Calidad', 'Mantenimiento'];
    if (this.tenant.isModuleEnabled('manufacturing')) t.push('Producción');
    return t;
  });
  protected readonly tab = signal('Productos');
  protected readonly products = signal<Product[]>([]);
  protected readonly warehouses = signal<Warehouse[]>([]);
  protected readonly stock = signal<StockItem[]>([]);
  protected readonly purchaseOrders = signal<PurchaseOrder[]>([]);
  protected readonly suppliers = signal<Supplier[]>([]);
  protected readonly transfers = signal<WarehouseTransfer[]>([]);
  protected readonly guides = signal<DispatchGuide[]>([]);
  protected newGuide = { guideType: 'Remitente', warehouseId: '', recipientName: '', recipientTaxId: '',
    originAddress: '', destinationAddress: '', productId: '', quantity: 1, vehiclePlate: '',
    carrierName: '', carrierRuc: '', driverName: '', driverLicense: '', reference: '' };
  protected kardexProductId = '';
  protected readonly kardex = signal<StockMovement[]>([]);
  protected readonly counts = signal<PhysicalCount[]>([]);
  protected readonly activeCount = signal<PhysicalCount | null>(null);
  protected newCount = { warehouseId: '', notes: '' };
  protected readonly locations = signal<Location[]>([]);
  protected newLocation = { warehouseId: '', code: '', description: '' };
  protected newMovement = { type: 'In', productId: '', warehouseId: '', quantity: 1, unitCost: null as number | null, bin: '', reference: '' };
  protected readonly assets = signal<Asset[]>([]);
  protected readonly maintOrders = signal<MaintenanceOrder[]>([]);
  protected newAsset = { code: '', name: '', serialNo: '', warehouseId: '' };
  protected newMaintOrder = { assetId: '', type: 'Preventivo', description: '', scheduledAtUtc: '', technician: '' };
  protected readonly qualityChecks = signal<QualityCheck[]>([]);
  protected newQuality = { productId: '', type: 'Recepcion', reference: '', quantity: 1, inspector: '', notes: '' };
  protected newTransfer = { fromWarehouseId: '', toWarehouseId: '', productId: '', quantity: 1 };
  protected receiveWarehouse: Record<string, string> = {};

  protected newProduct = { sku: '', name: '', unitPrice: 0 };
  protected newWarehouse = { name: '', address: '' };
  protected newPO = { supplierId: '', productId: '', quantity: 1, price: 0 };
  protected newSupplier = { name: '', taxId: '', contactName: '', phone: '', email: '', currency: 'PEN' };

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
    this.http.get<Supplier[]>('/logistics/api/suppliers').subscribe((x) => this.suppliers.set(x));
    this.http.get<WarehouseTransfer[]>('/logistics/api/transfers').subscribe((x) => this.transfers.set(x));
    this.http.get<DispatchGuide[]>('/logistics/api/dispatchguides').subscribe((x) => this.guides.set(x));
    this.http.get<PhysicalCount[]>('/logistics/api/physicalcounts').subscribe((x) => this.counts.set(x));
    this.http.get<Location[]>('/logistics/api/locations').subscribe((x) => this.locations.set(x));
    this.http.get<Asset[]>('/logistics/api/maintenance/assets').subscribe((x) => this.assets.set(x));
    this.http.get<MaintenanceOrder[]>('/logistics/api/maintenance/orders').subscribe((x) => this.maintOrders.set(x));
    this.http.get<QualityCheck[]>('/logistics/api/quality').subscribe((x) => this.qualityChecks.set(x));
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
        supplierId: this.newPO.supplierId,
        lines: [{ productId: this.newPO.productId, quantity: this.newPO.quantity, unitPrice: this.newPO.price }],
      })
      .subscribe((po) => {
        this.purchaseOrders.update((l) => [po, ...l]);
        this.newPO = { supplierId: '', productId: '', quantity: 1, price: 0 };
      });
  }

  protected createSupplier(): void {
    this.http.post<Supplier>('/logistics/api/suppliers', this.newSupplier).subscribe((s) => {
      this.suppliers.update((l) => [...l, s]);
      this.newSupplier = { name: '', taxId: '', contactName: '', phone: '', email: '', currency: 'PEN' };
    });
  }

  protected createGuide(): void {
    const g = this.newGuide;
    this.http
      .post<DispatchGuide>('/logistics/api/dispatchguides', {
        warehouseId: g.warehouseId,
        recipientName: g.recipientName,
        recipientTaxId: g.recipientTaxId,
        destinationAddress: g.destinationAddress,
        originAddress: g.originAddress || null,
        guideType: g.guideType,
        transportMode: g.guideType === 'Transportista' ? 'Tercero' : 'Propio',
        vehiclePlate: g.vehiclePlate || null,
        carrierName: g.carrierName || null,
        carrierRuc: g.carrierRuc || null,
        driverName: g.driverName || null,
        driverLicense: g.driverLicense || null,
        reference: g.reference || null,
        lines: [{ productId: g.productId, quantity: g.quantity }],
      })
      .subscribe({
        next: (x) => {
          this.guides.update((l) => [x, ...l]);
          this.newGuide = { guideType: 'Remitente', warehouseId: '', recipientName: '', recipientTaxId: '',
            originAddress: '', destinationAddress: '', productId: '', quantity: 1, vehiclePlate: '',
            carrierName: '', carrierRuc: '', driverName: '', driverLicense: '', reference: '' };
        },
        error: (e) => alert(e.error?.error ?? 'Error al emitir guía'),
      });
  }

  protected createCount(): void {
    if (!this.newCount.warehouseId) return;
    this.http.post<PhysicalCount>('/logistics/api/physicalcounts', this.newCount).subscribe({
      next: (c) => {
        this.counts.update((l) => [c, ...l]);
        this.newCount = { warehouseId: '', notes: '' };
        this.openCount(c);
      },
      error: (e) => alert(e.error?.error ?? 'Error al crear conteo'),
    });
  }

  protected openCount(c: PhysicalCount): void {
    this.http.get<PhysicalCount>(`/logistics/api/physicalcounts/${c.id}`)
      .subscribe((x) => this.activeCount.set(x));
  }

  protected saveCountLines(): void {
    const c = this.activeCount();
    if (!c) return;
    this.http.put<PhysicalCount>(`/logistics/api/physicalcounts/${c.id}/lines`, {
      lines: c.lines.map((l) => ({ productId: l.productId, countedQuantity: Number(l.countedQuantity) })),
    }).subscribe((x) => this.activeCount.set(x));
  }

  protected applyCount(): void {
    const c = this.activeCount();
    if (!c) return;
    if (!confirm(`Aplicar el conteo ${c.number} y generar los ajustes de stock?`)) return;
    this.http.put<PhysicalCount>(`/logistics/api/physicalcounts/${c.id}/lines`, {
      lines: c.lines.map((l) => ({ productId: l.productId, countedQuantity: Number(l.countedQuantity) })),
    }).subscribe(() => {
      this.http.post<PhysicalCount>(`/logistics/api/physicalcounts/${c.id}/apply`, {}).subscribe({
        next: () => {
          this.activeCount.set(null);
          this.loadAll();
        },
        error: (e) => alert(e.error?.error ?? 'Error al aplicar conteo'),
      });
    });
  }

  protected cancelCount(c: PhysicalCount): void {
    this.http.post(`/logistics/api/physicalcounts/${c.id}/cancel`, {})
      .subscribe(() => this.loadAll());
  }

  protected plePeriod = new Date().toISOString().slice(0, 7);

  protected createMovement(): void {
    const m = this.newMovement;
    if (!m.productId || !m.warehouseId || m.quantity <= 0) return;
    this.http.post('/logistics/api/stock/movements', {
      productId: m.productId, warehouseId: m.warehouseId, type: m.type,
      quantity: m.quantity, unitCost: m.type === 'In' ? m.unitCost : null,
      bin: m.bin || null, reference: m.reference || null,
    }).subscribe({
      next: () => {
        this.newMovement = { type: 'In', productId: '', warehouseId: '', quantity: 1, unitCost: null, bin: '', reference: '' };
        this.loadAll();
      },
      error: (e) => alert(e.error?.error ?? 'Error en el movimiento'),
    });
  }

  protected downloadPleCompras(): void {
    this.http.get(`/logistics/api/reports/ple/purchases?period=${this.plePeriod}`, { responseType: 'text' })
      .subscribe((txt) => {
        const url = URL.createObjectURL(new Blob([txt], { type: 'text/plain' }));
        const a = document.createElement('a');
        a.href = url;
        a.download = `PLE-compras-${this.plePeriod}.txt`;
        a.click();
        URL.revokeObjectURL(url);
      });
  }

  protected createLocation(): void {
    this.http.post<Location>('/logistics/api/locations', this.newLocation).subscribe((x) => {
      this.locations.update((l) => [...l, x]);
      this.newLocation = { warehouseId: '', code: '', description: '' };
      this.loadAll();
    });
  }

  protected createAsset(): void {
    this.http.post<Asset>('/logistics/api/maintenance/assets', {
      ...this.newAsset, warehouseId: this.newAsset.warehouseId || null,
    }).subscribe((a) => {
      this.assets.update((l) => [...l, a]);
      this.newAsset = { code: '', name: '', serialNo: '', warehouseId: '' };
      this.loadAll();
    });
  }

  protected createMaintOrder(): void {
    if (!this.newMaintOrder.assetId || !this.newMaintOrder.scheduledAtUtc) return;
    this.http.post<MaintenanceOrder>('/logistics/api/maintenance/orders', {
      ...this.newMaintOrder,
      scheduledAtUtc: new Date(this.newMaintOrder.scheduledAtUtc).toISOString(),
    }).subscribe({
      next: (o) => {
        this.maintOrders.update((l) => [o, ...l]);
        this.newMaintOrder = { assetId: '', type: 'Preventivo', description: '', scheduledAtUtc: '', technician: '' };
        this.loadAll();
      },
      error: (e) => alert(e.error?.error ?? 'Error al crear orden'),
    });
  }

  protected startMaintOrder(o: MaintenanceOrder): void {
    this.http.post(`/logistics/api/maintenance/orders/${o.id}/start`, {}).subscribe(() => this.loadAll());
  }

  protected completeMaintOrder(o: MaintenanceOrder): void {
    const cost = Number(prompt('Costo del mantenimiento:', '0') ?? '0');
    this.http.post(`/logistics/api/maintenance/orders/${o.id}/complete`, { cost })
      .subscribe(() => this.loadAll());
  }

  protected cancelMaintOrder(o: MaintenanceOrder): void {
    this.http.post(`/logistics/api/maintenance/orders/${o.id}/cancel`, {}).subscribe(() => this.loadAll());
  }

  protected createQuality(): void {
    if (!this.newQuality.productId) return;
    this.http.post<QualityCheck>('/logistics/api/quality', {
      ...this.newQuality, reference: this.newQuality.reference || null,
    }).subscribe((x) => {
      this.qualityChecks.update((l) => [x, ...l]);
      this.newQuality = { productId: '', type: 'Recepcion', reference: '', quantity: 1, inspector: '', notes: '' };
      this.loadAll();
    });
  }

  protected resolveQuality(c: QualityCheck, pass: boolean): void {
    const notes = prompt(pass ? 'Observaciones (opcional):' : 'Motivo del rechazo:') ?? '';
    this.http.post(`/logistics/api/quality/${c.id}/${pass ? 'pass' : 'fail'}`, { notes })
      .subscribe(() => this.loadAll());
  }

  protected loadKardex(): void {
    if (!this.kardexProductId) return;
    this.http.get<StockMovement[]>(`/logistics/api/stock/kardex/${this.kardexProductId}`)
      .subscribe((x) => this.kardex.set(x));
  }

  // Cola de operaciones
  protected readonly opsPos = computed(() =>
    this.purchaseOrders().filter((p) => p.status === 'Ordered'));
  protected readonly opsTransfers = computed(() =>
    this.transfers().filter((t) => t.status === 'Draft' || t.status === 'InTransit'));
  protected readonly opsGuides = computed(() =>
    this.guides().filter((g) => g.status === 'Issued' || g.status === 'InTransit'));
  protected readonly opsProduction = computed(() =>
    this.productionOrders().filter((o) => o.status === 'Planned'));
  protected readonly opsPending = computed(() =>
    this.opsPos().length + this.opsTransfers().length + this.opsGuides().length + this.opsProduction().length);

  protected dispatchGuide(g: DispatchGuide): void {
    this.http.post(`/logistics/api/dispatchguides/${g.id}/dispatch`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error') });
  }

  protected deliverGuide(g: DispatchGuide): void {
    this.http.post(`/logistics/api/dispatchguides/${g.id}/deliver`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error') });
  }

  protected cancelGuide(g: DispatchGuide): void {
    if (!confirm(`Anular guía ${g.number}?`)) return;
    this.http.post(`/logistics/api/dispatchguides/${g.id}/cancel`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error') });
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
