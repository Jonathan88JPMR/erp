import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { TenantService } from '../../core/tenant.service';
import { Pager, Pagers } from '../../shared/pager';

interface AuditLog {
  id: string; action: string; entityName: string; entityId?: string;
  changedBy?: string; occurredOnUtc: string;
}
interface Notification {
  id: string; title: string; message: string; type: string;
  isRead: boolean; createdAtUtc: string;
}
interface Approval {
  id: string; entityType: string; sourceService: string; entityId: string;
  amount: number; currency: string; description?: string; requestedBy?: string;
  status: string; decidedBy?: string;
}
interface ApprovalRule {
  id: string; entityType: string; minAmount: number; approverRole: string; isActive: boolean;
}
interface ErpUser {
  id: string; username: string; email: string; isActive: boolean; roles: string[];
}
interface ErpRole {
  id: string; name: string; description: string; permissions: string[];
}
interface Company {
  id: string; name: string; taxId: string; sector: string; currency: string; isActive: boolean;
  displayName?: string; logoData?: string; primaryColor?: string; secondaryColor?: string;
  featureFlags?: string;
}
interface Branch {
  id: string; companyId: string; name: string; address: string; isActive: boolean;
}
interface SectorTemplate {
  id: string; name: string; description: string; featureFlags: string;
}
interface CustomField {
  id: string; entityName: string; fieldName: string; label: string;
  dataType: string; options?: string; isRequired: boolean;
}
interface LegalDoc {
  id: string; type: string; title: string; counterparty: string;
  signedAtUtc?: string; expiresAtUtc?: string; amount?: number;
  status: string; notes?: string;
}
interface StoredDoc {
  id: string; name: string; category: string; contentType: string;
  size: number; entityName?: string; entityId?: string;
  uploadedBy?: string; createdAtUtc: string;
}

