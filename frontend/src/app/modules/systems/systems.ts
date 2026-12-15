import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { TenantService } from '../../core/tenant.service';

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
}
interface Branch {
  id: string; companyId: string; name: string; address: string; isActive: boolean;
}

@Component({
  selector: 'app-systems',
  imports: [FormsModule, DatePipe],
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
            @for (a of auditLogs(); track a.id) {
              <tr>
                <td>{{ a.occurredOnUtc | date: 'dd/MM/yyyy HH:mm:ss' }}</td>
                <td><span class="badge" [class.del]="a.action === 'Deleted'">{{ a.action }}</span></td>
                <td>{{ a.entityName }}</td>
                <td>{{ a.changedBy ?? 'sistema' }}</td>
              </tr>
            }
          </tbody>
        </table>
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
            @for (n of notifications(); track n.id) {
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
            @for (a of approvals(); track a.id) {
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
        <h3>Reglas activas</h3>
        <table>
          <thead><tr><th>Entidad</th><th>Monto mínimo</th><th>Rol aprobador</th><th>Activa</th></tr></thead>
          <tbody>
            @for (r of rules(); track r.id) {
              <tr>
                <td>{{ r.entityType }}</td>
                <td>{{ r.minAmount }}</td>
                <td>{{ r.approverRole }}</td>
                <td>{{ r.isActive ? 'Sí' : 'No' }}</td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Usuarios') {
        <form class="inline-form" (ngSubmit)="createUser()">
          <input [(ngModel)]="newUser.username" name="uname" placeholder="Usuario" required />
          <input [(ngModel)]="newUser.email" name="uemail" type="email" placeholder="Email" required />
          <input [(ngModel)]="newUser.password" name="upass" type="password" placeholder="Contraseña" required />
          <select [(ngModel)]="newUser.roleId" name="urole">
            <option value="">Sin rol</option>
            @for (r of erpRoles(); track r.id) {
              <option [value]="r.id">{{ r.name }}</option>
            }
          </select>
          <button type="submit">Crear usuario</button>
        </form>
        <table>
          <thead><tr><th>Usuario</th><th>Email</th><th>Roles</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (u of users(); track u.id) {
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
            @for (r of erpRoles(); track r.id) {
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
            @for (c of companies(); track c.id) {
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

        <h3>Sucursales</h3>
        <form class="inline-form" (ngSubmit)="createBranch()">
          <select [(ngModel)]="newBranch.companyId" name="bcompany" required>
            <option value="">— empresa —</option>
            @for (c of companies(); track c.id) {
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
            @for (b of branches(); track b.id) {
              <tr>
                <td>{{ b.name }}</td>
                <td>{{ b.address }}</td>
                <td>{{ b.isActive ? 'Sí' : 'No' }}</td>
              </tr>
            }
          </tbody>
        </table>
      }
    </section>
  `,
  // Estilos compartidos en styles.scss global
})
export class Systems implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly tenant = inject(TenantService);

  protected readonly tabs = ['Auditoría', 'Notificaciones', 'Aprobaciones', 'Usuarios', 'Roles', 'Empresas'];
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
