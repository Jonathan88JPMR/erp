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
  `,
})
export class Hr implements OnInit {
  private readonly http = inject(HttpClient);

  protected readonly tabs = ['Empleados', 'Contratos', 'Planillas', 'Asistencia'];
  protected readonly tab = signal('Empleados');
  protected readonly employees = signal<Employee[]>([]);
  protected readonly contracts = signal<Contract[]>([]);
  protected readonly payrolls = signal<Payroll[]>([]);
  protected readonly attendances = signal<Attendance[]>([]);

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
