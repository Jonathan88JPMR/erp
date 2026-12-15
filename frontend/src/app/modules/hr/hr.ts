import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';

interface Employee {
  id: string; firstName: string; lastName: string; email: string;
  position: string; salary: number; hireDate: string;
}
interface Contract {
  id: string; employeeId: string; position: string; salary: number;
  startDate: string; type: string; isActive: boolean;
}
interface Payroll {
  id: string; period: string; status: string;
  lines: { employeeId: string; concept: string; amount: number }[];
}
interface Attendance {
  id: string; employeeId: string; date: string;
  checkIn?: string; checkOut?: string; type: string;
}
interface VacationRequest {
  id: string; employeeId: string; startDate: string; endDate: string;
  days: number; reason?: string; status: string;
}
interface PayrollConcept {
  id: string; name: string; kind: string; calculation: string;
  value: number; country?: string; isActive: boolean;
}
interface VacationBalance { entitlement: number; used: number; available: number; }

@Component({
  selector: 'app-hr',
  imports: [FormsModule, DecimalPipe, DatePipe],
  template: `
    <section class="module-page">
      <h2>Recursos Humanos</h2>

      <div class="tabs">
        @for (t of tabs; track t) {
          <button [class.active]="tab() === t" (click)="tab.set(t)">{{ t }}</button>
        }
      </div>

      @if (tab() === 'Empleados') {
        <form class="inline-form" (ngSubmit)="createEmployee()">
          <input [(ngModel)]="newEmployee.firstName" name="fn" placeholder="Nombre" required />
          <input [(ngModel)]="newEmployee.lastName" name="ln" placeholder="Apellido" required />
          <input [(ngModel)]="newEmployee.email" name="em" placeholder="Email" />
          <input [(ngModel)]="newEmployee.position" name="pos" placeholder="Cargo" />
          <input [(ngModel)]="newEmployee.salary" name="sal" type="number" placeholder="Sueldo" />
          <button type="submit">Agregar</button>
        </form>
        <table>
          <thead><tr><th>Nombre</th><th>Cargo</th><th>Sueldo</th><th>Ingreso</th></tr></thead>
          <tbody>
            @for (e of employees(); track e.id) {
              <tr>
                <td>{{ e.firstName }} {{ e.lastName }}</td>
                <td>{{ e.position }}</td>
                <td>{{ e.salary | number }}</td>
                <td>{{ e.hireDate | date: 'dd/MM/yyyy' }}</td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Contratos') {
        <form class="inline-form" (ngSubmit)="createContract()">
          <select [(ngModel)]="newContract.employeeId" name="emp">
            <option value="">Empleado…</option>
            @for (e of employees(); track e.id) {
              <option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</option>
            }
          </select>
          <input [(ngModel)]="newContract.position" name="cpos" placeholder="Cargo" />
          <input [(ngModel)]="newContract.salary" name="csal" type="number" placeholder="Sueldo" />
          <button type="submit">Crear contrato</button>
        </form>
        <table>
          <thead><tr><th>Empleado</th><th>Cargo</th><th>Sueldo</th><th>Estado</th></tr></thead>
          <tbody>
            @for (c of contracts(); track c.id) {
              <tr>
                <td>{{ employeeName(c.employeeId) }}</td>
                <td>{{ c.position }}</td>
                <td>{{ c.salary | number }}</td>
                <td><span class="badge">{{ c.isActive ? 'Activo' : 'Terminado' }}</span></td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Planillas') {
        <form class="inline-form" (ngSubmit)="createPayroll()">
          <input [(ngModel)]="newPeriod" name="period" placeholder="Período (2026-12)" required />
          <button type="submit">Nueva planilla</button>
        </form>
        <table>
          <thead><tr><th>Período</th><th>Líneas</th><th>Bruto</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (p of payrolls(); track p.id) {
              <tr>
                <td>{{ p.period }}</td>
                <td>{{ p.lines.length }}</td>
                <td>{{ gross(p) | number }}</td>
                <td><span class="badge">{{ p.status }}</span></td>
                <td>
                  @if (p.status === 'Open') {
                    <button (click)="generate(p)">Generar sueldos</button>
                    <button class="close" (click)="closePayroll(p)">Cerrar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Vacaciones') {
        <form class="inline-form" (ngSubmit)="createVacation()">
          <select [(ngModel)]="newVacation.employeeId" name="vemp" required>
            <option value="">Empleado…</option>
            @for (e of employees(); track e.id) {
              <option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</option>
            }
          </select>
          <input [(ngModel)]="newVacation.startDate" name="vstart" type="date" required />
          <input [(ngModel)]="newVacation.endDate" name="vend" type="date" required />
          <input [(ngModel)]="newVacation.reason" name="vreason" placeholder="Motivo" />
          <button type="submit">Solicitar</button>
        </form>
        @if (balance(); as b) {
          <p class="hint">Saldo {{ balanceYear }}: {{ b.available }} días disponibles de {{ b.entitlement }} (usados {{ b.used }})</p>
        }
        <table>
          <thead><tr><th>Empleado</th><th>Desde</th><th>Hasta</th><th>Días</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (v of vacations(); track v.id) {
              <tr>
                <td>{{ employeeName(v.employeeId) }}</td>
                <td>{{ v.startDate | date: 'dd/MM/yyyy' }}</td>
                <td>{{ v.endDate | date: 'dd/MM/yyyy' }}</td>
                <td>{{ v.days }}</td>
                <td><span class="badge">{{ v.status }}</span></td>
                <td>
                  @if (v.status === 'Pending') {
                    <button class="recv" (click)="approveVacation(v)">Aprobar</button>
                    <button class="close" (click)="rejectVacation(v)">Rechazar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Conceptos') {
        <form class="inline-form" (ngSubmit)="createConcept()">
          <input [(ngModel)]="newConcept.name" name="cname" placeholder="Nombre (AFP, EsSalud…)" required />
          <select [(ngModel)]="newConcept.kind" name="ckind">
            <option value="Descuento">Descuento</option>
            <option value="Aporte">Aporte</option>
            <option value="Ingreso">Ingreso</option>
          </select>
          <select [(ngModel)]="newConcept.calculation" name="ccalc">
            <option value="Percent">% del sueldo</option>
            <option value="Fixed">Monto fijo</option>
          </select>
          <input [(ngModel)]="newConcept.value" name="cval" type="number" step="0.01" placeholder="Valor" required />
          <input [(ngModel)]="newConcept.country" name="ccountry" placeholder="País (vacío = todos)" />
          <button type="submit">Agregar concepto</button>
        </form>
        <table>
          <thead><tr><th>Nombre</th><th>Tipo</th><th>Cálculo</th><th>Valor</th><th>País</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (c of concepts(); track c.id) {
              <tr>
                <td>{{ c.name }}</td>
                <td>{{ c.kind }}</td>
                <td>{{ c.calculation === 'Percent' ? '% sueldo' : 'Fijo' }}</td>
                <td>{{ c.value }}</td>
                <td>{{ c.country || 'Todos' }}</td>
                <td><span class="badge">{{ c.isActive ? 'Activo' : 'Inactivo' }}</span></td>
                <td>
                  <button (click)="toggleConcept(c)">{{ c.isActive ? 'Desactivar' : 'Activar' }}</button>
                </td>
              </tr>
            }
          </tbody>
        </table>
      }

      @if (tab() === 'Asistencia') {
        <form class="inline-form">
          <select [(ngModel)]="attEmployeeId" name="att">
            <option value="">Empleado…</option>
            @for (e of employees(); track e.id) {
              <option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</option>
            }
          </select>
          <button type="button" (click)="checkIn()">Marcar entrada</button>
          <button type="button" (click)="checkOut()">Marcar salida</button>
        </form>
        <table>
          <thead><tr><th>Empleado</th><th>Fecha</th><th>Entrada</th><th>Salida</th></tr></thead>
          <tbody>
            @for (a of attendances(); track a.id) {
              <tr>
                <td>{{ employeeName(a.employeeId) }}</td>
                <td>{{ a.date | date: 'dd/MM/yyyy' }}</td>
                <td>{{ a.checkIn | date: 'HH:mm' }}</td>
                <td>{{ a.checkOut | date: 'HH:mm' }}</td>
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
    button { border: 1px solid #cbd5e1; background: #fff; border-radius: 0.3rem; cursor: pointer; padding: 0.35rem 0.7rem; }
    button[type='submit'] { background: #3b82f6; color: #fff; border-color: #3b82f6; }
    .close { background: #dc2626; color: #fff; border-color: #dc2626; margin-left: 0.4rem; }
    .recv { background: #059669; color: #fff; border: none; padding: 0.35rem 0.6rem; border-radius: 0.3rem; cursor: pointer; }
    .hint { font-size: 0.8rem; color: #64748b; margin-bottom: 0.75rem; }
  `,
})
export class Hr implements OnInit {
  private readonly http = inject(HttpClient);

