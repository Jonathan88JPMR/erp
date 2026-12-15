import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Pager, Pagers } from '../../shared/pager';
import { TenantService } from '../../core/tenant.service';

interface Customer {
  id: string;
  name: string;
  phone?: string;
  email?: string;
  stage: string;
}
interface Property {
  id: string;
  code: string;
  title: string;
  type: string;
  address: string;
  price: number;
  status: string;
}
interface Installment {
  id: string; number: number; dueDate: string; amount: number; status: string;
}
interface Rental {
  id: string; number: string; status: string; monthlyRent: number; currency: string;
  property?: { title: string }; customer?: { name: string };
  installments: Installment[];
}
interface Opportunity {
  id: string;
  title: string;
  amount: number;
  currency: string;
  stage: string;
  customer?: { name: string };
  property?: { title: string };
}
interface Reservation {
  id: string;
  propertyId: string;
  property?: { title: string };
  customerId: string;
  customerName: string;
  expiresAtUtc: string;
  status: string;
}
interface WaConversation {
  id: string; customerId: string; phoneNumber: string; instanceName: string;
  status: string; assignedAgentId?: string;
  messages?: { text: string; direction: string; mediaType: string }[];
}
interface CrmActivity {
  id: string; type: string; subject: string; description?: string;
  customerName?: string; dueAtUtc?: string; assignedTo?: string;
  isDone: boolean;
}
interface Ticket {
  id: string; number: string; subject: string; description?: string;
  customerName?: string; priority: string; status: string;
  assignedTo?: string; resolution?: string;
}
interface Campaign {
  id: string; name: string; channel: string; audience: string;
  subject: string; message?: string; status: string;
  sentCount: number; sentAtUtc?: string;
}

const STAGES = ['New', 'Contacted', 'Quoted', 'Negotiation', 'Won', 'Lost'];