@Component({
  selector: 'app-systems',
  imports: [FormsModule, DatePipe, DecimalPipe, Pager],
  template: `
    <section class="module-page">
      <h2>Sistemas</h2>

      <div class="tabs">
        @for (t of tabs; track t) {
          <button [class.active]="tab() === t" (click)="tab.set(t)">{{ t }}</button>
        }
      </div>

      @if (tab() === 'Auditoría') {
        <div class="inline-form">
          <input [(ngModel)]="filterEntity" (input)="loadAudit()" placeholder="Entidad (p.ej. Customer)" />
          <select [(ngModel)]="filterAction" (change)="loadAudit()">
            <option value="">Todas las acciones</option>
            <option>Added</option><option>Modified</option><option>Deleted</option>
          </select>
        </div>
        <table>
          <thead><tr><th>Fecha</th><th>Acción</th><th>Entidad</th><th>Usuario</th></tr></thead>
          <tbody>
            @for (a of pg.slice('auditLogs', auditLogs()); track a.id) {
              <tr>
                <td>{{ a.occurredOnUtc | date: 'dd/MM/yyyy HH:mm:ss' }}</td>
                <td><span class="badge" [class.del]="a.action === 'Deleted'">{{ a.action }}</span></td>
                <td>{{ a.entityName }}</td>
                <td>{{ a.changedBy ?? 'sistema' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="auditLogs" [total]="auditLogs().length" />
      }

      @if (tab() === 'Notificaciones') {
        <form class="inline-form" (ngSubmit)="createNotification()">
          <input [(ngModel)]="newNotif.title" name="title" placeholder="Título" required />
          <input [(ngModel)]="newNotif.message" name="message" placeholder="Mensaje" required />
          <select [(ngModel)]="newNotif.type" name="type">
            <option>Info</option><option>Warning</option><option>Success</option><option>Error</option>
          </select>
          <button type="submit">Enviar</button>
        </form>
        <table>
          <thead><tr><th>Fecha</th><th>Título</th><th>Mensaje</th><th>Tipo</th><th></th></tr></thead>
          <tbody>
            @for (n of pg.slice('notifications', notifications()); track n.id) {
              <tr [class.unread]="!n.isRead">
                <td>{{ n.createdAtUtc | date: 'dd/MM HH:mm' }}</td>
                <td>{{ n.title }}</td>
                <td>{{ n.message }}</td>
                <td><span class="badge">{{ n.type }}</span></td>
                <td>
                  @if (!n.isRead) {
                    <button (click)="markRead(n)">Leída</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="notifications" [total]="notifications().length" />
      }

      @if (tab() === 'Aprobaciones') {
        <form class="inline-form" (ngSubmit)="createRule()">
          <input [(ngModel)]="newRule.entityType" name="etype" placeholder="Entidad (PurchaseOrder)" required />
          <input [(ngModel)]="newRule.minAmount" name="min" type="number" min="0" placeholder="Monto mínimo" required />
          <input [(ngModel)]="newRule.approverRole" name="role" placeholder="Rol aprobador" />
          <button type="submit">Crear regla</button>
        </form>
        <table>
          <thead><tr><th>Entidad</th><th>Servicio</th><th>Descripción</th><th>Monto</th><th>Solicitante</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (a of pg.slice('approvals', approvals()); track a.id) {
              <tr>
                <td>{{ a.entityType }}</td>
                <td>{{ a.sourceService }}</td>
                <td>{{ a.description }}</td>
                <td>{{ a.amount }} {{ a.currency }}</td>
                <td>{{ a.requestedBy ?? '—' }}</td>
                <td><span class="badge" [class.del]="a.status === 'Rejected'">{{ a.status }}</span></td>
                <td>
                  @if (a.status === 'Pending') {
                    <button (click)="decide(a, true)">Aprobar</button>
                    <button (click)="decide(a, false)">Rechazar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="approvals" [total]="approvals().length" />
        <h3>Reglas activas</h3>
        <table>
          <thead><tr><th>Entidad</th><th>Monto mínimo</th><th>Rol aprobador</th><th>Activa</th></tr></thead>
          <tbody>
            @for (r of pg.slice('rules', rules()); track r.id) {
              <tr>
                <td>{{ r.entityType }}</td>
                <td>{{ r.minAmount }}</td>
                <td>{{ r.approverRole }}</td>
                <td>{{ r.isActive ? 'Sí' : 'No' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="rules" [total]="rules().length" />
      }

      @if (tab() === 'Usuarios') {
        <form class="inline-form" (ngSubmit)="createUser()">
          <input [(ngModel)]="newUser.username" name="uname" placeholder="Usuario" required />
          <input [(ngModel)]="newUser.email" name="uemail" type="email" placeholder="Email" required />
          <input [(ngModel)]="newUser.password" name="upass" type="password" placeholder="Contraseña" required />
          <select [(ngModel)]="newUser.roleId" name="urole">
            <option value="">Sin rol</option>
            @for (r of pg.slice('erpRoles', erpRoles()); track r.id) {
              <option [value]="r.id">{{ r.name }}</option>
            }
          </select>
          <button type="submit">Crear usuario</button>
        </form>
        <table>
          <thead><tr><th>Usuario</th><th>Email</th><th>Roles</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (u of pg.slice('users', users()); track u.id) {
              <tr>
                <td>{{ u.username }}</td>
                <td>{{ u.email }}</td>
                <td>
                  @for (r of u.roles; track r) {
                    <span class="badge">{{ r }}</span>
                  }
                </td>
                <td>{{ u.isActive ? 'Activo' : 'Inactivo' }}</td>
                <td>
                  <button (click)="toggleUser(u)">{{ u.isActive ? 'Desactivar' : 'Activar' }}</button>
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="users" [total]="users().length" />
      }

      @if (tab() === 'Roles') {
        <form class="inline-form" (ngSubmit)="createRole()">
          <input [(ngModel)]="newRole.name" name="rname" placeholder="Nombre" required />
          <input [(ngModel)]="newRole.description" name="rdesc" placeholder="Descripción" />
          <input [(ngModel)]="newRole.permissions" name="rperms" placeholder="Permisos (p.ej. sales.*, crm.*)" />
          <button type="submit">Crear rol</button>
        </form>
        <table>
          <thead><tr><th>Rol</th><th>Descripción</th><th>Permisos</th></tr></thead>
          <tbody>
            @for (r of pg.slice('erpRoles', erpRoles()); track r.id) {
              <tr>
                <td>{{ r.name }}</td>
                <td>{{ r.description }}</td>
                <td>
                  @for (p of r.permissions; track p) {
                    <span class="badge">{{ p }}</span>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="erpRoles" [total]="erpRoles().length" />
      }

      @if (tab() === 'Empresas') {
        <form class="inline-form" (ngSubmit)="createCompany()">
          <input [(ngModel)]="newCompany.name" name="cname" placeholder="Razón social" required />
          <input [(ngModel)]="newCompany.taxId" name="ctax" placeholder="RUC" required />
          <select [(ngModel)]="newCompany.sector" name="csector">
            <option>Inmobiliaria</option><option>Retail</option><option>Servicios</option>
            <option>Manufactura</option><option>Construcción</option>
          </select>
          <select [(ngModel)]="newCompany.currency" name="ccur">
            <option>PEN</option><option>USD</option><option>EUR</option>
          </select>
          <button type="submit">Crear empresa</button>
        </form>
        <table>
          <thead><tr><th>Empresa</th><th>RUC</th><th>Rubro</th><th>Moneda</th><th>Estado</th></tr></thead>
          <tbody>
            @for (c of pg.slice('companies', companies()); track c.id) {
              <tr>
                <td>{{ c.name }}</td>
                <td>{{ c.taxId }}</td>
                <td><span class="badge">{{ c.sector }}</span></td>
                <td>{{ c.currency }}</td>
                <td>{{ c.isActive ? 'Activa' : 'Inactiva' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="companies" [total]="companies().length" />

        <h3>Sucursales</h3>
        <form class="inline-form" (ngSubmit)="createBranch()">
          <select [(ngModel)]="newBranch.companyId" name="bcompany" required>
            <option value="">— empresa —</option>
            @for (c of pg.slice('companies', companies()); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
          <input [(ngModel)]="newBranch.name" name="bname" placeholder="Nombre sucursal" required />
          <input [(ngModel)]="newBranch.address" name="baddr" placeholder="Dirección" />
          <button type="submit">Crear sucursal</button>
        </form>
        <table>
          <thead><tr><th>Sucursal</th><th>Dirección</th><th>Activa</th></tr></thead>
          <tbody>
            @for (b of pg.slice('branches', branches()); track b.id) {
              <tr>
                <td>{{ b.name }}</td>
                <td>{{ b.address }}</td>
                <td>{{ b.isActive ? 'Sí' : 'No' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="branches" [total]="branches().length" />

        <h3>Marca (logo y colores)</h3>
        <form class="inline-form" (ngSubmit)="saveBranding()">
          <select [(ngModel)]="branding.companyId" name="brcompany" required (change)="loadBranding()">
            <option value="">— empresa —</option>
            @for (c of pg.slice('companies', companies()); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
          <input [(ngModel)]="branding.displayName" name="brname" placeholder="Nombre visible" />
          <input [(ngModel)]="branding.primaryColor" name="brprimary" type="color" title="Color principal" />
          <input [(ngModel)]="branding.secondaryColor" name="brsecondary" type="color" title="Color acento" />
          <input type="file" accept="image/*" (change)="onLogoSelected($event)" />
          <button type="submit">Guardar marca</button>
        </form>
        @if (branding.logoData) {
          <p class="hint">Vista previa:</p>
          <img [src]="branding.logoData" alt="logo" style="max-height:60px;background:#fff;padding:0.3rem;border:1px solid #e2e8f0;border-radius:0.4rem" />
        }

        <h3>Rubro y módulos</h3>
        <p class="hint">La plantilla de rubro define qué módulos y opciones ve la empresa.</p>
        <form class="inline-form" (ngSubmit)="applyTemplate()">
          <select [(ngModel)]="templateCompanyId" name="tcompany" required (change)="loadFlags()">
            <option value="">— empresa —</option>
            @for (c of companies(); track c.id) {
              <option [value]="c.id">{{ c.name }} ({{ c.sector }})</option>
            }
          </select>
          <select [(ngModel)]="templateId" name="ttemplate" required>
            <option value="">— plantilla —</option>
            @for (t of sectorTemplates(); track t.id) {
              <option [value]="t.id">{{ t.name }}</option>
            }
          </select>
          <button type="submit">Aplicar plantilla</button>
        </form>
        @if (flagsCompany()) {
          <form class="inline-form flags-form" (ngSubmit)="saveFlags()">
            <strong>{{ flagsCompany()!.name }}:</strong>
            @for (m of moduleKeys; track m) {
              <label class="flag">
                <input type="checkbox" [(ngModel)]="flagsModules[m]" [name]="'fm' + m" /> {{ m }}
              </label>
            }
            <span class="hint">| Opciones:</span>
            @for (o of optionKeys; track o) {
              <label class="flag">
                <input type="checkbox" [(ngModel)]="flagsModules[o]" [name]="'fo' + o" /> {{ o }}
              </label>
            }
            <button type="submit">Guardar módulos</button>
          </form>
        }

        <h3>Campos personalizados</h3>
        <p class="hint">Campos extra por entidad según el rubro (se guardan en CustomFields de cada registro).</p>
        <form class="inline-form" (ngSubmit)="createCustomField()">
          <select [(ngModel)]="newField.entityName" name="fentity" required>
            <option value="">— entidad —</option>
            @for (e of entityNames; track e) {
              <option>{{ e }}</option>
            }
          </select>
          <input [(ngModel)]="newField.fieldName" name="fname" placeholder="Campo (p.ej. zona)" required style="width:140px" />
          <input [(ngModel)]="newField.label" name="flabel" placeholder="Etiqueta" required style="width:140px" />
          <select [(ngModel)]="newField.dataType" name="ftype">
            <option>text</option><option>number</option><option>date</option><option>boolean</option><option>select</option>
          </select>
          <input [(ngModel)]="newField.options" name="fopts" placeholder="Opciones (csv)" style="width:140px" />
          <label class="flag"><input type="checkbox" [(ngModel)]="newField.isRequired" name="freq" /> Requerido</label>
          <button type="submit">Agregar campo</button>
        </form>
        <table>
          <thead><tr><th>Entidad</th><th>Campo</th><th>Etiqueta</th><th>Tipo</th><th>Req.</th><th></th></tr></thead>
          <tbody>
            @for (f of pg.slice('fields', customFields()); track f.id) {
              <tr>
                <td><span class="badge">{{ f.entityName }}</span></td>
                <td>{{ f.fieldName }}</td>
                <td>{{ f.label }}</td>
                <td>{{ f.dataType }}</td>
                <td>{{ f.isRequired ? 'Sí' : 'No' }}</td>
                <td><button class="btn-del" (click)="deleteCustomField(f)">Eliminar</button></td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="fields" [total]="customFields().length" />

        <h3>Parámetros operativos</h3>
        <p class="hint">Impuestos, series de comprobantes, costeo y credenciales SUNAT por empresa.</p>
        <form class="inline-form" (ngSubmit)="saveParameters()">
          <select [(ngModel)]="params.companyId" name="pcompany" required (change)="loadParameters()">
            <option value="">— empresa —</option>
            @for (c of companies(); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
          <input [(ngModel)]="params.taxRate" name="prate" type="number" step="0.01" placeholder="Tasa imp. (0.18)" style="width:120px" title="Tasa de impuesto" />
          <input [(ngModel)]="params.taxName" name="ptax" placeholder="Impuesto (IGV)" style="width:100px" title="Nombre impuesto" />
          <select [(ngModel)]="params.costingMethod" name="pcost" title="Método de costeo">
            <option value="">— costeo —</option><option>PEPS</option><option>UEPS</option><option>Promedio</option>
          </select>
          <input [(ngModel)]="params.invoiceSeries" name="piser" placeholder="Serie factura (F001)" style="width:110px" />
          <input [(ngModel)]="params.receiptSeries" name="pser2" placeholder="Serie boleta (B001)" style="width:110px" />
          <input [(ngModel)]="params.sunatRuc" name="psruc" placeholder="RUC SUNAT" style="width:120px" />
          <input [(ngModel)]="params.sunatBusinessName" name="psname" placeholder="Razón social SUNAT" />
          <button type="submit">Guardar parámetros</button>
        </form>
      }

      @if (tab() === 'Legal') {
        <form class="inline-form" (ngSubmit)="createLegal()">
          <select [(ngModel)]="newLegal.type" name="ltype">
            <option>Contrato</option><option>Poder</option><option>Demanda</option>
            <option>Acuerdo</option><option>Otro</option>
          </select>
          <input [(ngModel)]="newLegal.title" name="ltitle" placeholder="Título del documento" required />
          <input [(ngModel)]="newLegal.counterparty" name="lparty" placeholder="Contraparte" required />
          <input [(ngModel)]="newLegal.expiresAtUtc" name="lexp" type="date" title="Vencimiento" />
          <input [(ngModel)]="newLegal.amount" name="lamount" type="number" step="0.01" placeholder="Monto" style="width:110px" />
          <input [(ngModel)]="newLegal.notes" name="lnotes" placeholder="Notas" />
          <button type="submit">Registrar</button>
        </form>
        <table>
          <thead><tr><th>Tipo</th><th>Título</th><th>Contraparte</th><th>Vence</th><th class="num">Monto</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (d of pg.slice('legalDocs', legalDocs()); track d.id) {
              <tr>
                <td><span class="badge">{{ d.type }}</span></td>
                <td>{{ d.title }}</td>
                <td>{{ d.counterparty }}</td>
                <td>
                  {{ d.expiresAtUtc | date: 'dd/MM/yyyy' }}
                  @if (legalUrgency(d) === 'expired') {
                    <span class="badge del">Vencido</span>
                  } @else if (legalUrgency(d) === 'soon') {
                    <span class="badge warn">Por vencer</span>
                  }
                </td>
                <td class="num">{{ d.amount | number: '1.2-2' }}</td>
                <td><span class="badge" [class.ok]="d.status === 'Vigente'">{{ d.status }}</span></td>
                <td>
                  @if (d.status === 'Vigente') {
                    <button (click)="closeLegal(d, 'Cerrado')">Cerrar</button>
                    <button class="btn-del" (click)="closeLegal(d, 'Rescindido')">Rescindir</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="legalDocs" [total]="legalDocs().length" />
      }

      @if (tab() === 'Documentos') {
        <form class="inline-form">
          <input type="file" (change)="onDocFile($event)" name="docfile" />
          <input [(ngModel)]="newDoc.name" name="dname" placeholder="Nombre" />
          <select [(ngModel)]="newDoc.category" name="dcat">
            <option>General</option><option>Contrato</option><option>Factura</option>
            <option>Plano</option><option>Certificado</option><option>Otro</option>
          </select>
          <input [(ngModel)]="newDoc.entityName" name="dent" placeholder="Entidad (Customer)" style="width:140px" />
          <input [(ngModel)]="newDoc.entityId" name="deid" placeholder="Id/Ref" style="width:130px" />
          <button type="button" (click)="uploadDoc()" [disabled]="!newDoc.dataBase64">Subir</button>
        </form>
        <table>
          <thead><tr><th>Nombre</th><th>Categoría</th><th class="num">Tamaño</th><th>Vínculo</th><th>Subido</th><th></th></tr></thead>
          <tbody>
            @for (d of pg.slice('documents', documents()); track d.id) {
              <tr>
                <td>{{ d.name }}</td>
                <td><span class="badge">{{ d.category }}</span></td>
                <td class="num">{{ formatSize(d.size) }}</td>
                <td>{{ d.entityName }} {{ d.entityId }}</td>
                <td>{{ d.createdAtUtc | date: 'dd/MM/yy HH:mm' }}</td>
                <td>
                  <button (click)="downloadDoc(d)">Descargar</button>
                  <button class="btn-del" (click)="deleteDoc(d)">Eliminar</button>
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="documents" [total]="documents().length" />
      }
    </section>
  `,
  // Estilos compartidos en styles.scss global; solo los de checkboxes de flags
  styles: `
    .flags-form { align-items: center; }
    .flag { display: inline-flex; align-items: center; gap: 0.3rem; font-size: 0.85rem; white-space: nowrap; }
    .flag input { width: auto; }
  `,
})
export class Systems implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly pg = new Pagers();
  private readonly tenant = inject(TenantService);

  protected readonly tabs = ['Auditoría', 'Notificaciones', 'Aprobaciones', 'Usuarios', 'Roles', 'Empresas', 'Legal', 'Documentos'];
  protected readonly tab = signal('Auditoría');
  protected readonly auditLogs = signal<AuditLog[]>([]);
  protected readonly notifications = signal<Notification[]>([]);
  protected filterEntity = '';
  protected filterAction = '';
  protected newNotif = { title: '', message: '', type: 'Info' };
  protected readonly approvals = signal<Approval[]>([]);
  protected readonly rules = signal<ApprovalRule[]>([]);
  protected newRule = { entityType: 'PurchaseOrder', minAmount: 10000, approverRole: 'Administrador' };
  protected readonly users = signal<ErpUser[]>([]);
  protected readonly erpRoles = signal<ErpRole[]>([]);
  protected newUser = { username: '', email: '', password: '', roleId: '' };
  protected newRole = { name: '', description: '', permissions: '' };
  protected readonly companies = signal<Company[]>([]);
  protected readonly branches = signal<Branch[]>([]);
  protected newCompany = { name: '', taxId: '', sector: 'Inmobiliaria', currency: 'PEN' };
  protected newBranch = { companyId: '', name: '', address: '' };
  protected branding = { companyId: '', displayName: '', logoData: '',
    primaryColor: '#4f46e5', secondaryColor: '#0ea5e9' };
  protected params = { companyId: '', taxRate: '', taxName: '', costingMethod: '',
    invoiceSeries: '', receiptSeries: '', sunatRuc: '', sunatBusinessName: '' };
  private rawParameters: Record<string, unknown> = {};

  // Rubro / módulos / campos personalizados
  protected readonly sectorTemplates = signal<SectorTemplate[]>([]);
  protected readonly customFields = signal<CustomField[]>([]);
  protected templateCompanyId = '';
  protected templateId = '';
  protected readonly moduleKeys = ['accounting', 'finance', 'logistics', 'hr', 'treasury', 'sales', 'crm', 'systems'];
  protected readonly optionKeys = ['pos', 'properties', 'whatsapp', 'manufacturing'];
  protected readonly entityNames = ['Customer', 'Product', 'Invoice', 'Employee', 'SalesOrder', 'PurchaseOrder', 'Property'];
  protected flagsModules: Record<string, boolean> = {};
  private rawFlags: Record<string, unknown> = {};
  protected newField = { entityName: '', fieldName: '', label: '', dataType: 'text', options: '', isRequired: false };
  protected readonly legalDocs = signal<LegalDoc[]>([]);
  protected newLegal = { type: 'Contrato', title: '', counterparty: '', expiresAtUtc: '', amount: 0, notes: '' };
  protected readonly documents = signal<StoredDoc[]>([]);
  protected newDoc = { name: '', category: 'General', entityName: '', entityId: '', contentType: '', dataBase64: '' };

  ngOnInit(): void {
    this.loadAudit();
    this.http.get<Notification[]>('/systems/api/notifications')
      .subscribe((x) => this.notifications.set(x));
    this.loadApprovals();
    this.http.get<ApprovalRule[]>('/systems/api/approvals/rules')
      .subscribe((x) => this.rules.set(x));
    this.loadUsers();
    this.http.get<ErpRole[]>('/identity/api/roles')
      .subscribe((x) => this.erpRoles.set(x));
    this.loadCompanies();
  }

  protected loadCompanies(): void {
    this.http.get<Company[]>('/tenant/api/companies/all')
      .subscribe((x) => this.companies.set(x));
    this.http.get<Branch[]>('/tenant/api/branches')
      .subscribe((x) => this.branches.set(x));
    this.http.get<SectorTemplate[]>('/tenant/api/sectortemplates')
      .subscribe((x) => this.sectorTemplates.set(x));
    this.http.get<CustomField[]>('/tenant/api/customfields')
      .subscribe((x) => this.customFields.set(x));
    this.http.get<LegalDoc[]>('/systems/api/legal')
      .subscribe((x) => this.legalDocs.set(x));
    this.http.get<StoredDoc[]>('/systems/api/documents')
      .subscribe((x) => this.documents.set(x));
  }

  protected onDocFile(ev: Event): void {
    const file = (ev.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.newDoc.contentType = file.type || 'application/octet-stream';
    if (!this.newDoc.name) this.newDoc.name = file.name;
    const reader = new FileReader();
    reader.onload = () => {
      this.newDoc.dataBase64 = (reader.result as string).split(',')[1] ?? '';
    };
    reader.readAsDataURL(file);
  }

  protected uploadDoc(): void {
    if (!this.newDoc.dataBase64) return;
    this.http.post('/systems/api/documents', {
      name: this.newDoc.name, category: this.newDoc.category,
      contentType: this.newDoc.contentType, dataBase64: this.newDoc.dataBase64,
      entityName: this.newDoc.entityName || null, entityId: this.newDoc.entityId || null,
      uploadedBy: null,
    }).subscribe({
      next: () => {
        this.newDoc = { name: '', category: 'General', entityName: '', entityId: '', contentType: '', dataBase64: '' };
        this.http.get<StoredDoc[]>('/systems/api/documents').subscribe((x) => this.documents.set(x));
      },
      error: (e) => alert(e.error?.error ?? 'Error al subir'),
    });
  }

  protected downloadDoc(d: StoredDoc): void {
    this.http.get(`/systems/api/documents/${d.id}`, { responseType: 'blob' }).subscribe((blob) => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = d.name;
      a.click();
      URL.revokeObjectURL(url);
    });
  }

  protected deleteDoc(d: StoredDoc): void {
    if (!confirm(`Eliminar el documento "${d.name}"?`)) return;
    this.http.delete(`/systems/api/documents/${d.id}`).subscribe(() => {
      this.documents.update((l) => l.filter((x) => x.id !== d.id));
    });
  }

  protected formatSize(bytes: number): string {
    if (bytes >= 1048576) return `${(bytes / 1048576).toFixed(1)} MB`;
    return `${Math.ceil(bytes / 1024)} KB`;
  }

  protected createLegal(): void {
    this.http.post<LegalDoc>('/systems/api/legal', {
      ...this.newLegal,
      expiresAtUtc: this.newLegal.expiresAtUtc ? new Date(this.newLegal.expiresAtUtc).toISOString() : null,
      amount: this.newLegal.amount || null,
    }).subscribe((d) => {
      this.legalDocs.update((l) => [...l, d]);
      this.newLegal = { type: 'Contrato', title: '', counterparty: '', expiresAtUtc: '', amount: 0, notes: '' };
    });
  }

  protected closeLegal(d: LegalDoc, status: string): void {
    this.http.post(`/systems/api/legal/${d.id}/close`, { status }).subscribe(() => {
      this.http.get<LegalDoc[]>('/systems/api/legal').subscribe((x) => this.legalDocs.set(x));
    });
  }

  /** Vigente y vence en ≤30 días o ya vencido. */
  protected legalUrgency(d: LegalDoc): 'expired' | 'soon' | null {
    if (d.status !== 'Vigente' || !d.expiresAtUtc) return null;
    const exp = new Date(d.expiresAtUtc).getTime();
    if (exp < Date.now()) return 'expired';
    if (exp < Date.now() + 30 * 86400000) return 'soon';
    return null;
  }

  protected flagsCompany(): Company | undefined {
    return this.companies().find((c) => c.id === this.templateCompanyId);
  }

  protected loadFlags(): void {
    const c = this.flagsCompany();
    if (!c) return;
    let flags: Record<string, unknown> = {};
    try { flags = JSON.parse(c.featureFlags ?? '{}'); } catch { /* inválido */ }
    this.rawFlags = flags;
    const mods = (flags['modules'] as Record<string, boolean>) ?? {};
    const hasMods = Object.keys(mods).length > 0;
    this.flagsModules = {};
    for (const k of [...this.moduleKeys, ...this.optionKeys])
      this.flagsModules[k] = hasMods ? mods[k] === true : true;
  }

  protected applyTemplate(): void {
    this.http
      .post(`/tenant/api/sectortemplates/${this.templateId}/apply/${this.templateCompanyId}`, {})
      .subscribe(() => {
        this.templateId = '';
        this.loadCompanies();
        this.tenant.loadCompanies(); // refresca menú según nuevo rubro
        this.loadFlags();
        alert('Plantilla aplicada');
      });
  }

  protected saveFlags(): void {
    const merged = { ...this.rawFlags, modules: this.flagsModules };
    const body = JSON.stringify(JSON.stringify(merged));
    this.http
      .put(`/tenant/api/companies/${this.templateCompanyId}/feature-flags`, body,
        { headers: { 'Content-Type': 'application/json' } })
      .subscribe(() => {
        this.loadCompanies();
        this.tenant.loadCompanies();
        alert('Módulos guardados');
      });
  }

  protected createCustomField(): void {
    this.http.post<CustomField>('/tenant/api/customfields', this.newField).subscribe((f) => {
      this.customFields.update((l) => [...l, f]);
      this.newField = { entityName: '', fieldName: '', label: '', dataType: 'text', options: '', isRequired: false };
    });
  }

  protected deleteCustomField(f: CustomField): void {
    this.http.delete(`/tenant/api/customfields/${f.id}`)
      .subscribe(() => this.customFields.update((l) => l.filter((x) => x.id !== f.id)));
  }

  protected createCompany(): void {
    this.http.post<Company>('/tenant/api/companies', this.newCompany).subscribe(() => {
      this.newCompany = { name: '', taxId: '', sector: 'Inmobiliaria', currency: 'PEN' };
      this.loadCompanies();
      this.tenant.loadCompanies(); // refresca el selector del sidebar
    });
  }

  protected createBranch(): void {
    this.http.post<Branch>('/tenant/api/branches', this.newBranch).subscribe(() => {
      this.newBranch = { companyId: '', name: '', address: '' };
      this.loadCompanies();
    });
  }

  protected loadBranding(): void {
    const c = this.companies().find((x) => x.id === this.branding.companyId);
    if (!c) return;
    this.branding = {
      companyId: c.id,
      displayName: c.displayName ?? c.name,
      logoData: c.logoData ?? '',
      primaryColor: c.primaryColor || '#4f46e5',
      secondaryColor: c.secondaryColor || '#0ea5e9',
    };
  }

  protected onLogoSelected(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => (this.branding.logoData = reader.result as string);
    reader.readAsDataURL(file);
  }

  protected saveBranding(): void {
    if (!this.branding.companyId) return;
    this.http
      .put(`/tenant/api/companies/${this.branding.companyId}/branding`, {
        displayName: this.branding.displayName,
        logoData: this.branding.logoData || null,
        primaryColor: this.branding.primaryColor,
        secondaryColor: this.branding.secondaryColor,
      })
      .subscribe(() => {
        this.loadCompanies();
        this.tenant.loadCompanies(); // reaplica colores si es la empresa activa
        alert('Marca guardada');
      });
  }

  protected loadParameters(): void {
    this.http
      .get<{ parameters: string }>(`/tenant/api/companies/${this.params.companyId}/parameters`)
      .subscribe((res) => {
        let p: Record<string, unknown> = {};
        try { p = JSON.parse(res.parameters || '{}'); } catch { /* JSON inválido: se reemplaza */ }
        this.rawParameters = p;
        this.params = {
          companyId: this.params.companyId,
          taxRate: p['taxRate']?.toString() ?? '',
          taxName: (p['taxName'] as string) ?? '',
          costingMethod: (p['costingMethod'] as string) ?? '',
          invoiceSeries: (p['invoiceSeries'] as string) ?? '',
          receiptSeries: (p['receiptSeries'] as string) ?? '',
          sunatRuc: (p['sunatRuc'] as string) ?? '',
          sunatBusinessName: (p['sunatBusinessName'] as string) ?? '',
        };
      });
  }

  protected saveParameters(): void {
    const merged = { ...this.rawParameters };
    const put = (k: string, v: string) => { if (v !== '') merged[k] = v === this.params.taxRate && k === 'taxRate' ? parseFloat(v) : v; };
    if (this.params.taxRate !== '') merged['taxRate'] = parseFloat(this.params.taxRate);
    put('taxName', this.params.taxName);
    put('costingMethod', this.params.costingMethod);
    put('invoiceSeries', this.params.invoiceSeries);
    put('receiptSeries', this.params.receiptSeries);
    put('sunatRuc', this.params.sunatRuc);
    put('sunatBusinessName', this.params.sunatBusinessName);
    // El backend espera [FromBody] string → el JSON de parámetros como literal
    // string JSON (doble codificación).
    const body = JSON.stringify(JSON.stringify(merged));
    this.http
      .put(`/tenant/api/companies/${this.params.companyId}/parameters`, body,
        { headers: { 'Content-Type': 'application/json' } })
      .subscribe(() => alert('Parámetros guardados'));
  }

  protected loadUsers(): void {
    this.http.get<ErpUser[]>('/identity/api/users')
      .subscribe((x) => this.users.set(x));
  }

  protected createUser(): void {
    const body = {
      username: this.newUser.username,
      email: this.newUser.email,
      password: this.newUser.password,
      roleIds: this.newUser.roleId ? [this.newUser.roleId] : [],
    };
    this.http.post<ErpUser>('/identity/api/users', body).subscribe(() => {
      this.newUser = { username: '', email: '', password: '', roleId: '' };
      this.loadUsers();
    });
  }

  protected toggleUser(u: ErpUser): void {
    this.http.put<ErpUser>(`/identity/api/users/${u.id}`, { isActive: !u.isActive })
      .subscribe(() => this.loadUsers());
  }

  protected createRole(): void {
    const body = {
      name: this.newRole.name,
      description: this.newRole.description,
      permissions: this.newRole.permissions
        ? this.newRole.permissions.split(',').map((p) => p.trim()).filter((p) => p)
        : [],
    };
    this.http.post<ErpRole>('/identity/api/roles', body).subscribe((r) => {
      this.erpRoles.update((l) => [...l, r]);
      this.newRole = { name: '', description: '', permissions: '' };
    });
  }

  protected loadApprovals(): void {
    this.http.get<Approval[]>('/systems/api/approvals')
      .subscribe((x) => this.approvals.set(x));
  }

  protected decide(a: Approval, approved: boolean): void {
    this.http.post(`/systems/api/approvals/${a.id}/decide`, { approved })
      .subscribe(() => this.loadApprovals());
  }

  protected createRule(): void {
    this.http.post<ApprovalRule>('/systems/api/approvals/rules', this.newRule)
      .subscribe((r) => this.rules.update((l) => [...l, r]));
  }

  protected loadAudit(): void {
    const params = new URLSearchParams();
    if (this.filterEntity) params.set('entityName', this.filterEntity);
    if (this.filterAction) params.set('action', this.filterAction);
    this.http.get<AuditLog[]>(`/systems/api/auditlogs?${params}`)
      .subscribe((x) => this.auditLogs.set(x));
  }

  protected createNotification(): void {
    this.http.post<Notification>('/systems/api/notifications', this.newNotif)
      .subscribe((n) => {
        this.notifications.update((l) => [n, ...l]);
        this.newNotif = { title: '', message: '', type: 'Info' };
      });
  }

  protected markRead(n: Notification): void {
    this.http.post(`/systems/api/notifications/${n.id}/read`, {})
      .subscribe(() => this.notifications.update(
        (l) => l.map((x) => (x.id === n.id ? { ...x, isRead: true } : x))));
  }
}