  protected readonly tabs = ['Empleados', 'Contratos', 'Planillas', 'Conceptos', 'Vacaciones', 'Asistencia'];
  protected readonly tab = signal('Empleados');
  protected readonly employees = signal<Employee[]>([]);
  protected readonly contracts = signal<Contract[]>([]);
  protected readonly payrolls = signal<Payroll[]>([]);
  protected readonly attendances = signal<Attendance[]>([]);
  protected readonly vacations = signal<VacationRequest[]>([]);
  protected readonly concepts = signal<PayrollConcept[]>([]);
  protected readonly balance = signal<VacationBalance | null>(null);
  protected readonly balanceYear = new Date().getFullYear();

  protected newVacation = { employeeId: '', startDate: '', endDate: '', reason: '' };
  protected newConcept = { name: '', kind: 'Descuento', calculation: 'Percent', value: 0, country: '', isActive: true };

  protected newEmployee = { firstName: '', lastName: '', email: '', position: '', salary: 0, hireDate: new Date().toISOString() };
  protected newContract = { employeeId: '', position: '', salary: 0, startDate: new Date().toISOString(), type: 'Indefinido' };
  protected newPeriod = '';
  protected attEmployeeId = '';

  ngOnInit(): void {
    this.loadAll();
  }

  private loadAll(): void {
    this.http.get<Employee[]>('/hr/api/employees').subscribe((x) => this.employees.set(x));
    this.http.get<Contract[]>('/hr/api/contracts').subscribe((x) => this.contracts.set(x));
    this.http.get<Payroll[]>('/hr/api/payrolls').subscribe((x) => this.payrolls.set(x));
    this.http.get<Attendance[]>('/hr/api/attendances').subscribe((x) => this.attendances.set(x));
    this.http.get<VacationRequest[]>('/hr/api/vacations').subscribe((x) => this.vacations.set(x));
    this.http.get<PayrollConcept[]>('/hr/api/payrollconcepts').subscribe((x) => this.concepts.set(x));
  }