@Component({
  selector: 'app-crm',
  imports: [FormsModule, DecimalPipe, DatePipe, Pager],
  template: `
    <section class="module-page">
      <h2>CRM Inmobiliario</h2>

      <div class="tabs">
        @for (t of tabs(); track t) {
          <button [class.active]="tab() === t" (click)="tab.set(t)">{{ t }}</button>
        }
      </div>

      @if (tab() === 'Clientes') {
        <form class="inline-form" (ngSubmit)="createCustomer()">
          <input [(ngModel)]="newCustomer.name" name="name" placeholder="Nombre" required />
          <input [(ngModel)]="newCustomer.phone" name="phone" placeholder="Teléfono (WhatsApp)" />
          <input [(ngModel)]="newCustomer.email" name="email" placeholder="Email" />
          <button type="submit">Agregar</button>
        </form>
        <table>
          <thead><tr><th>Nombre</th><th>Teléfono</th><th>Email</th><th>Etapa</th><th></th></tr></thead>
          <tbody>
            @for (c of pg.slice('customers', customers()); track c.id) {
              <tr>
                <td>{{ c.name }}</td>
                <td>{{ c.phone }}</td>
                <td>{{ c.email }}</td>
                <td><span class="badge">{{ c.stage }}</span></td>
                <td>
                  @if (c.phone) {
                    <input class="wa-input" [(ngModel)]="waText" [name]="'wa' + c.id" placeholder="Mensaje…" />
                    <button class="wa" (click)="sendWhatsApp(c)">Enviar WA</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="customers" [total]="customers().length" />
      }

      @if (tab() === 'Propiedades') {
        <form class="inline-form" (ngSubmit)="createProperty()">
          <input [(ngModel)]="newProperty.code" name="code" placeholder="Código" required />
          <input [(ngModel)]="newProperty.title" name="title" placeholder="Título" required />
          <input [(ngModel)]="newProperty.address" name="address" placeholder="Dirección" />
          <input [(ngModel)]="newProperty.price" name="price" type="number" placeholder="Precio" />
          <select [(ngModel)]="newProperty.type" name="type">
            <option>Casa</option><option>Departamento</option>
            <option>Terreno</option><option>Oficina</option><option>Local</option>
          </select>
          <button type="submit">Agregar</button>
        </form>
        <table>
          <thead><tr><th>Código</th><th>Título</th><th>Tipo</th><th>Precio</th><th>Estado</th></tr></thead>
          <tbody>
            @for (p of pg.slice('properties', properties()); track p.id) {
              <tr>
                <td>{{ p.code }}</td><td>{{ p.title }}</td><td>{{ p.type }}</td>
                <td>{{ p.price | number }}</td><td><span class="badge">{{ p.status }}</span></td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="properties" [total]="properties().length" />
      }

      @if (tab() === 'Pipeline') {
        <div class="board">
          @for (stage of stages; track stage) {
            <div class="column">
              <h3>{{ stage }} <span class="count">{{ byStage(stage).length }}</span></h3>
              @for (o of byStage(stage); track o.id) {
                <div class="card">
                  <strong>{{ o.title }}</strong>
                  <span>{{ o.customer?.name }}</span>
                  <span>{{ o.property?.title }}</span>
                  <em>{{ o.currency }} {{ o.amount | number }}</em>
                  @if (stage !== 'Won' && stage !== 'Lost') {
                    <div class="actions">
                      <button (click)="moveStage(o, stage, +1)">▶</button>
                      <button class="btn-ok" (click)="setStage(o, 'Won')">Ganada</button>
                    </div>
                  }
                </div>
              }
            </div>
          }
        </div>
      }
      @if (tab() === 'Alquileres') {
        <form class="inline-form" (ngSubmit)="createRental()">
          <select [(ngModel)]="newRental.propertyId" name="prop" required>
            <option value="">Propiedad…</option>
            @for (p of pg.slice('properties', properties()); track p.id) {
              <option [value]="p.id">{{ p.title }}</option>
            }
          </select>
          <select [(ngModel)]="newRental.customerId" name="cust" required>
            <option value="">Inquilino…</option>
            @for (c of pg.slice('customers', customers()); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
          <input [(ngModel)]="newRental.startDate" name="start" type="date" required />
          <input [(ngModel)]="newRental.endDate" name="end" type="date" required />
          <input [(ngModel)]="newRental.monthlyRent" name="rent" type="number" step="0.01" placeholder="Renta mensual" required />
          <button type="submit">Crear contrato</button>
        </form>
        @for (r of pg.slice('rentals', rentals()); track r.id) {
          <div class="rental-card">
            <strong>{{ r.number }}</strong> — {{ r.property?.title }} → {{ r.customer?.name }}
            ({{ r.monthlyRent | number: '1.2-2' }} {{ r.currency }}/mes, {{ r.status }})
            @if (r.status === 'Active') {
              <button (click)="terminateRental(r)">Terminar</button>
            }
            <table>
              <thead><tr><th>#</th><th>Vence</th><th>Monto</th><th>Estado</th><th></th></tr></thead>
              <tbody>
                @for (i of r.installments; track i.id) {
                  <tr>
                    <td>{{ i.number }}</td>
                    <td>{{ i.dueDate }}</td>
                    <td>{{ i.amount | number: '1.2-2' }}</td>
                    <td>{{ i.status }}</td>
                    <td>
                      @if (i.status === 'Pending') {
                        <button (click)="payInstallment(i)">Cobrar</button>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      }
      @if (tab() === 'Conversaciones') {
        <table>
          <thead><tr><th>Teléfono</th><th>Instancia</th><th>Último mensaje</th><th>Estado</th><th>Agente</th><th></th></tr></thead>
          <tbody>
            @for (c of pg.slice('conversations', conversations()); track c.id) {
              <tr>
                <td>{{ c.phoneNumber }}</td>
                <td>{{ c.instanceName }}</td>
                <td>{{ lastMessage(c) }}</td>
                <td><span class="badge">{{ c.status }}</span></td>
                <td>{{ c.assignedAgentId ?? '—' }}</td>
                <td>
                  <input class="wa-input" [(ngModel)]="agentInput[c.id]" [name]="'agent' + c.id" placeholder="Id agente" />
                  <button (click)="assignConversation(c)">Asignar</button>
                  @if (c.status !== 'Closed') {
                    <button class="btn-del" (click)="closeConversation(c)">Cerrar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="conversations" [total]="conversations().length" />
      }

      @if (tab() === 'Reservas') {
        <form class="inline-form" (ngSubmit)="createReservation()">
          <select [(ngModel)]="newReservation.propertyId" name="rprop" required>
            <option value="">— propiedad —</option>
            @for (p of pg.slice('properties', properties()); track p.id) {
              <option [value]="p.id" [disabled]="p.status !== 'Available'">{{ p.code }} · {{ p.title }} ({{ p.status }})</option>
            }
          </select>
          <select [(ngModel)]="newReservation.customerId" name="rcust" required>
            <option value="">— cliente —</option>
            @for (c of pg.slice('customers', customers()); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
          <input [(ngModel)]="newReservation.daysValid" name="rdays" type="number" min="1" placeholder="Días" style="width:80px" />
          <button type="submit">Reservar</button>
        </form>
        <table>
          <thead><tr><th>Propiedad</th><th>Cliente</th><th>Vence</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (r of pg.slice('reservations', reservations()); track r.id) {
              <tr>
                <td>{{ r.property?.title ?? '—' }}</td>
                <td>{{ r.customerName }}</td>
                <td>{{ r.expiresAtUtc | date: 'dd/MM/yyyy HH:mm' }}</td>
                <td><span class="badge" [class.del]="r.status === 'Cancelled'">{{ r.status }}</span></td>
                <td>
                  @if (r.status === 'Active') {
                    <button class="btn-del" (click)="cancelReservation(r)">Cancelar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="reservations" [total]="reservations().length" />
      }

      @if (tab() === 'Actividades') {
        <form class="inline-form" (ngSubmit)="createActivity()">
          <select [(ngModel)]="newActivity.type" name="atype">
            <option>Tarea</option><option>Llamada</option><option>Reunion</option><option>Email</option>
          </select>
          <input [(ngModel)]="newActivity.subject" name="asubj" placeholder="Asunto" required />
          <select [(ngModel)]="newActivity.customerId" name="acust">
            <option value="">Cliente…</option>
            @for (c of customers(); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
          <input [(ngModel)]="newActivity.dueAtUtc" name="adue" type="datetime-local" />
          <input [(ngModel)]="newActivity.assignedTo" name="aassign" placeholder="Asignado a" style="width:110px" />
          <button type="submit">Agendar</button>
        </form>
        <table>
          <thead><tr><th>Tipo</th><th>Asunto</th><th>Cliente</th><th>Vence</th><th>Asignado</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (a of pg.slice('activities', activities()); track a.id) {
              <tr>
                <td><span class="badge">{{ a.type }}</span></td>
                <td>{{ a.subject }}</td>
                <td>{{ a.customerName }}</td>
                <td>
                  {{ a.dueAtUtc | date: 'dd/MM/yyyy HH:mm' }}
                  @if (activityOverdue(a)) {
                    <span class="badge del">Vencida</span>
                  }
                </td>
                <td>{{ a.assignedTo }}</td>
                <td><span class="badge" [class.ok]="a.isDone">{{ a.isDone ? 'Hecha' : 'Pendiente' }}</span></td>
                <td>
                  @if (!a.isDone) {
                    <button class="btn-ok" (click)="doneActivity(a)">Hecha</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="activities" [total]="activities().length" />
      }

      @if (tab() === 'Tickets') {
        <form class="inline-form" (ngSubmit)="createTicket()">
          <input [(ngModel)]="newTicket.subject" name="tsubj" placeholder="Asunto" required />
          <select [(ngModel)]="newTicket.customerId" name="tcust">
            <option value="">Cliente…</option>
            @for (c of customers(); track c.id) {
              <option [value]="c.id">{{ c.name }}</option>
            }
          </select>
          <select [(ngModel)]="newTicket.priority" name="tprio">
            <option>Baja</option><option>Media</option><option>Alta</option>
          </select>
          <input [(ngModel)]="newTicket.description" name="tdesc" placeholder="Descripción" />
          <button type="submit">Crear ticket</button>
        </form>
        <table>
          <thead><tr><th>N°</th><th>Asunto</th><th>Cliente</th><th>Prioridad</th><th>Asignado</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (t of pg.slice('tickets', tickets()); track t.id) {
              <tr>
                <td>{{ t.number }}</td>
                <td>{{ t.subject }}</td>
                <td>{{ t.customerName }}</td>
                <td><span class="badge" [class.del]="t.priority === 'Alta'" [class.warn]="t.priority === 'Media'">{{ t.priority }}</span></td>
                <td>{{ t.assignedTo }}</td>
                <td><span class="badge" [class.ok]="t.status === 'Resolved' || t.status === 'Closed'">{{ t.status }}</span></td>
                <td>
                  @if (t.status === 'Open' || t.status === 'InProgress') {
                    <button (click)="assignTicket(t)">Asignar</button>
                    <button class="btn-ok" (click)="resolveTicket(t)">Resolver</button>
                  }
                  @if (t.status === 'Resolved') {
                    <button class="btn-del" (click)="closeTicket(t)">Cerrar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="tickets" [total]="tickets().length" />
      }

      @if (tab() === 'Campañas') {
        <form class="inline-form" (ngSubmit)="createCampaign()">
          <input [(ngModel)]="newCampaign.name" name="mname" placeholder="Nombre de campaña" required />
          <select [(ngModel)]="newCampaign.channel" name="mchan">
            <option>Email</option><option>SMS</option><option>WhatsApp</option>
          </select>
          <select [(ngModel)]="newCampaign.audience" name="maud">
            <option value="All">Todos</option><option value="Leads">Leads</option>
            <option value="Prospects">Prospects</option><option value="Clients">Clientes</option>
          </select>
          <input [(ngModel)]="newCampaign.subject" name="msubj" placeholder="Asunto" required />
          <input [(ngModel)]="newCampaign.message" name="mmsg" placeholder="Mensaje" />
          <button type="submit">Crear campaña</button>
        </form>
        <table>
          <thead><tr><th>Campaña</th><th>Canal</th><th>Segmento</th><th>Asunto</th><th class="num">Enviados</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (c of pg.slice('campaigns', campaigns()); track c.id) {
              <tr>
                <td>{{ c.name }}</td>
                <td><span class="badge">{{ c.channel }}</span></td>
                <td>{{ c.audience }}</td>
                <td>{{ c.subject }}</td>
                <td class="num">{{ c.sentCount }}</td>
                <td><span class="badge" [class.ok]="c.status === 'Sent'" [class.warn]="c.status === 'Draft'">{{ c.status }}</span></td>
                <td>
                  @if (c.status === 'Draft') {
                    <button class="btn-ok" (click)="sendCampaign(c)">Enviar</button>
                  }
                  @if (c.status === 'Sent') {
                    <button (click)="finishCampaign(c)">Finalizar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="campaigns" [total]="campaigns().length" />
      }
    </section>
  `,
  // Estilos compartidos en styles.scss global; aquí solo los del board y WhatsApp
  styles: `
    .wa { background: #25d366; color: #fff; border: none; padding: 0.4rem 0.7rem; border-radius: 0.35rem; cursor: pointer; }
    .wa-input { width: 180px; margin-right: 0.4rem; }
    .board { display: flex; gap: 0.75rem; overflow-x: auto; }
    .column { min-width: 220px; background: #f1f5f9; border-radius: 0.5rem; padding: 0.75rem; }
    .column h3 { margin: 0 0 0.75rem; font-size: 0.9rem; }
    .count { color: #64748b; }
    .card { background: #fff; border-radius: 0.4rem; padding: 0.6rem; margin-bottom: 0.5rem; display: flex; flex-direction: column; gap: 0.2rem; font-size: 0.85rem; box-shadow: 0 1px 2px rgb(0 0 0 / 0.08); }
    .card em { color: #059669; font-style: normal; font-weight: 600; }
    .actions { display: flex; gap: 0.4rem; margin-top: 0.3rem; }
    .actions button { border: 1px solid #cbd5e1; background: #fff; border-radius: 0.3rem; cursor: pointer; padding: 0.2rem 0.5rem; font-size: 0.8rem; }
  `,
})
export class Crm implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly pg = new Pagers();

  private readonly tenant = inject(TenantService);
  protected readonly tabs = computed(() => {
    const t = ['Clientes'];
    if (this.tenant.isModuleEnabled('properties')) t.push('Propiedades');
    t.push('Pipeline');
    if (this.tenant.isModuleEnabled('properties')) t.push('Alquileres', 'Reservas');
    if (this.tenant.isModuleEnabled('whatsapp')) t.push('Conversaciones');
    t.push('Actividades', 'Tickets', 'Campañas');
    return t;
  });
  protected readonly tab = signal('Clientes');
  protected readonly stages = STAGES;
  protected readonly customers = signal<Customer[]>([]);
  protected readonly properties = signal<Property[]>([]);
  protected readonly opportunities = signal<Opportunity[]>([]);
  protected readonly rentals = signal<Rental[]>([]);
  protected readonly conversations = signal<WaConversation[]>([]);
  protected readonly reservations = signal<Reservation[]>([]);
  protected readonly activities = signal<CrmActivity[]>([]);
  protected readonly tickets = signal<Ticket[]>([]);
  protected newActivity = { type: 'Tarea', subject: '', customerId: '', dueAtUtc: '', assignedTo: '' };
  protected newTicket = { subject: '', description: '', customerId: '', priority: 'Media' };
  protected readonly campaigns = signal<Campaign[]>([]);
  protected newCampaign = { name: '', channel: 'Email', audience: 'All', subject: '', message: '' };
  protected agentInput: Record<string, string> = {};
  protected newRental = { propertyId: '', customerId: '', startDate: '', endDate: '', monthlyRent: 0 };
  protected newReservation = { propertyId: '', customerId: '', daysValid: 3 };
  protected waText = '';

  protected newCustomer = { name: '', phone: '', email: '' };

  protected createActivity(): void {
    this.http.post<CrmActivity>('/crm/api/activities', {
      ...this.newActivity,
      customerId: this.newActivity.customerId || null,
      dueAtUtc: this.newActivity.dueAtUtc ? new Date(this.newActivity.dueAtUtc).toISOString() : null,
    }).subscribe((a) => {
      this.activities.update((l) => [...l, a]);
      this.newActivity = { type: 'Tarea', subject: '', customerId: '', dueAtUtc: '', assignedTo: '' };
    });
  }

  protected doneActivity(a: CrmActivity): void {
    this.http.post(`/crm/api/activities/${a.id}/done`, {}).subscribe(() => this.loadAll());
  }

  protected activityOverdue(a: CrmActivity): boolean {
    return !a.isDone && !!a.dueAtUtc && new Date(a.dueAtUtc).getTime() < Date.now();
  }

  protected createTicket(): void {
    this.http.post<Ticket>('/crm/api/tickets', {
      ...this.newTicket,
      customerId: this.newTicket.customerId || null,
    }).subscribe((t) => {
      this.tickets.update((l) => [t, ...l]);
      this.newTicket = { subject: '', description: '', customerId: '', priority: 'Media' };
    });
  }

  protected assignTicket(t: Ticket): void {
    const agent = prompt('Asignar a agente:', t.assignedTo ?? 'admin') ?? '';
    this.http.post(`/crm/api/tickets/${t.id}/assign`, { agent }).subscribe(() => this.loadAll());
  }

  protected resolveTicket(t: Ticket): void {
    const resolution = prompt('Resolución:') ?? '';
    this.http.post(`/crm/api/tickets/${t.id}/resolve`, { resolution }).subscribe(() => this.loadAll());
  }

  protected closeTicket(t: Ticket): void {
    this.http.post(`/crm/api/tickets/${t.id}/close`, {}).subscribe(() => this.loadAll());
  }

  protected createCampaign(): void {
    this.http.post<Campaign>('/crm/api/campaigns', this.newCampaign).subscribe((c) => {
      this.campaigns.update((l) => [c, ...l]);
      this.newCampaign = { name: '', channel: 'Email', audience: 'All', subject: '', message: '' };
    });
  }

  protected sendCampaign(c: Campaign): void {
    this.http.post<Campaign>(`/crm/api/campaigns/${c.id}/send`, {}).subscribe({
      next: () => this.loadAll(),
      error: (e) => alert(e.error?.error ?? 'Error al enviar'),
    });
  }

  protected finishCampaign(c: Campaign): void {
    this.http.post(`/crm/api/campaigns/${c.id}/finish`, {}).subscribe(() => this.loadAll());
  }
  protected newProperty = { code: '', title: '', address: '', price: 0, type: 'Casa', status: 'Available', currency: 'USD' };

  ngOnInit(): void {
    this.loadAll();
  }

  private loadAll(): void {
    this.http.get<Customer[]>('/crm/api/customers').subscribe((c) => this.customers.set(c));
    this.http.get<Property[]>('/crm/api/properties').subscribe((p) => this.properties.set(p));
    this.http.get<Opportunity[]>('/crm/api/opportunities').subscribe((o) => this.opportunities.set(o));
    this.http.get<WaConversation[]>('/crm/api/whatsapp/conversations').subscribe((c) => this.conversations.set(c));
    this.loadRentals();
  }

  protected lastMessage(c: WaConversation): string {
    const m = c.messages?.[0];
    if (!m) return '';
    return m.mediaType && m.mediaType !== 'text' ? `[${m.mediaType}] ${m.text}` : m.text;
  }

  protected assignConversation(c: WaConversation): void {
    const agentId = this.agentInput[c.id];
    if (!agentId) return;
    this.http
      .post(`/crm/api/whatsapp/conversations/${c.id}/assign`, { agentId })
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error al asignar') });
  }

  protected closeConversation(c: WaConversation): void {
    this.http
      .post(`/crm/api/whatsapp/conversations/${c.id}/close`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error al cerrar') });
  }

  protected loadRentals(): void {
    this.http.get<Rental[]>('/crm/api/rentals').subscribe((r) => this.rentals.set(r));
    this.http.get<Reservation[]>('/crm/api/reservations').subscribe((r) => this.reservations.set(r));
    this.http.get<CrmActivity[]>('/crm/api/activities').subscribe((a) => this.activities.set(a));
    this.http.get<Ticket[]>('/crm/api/tickets').subscribe((t) => this.tickets.set(t));
    this.http.get<Campaign[]>('/crm/api/campaigns').subscribe((c) => this.campaigns.set(c));
  }

  protected createReservation(): void {
    this.http.post<Reservation>('/crm/api/reservations', this.newReservation).subscribe({
      next: () => {
        this.newReservation = { propertyId: '', customerId: '', daysValid: 3 };
        this.loadRentals();
        this.loadAll();
      },
      error: (e) => alert(e.error?.error ?? 'Error al reservar'),
    });
  }

  protected cancelReservation(r: Reservation): void {
    this.http.post(`/crm/api/reservations/${r.id}/cancel`, {}).subscribe(() => {
      this.loadRentals();
      this.loadAll();
    });
  }

  protected createRental(): void {
    this.http.post('/crm/api/rentals', this.newRental).subscribe(() => {
      this.newRental = { propertyId: '', customerId: '', startDate: '', endDate: '', monthlyRent: 0 };
      this.loadRentals();
    });
  }

  protected payInstallment(i: Installment): void {
    this.http.post(`/crm/api/rentals/installments/${i.id}/pay`, {}).subscribe(() => this.loadRentals());
  }

  protected terminateRental(r: Rental): void {
    this.http.post(`/crm/api/rentals/${r.id}/terminate`, {}).subscribe(() => this.loadRentals());
  }

  protected byStage(stage: string): Opportunity[] {
    return this.opportunities().filter((o) => o.stage === stage);
  }

  protected createCustomer(): void {
    this.http.post<Customer>('/crm/api/customers', this.newCustomer).subscribe((c) => {
      this.customers.update((list) => [...list, c]);
      this.newCustomer = { name: '', phone: '', email: '' };
    });
  }

  protected createProperty(): void {
    this.http.post<Property>('/crm/api/properties', this.newProperty).subscribe((p) => {
      this.properties.update((list) => [...list, p]);
      this.newProperty = { code: '', title: '', address: '', price: 0, type: 'Casa', status: 'Available', currency: 'USD' };
    });
  }

  protected sendWhatsApp(customer: Customer): void {
    if (!this.waText.trim()) return;
    this.http
      .post('/crm/api/whatsapp/send', {
        customerId: customer.id,
        instance: 'principal',
        text: this.waText,
      })
      .subscribe(() => (this.waText = ''));
  }

  protected setStage(o: Opportunity, stage: string): void {
    this.http
      .post<Opportunity>(`/crm/api/opportunities/${o.id}/stage`, { stage })
      .subscribe(() => this.loadAll());
  }

  protected moveStage(o: Opportunity, current: string, dir: number): void {
    const idx = STAGES.indexOf(current);
    const next = STAGES[idx + dir];
    if (next && next !== 'Won' && next !== 'Lost') this.setStage(o, next);
  }
}
