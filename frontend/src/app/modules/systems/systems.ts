import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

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
    </section>
  `,
  styles: `
    .tabs { display: flex; gap: 0.5rem; margin-bottom: 1rem; }
    .tabs button { padding: 0.5rem 1rem; border: 1px solid #cbd5e1; background: #fff; border-radius: 0.4rem; cursor: pointer; }
    .tabs button.active { background: #3b82f6; color: #fff; border-color: #3b82f6; }
    .inline-form { display: flex; gap: 0.5rem; margin-bottom: 1rem; }
    input, select { padding: 0.5rem; border: 1px solid #cbd5e1; border-radius: 0.35rem; }
    table { width: 100%; border-collapse: collapse; background: #fff; }
    th, td { padding: 0.6rem 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; font-size: 0.9rem; }
    .badge { background: #e0e7ff; color: #3730a3; padding: 0.15rem 0.5rem; border-radius: 1rem; font-size: 0.75rem; }
    .badge.del { background: #fee2e2; color: #991b1b; }
    tr.unread td { font-weight: 600; }
    button { border: 1px solid #cbd5e1; background: #fff; border-radius: 0.3rem; cursor: pointer; padding: 0.35rem 0.7rem; }
    button[type='submit'] { background: #3b82f6; color: #fff; border-color: #3b82f6; }
  `,
})
export class Systems implements OnInit {
  private readonly http = inject(HttpClient);

  protected readonly tabs = ['Auditoría', 'Notificaciones', 'Aprobaciones'];
  protected readonly tab = signal('Auditoría');
  protected readonly auditLogs = signal<AuditLog[]>([]);
  protected readonly notifications = signal<Notification[]>([]);
  protected filterEntity = '';
  protected filterAction = '';
  protected newNotif = { title: '', message: '', type: 'Info' };
  protected readonly approvals = signal<Approval[]>([]);
  protected readonly rules = signal<ApprovalRule[]>([]);
  protected newRule = { entityType: 'PurchaseOrder', minAmount: 10000, approverRole: 'Administrador' };

  ngOnInit(): void {
    this.loadAudit();
    this.http.get<Notification[]>('/systems/api/notifications')
      .subscribe((x) => this.notifications.set(x));
    this.loadApprovals();
    this.http.get<ApprovalRule[]>('/systems/api/approvals/rules')
      .subscribe((x) => this.rules.set(x));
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