  protected createVacation(): void {
    const v = this.newVacation;
    if (!v.employeeId || !v.startDate || !v.endDate) return;
    this.http.post('/hr/api/vacations', v).subscribe({
      next: () => {
        this.newVacation = { employeeId: '', startDate: '', endDate: '', reason: '' };
        this.loadAll();
      },
      error: (e) => alert(e.error?.error ?? 'Error al solicitar vacaciones'),
    });
  }

  protected approveVacation(v: VacationRequest): void {
    this.http.post(`/hr/api/vacations/${v.id}/approve`, {}).subscribe({
      next: () => {
        this.loadAll();
        this.http.get<VacationBalance>(`/hr/api/vacations/balance/${v.employeeId}`)
          .subscribe((b) => this.balance.set(b));
      },
      error: (e) => alert(e.error?.error ?? 'Error al aprobar'),
    });
  }

  protected rejectVacation(v: VacationRequest): void {
    this.http.post(`/hr/api/vacations/${v.id}/reject`, {})
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error al rechazar') });
  }

  protected createConcept(): void {
    this.http.post('/hr/api/payrollconcepts', this.newConcept).subscribe(() => {
      this.newConcept = { name: '', kind: 'Descuento', calculation: 'Percent', value: 0, country: '', isActive: true };
      this.loadAll();
    });
  }

  protected toggleConcept(c: PayrollConcept): void {
    this.http.put(`/hr/api/payrollconcepts/${c.id}`, { ...c, isActive: !c.isActive })
      .subscribe(() => this.loadAll());
  }

  protected employeeName(id: string): string {
    const e = this.employees().find((x) => x.id === id);
    return e ? `${e.firstName} ${e.lastName}` : '';
  }

  protected gross(p: Payroll): number {
    return p.lines.filter((l) => l.amount > 0).reduce((s, l) => s + l.amount, 0);
  }

  protected createEmployee(): void {
    this.http.post<Employee>('/hr/api/employees', this.newEmployee).subscribe(() => this.loadAll());
  }

  protected createContract(): void {
    if (!this.newContract.employeeId) return;
    this.http.post<Contract>('/hr/api/contracts', this.newContract).subscribe(() => this.loadAll());
  }

  protected createPayroll(): void {
    this.http.post<Payroll>('/hr/api/payrolls', { period: this.newPeriod, lines: [] })
      .subscribe(() => { this.newPeriod = ''; this.loadAll(); });
  }

  protected generate(p: Payroll): void {
    this.http.post(`/hr/api/payrolls/${p.id}/generate`, {}).subscribe(() => this.loadAll());
  }

  protected closePayroll(p: Payroll): void {
    this.http.post(`/hr/api/payrolls/${p.id}/close`, {}).subscribe(() => this.loadAll());
  }

  protected checkIn(): void {
    if (!this.attEmployeeId) return;
    this.http.post('/hr/api/attendances/check-in', { employeeId: this.attEmployeeId })
      .subscribe(() => this.loadAll());
  }

  protected checkOut(): void {
    if (!this.attEmployeeId) return;
    this.http.post('/hr/api/attendances/check-out', { employeeId: this.attEmployeeId })
      .subscribe(() => this.loadAll());
  }
}
