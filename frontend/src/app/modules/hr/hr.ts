import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { Pager, Pagers } from '../../shared/pager';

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
interface SafetyIncident {
  id: string; employeeName: string; type: string; severity: string;
  occurredAtUtc: string; description: string; location: string;
  status: string; actionsTaken?: string;
}
interface SafetyTraining {
  id: string; title: string; topic: string; scheduledAtUtc: string;
  trainerName?: string; attendeeCount: number; status: string;
}
interface PerformanceReview {
  id: string; employeeId: string; employee?: { firstName: string; lastName: string };
  period: string; score: number; rating: string; goals?: string;
  comments?: string; reviewer: string; status: string;
}
interface EmployeeBenefits {
  employeeId: string; employeeName: string; position: string; salary: number;
  monthsInSemester: number; gratificacion: number; bonificacionExtraordinaria: number;
  gratificacionTotal: number; remuneracionComputable: number; ctsSemestre: number;
}
interface JobOpening {
  id: string; title: string; department?: string; positions: number;
  salary?: number; status: string; description?: string;
}
interface Candidate {
  id: string; jobOpeningId: string; jobOpening?: { title: string };
  name: string; email?: string; phone?: string; stage: string; notes?: string;
}

@Component({
  selector: 'app-hr',
  imports: [FormsModule, DecimalPipe, DatePipe, Pager],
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
            @for (e of pg.slice('employees', employees()); track e.id) {
              <tr>
                <td>{{ e.firstName }} {{ e.lastName }}</td>
                <td>{{ e.position }}</td>
                <td>{{ e.salary | number }}</td>
                <td>{{ e.hireDate | date: 'dd/MM/yyyy' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="employees" [total]="employees().length" />
      }

      @if (tab() === 'Contratos') {
        <form class="inline-form" (ngSubmit)="createContract()">
          <select [(ngModel)]="newContract.employeeId" name="emp">
            <option value="">Empleado…</option>
            @for (e of pg.slice('employees', employees()); track e.id) {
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
            @for (c of pg.slice('contracts', contracts()); track c.id) {
              <tr>
                <td>{{ employeeName(c.employeeId) }}</td>
                <td>{{ c.position }}</td>
                <td>{{ c.salary | number }}</td>
                <td><span class="badge">{{ c.isActive ? 'Activo' : 'Terminado' }}</span></td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="contracts" [total]="contracts().length" />
      }

      @if (tab() === 'Planillas') {
        <form class="inline-form" (ngSubmit)="createPayroll()">
          <input [(ngModel)]="newPeriod" name="period" placeholder="Período (2026-12)" required />
          <button type="submit">Nueva planilla</button>
        </form>
        <table>
          <thead><tr><th>Período</th><th>Líneas</th><th>Bruto</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (p of pg.slice('payrolls', payrolls()); track p.id) {
              <tr>
                <td>{{ p.period }}</td>
                <td>{{ p.lines.length }}</td>
                <td>{{ gross(p) | number }}</td>
                <td><span class="badge">{{ p.status }}</span></td>
                <td>
                  @if (p.status === 'Open') {
                    <button (click)="generate(p)">Generar sueldos</button>
                    <button class="btn-del" (click)="closePayroll(p)">Cerrar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="payrolls" [total]="payrolls().length" />
      }

      @if (tab() === 'Vacaciones') {
        <form class="inline-form" (ngSubmit)="createVacation()">
          <select [(ngModel)]="newVacation.employeeId" name="vemp" required>
            <option value="">Empleado…</option>
            @for (e of pg.slice('employees', employees()); track e.id) {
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
            @for (v of pg.slice('vacations', vacations()); track v.id) {
              <tr>
                <td>{{ employeeName(v.employeeId) }}</td>
                <td>{{ v.startDate | date: 'dd/MM/yyyy' }}</td>
                <td>{{ v.endDate | date: 'dd/MM/yyyy' }}</td>
                <td>{{ v.days }}</td>
                <td><span class="badge">{{ v.status }}</span></td>
                <td>
                  @if (v.status === 'Pending') {
                    <button class="btn-ok" (click)="approveVacation(v)">Aprobar</button>
                    <button class="btn-del" (click)="rejectVacation(v)">Rechazar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="vacations" [total]="vacations().length" />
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
            @for (c of pg.slice('concepts', concepts()); track c.id) {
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
        <erp-pager [pg]="pg" key="concepts" [total]="concepts().length" />
      }

      @if (tab() === 'Asistencia') {
        <form class="inline-form">
          <select [(ngModel)]="attEmployeeId" name="att">
            <option value="">Empleado…</option>
            @for (e of pg.slice('employees', employees()); track e.id) {
              <option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</option>
            }
          </select>
          <button type="button" (click)="checkIn()">Marcar entrada</button>
          <button type="button" (click)="checkOut()">Marcar salida</button>
        </form>
        <table>
          <thead><tr><th>Empleado</th><th>Fecha</th><th>Entrada</th><th>Salida</th></tr></thead>
          <tbody>
            @for (a of pg.slice('attendances', attendances()); track a.id) {
              <tr>
                <td>{{ employeeName(a.employeeId) }}</td>
                <td>{{ a.date | date: 'dd/MM/yyyy' }}</td>
                <td>{{ a.checkIn | date: 'HH:mm' }}</td>
                <td>{{ a.checkOut | date: 'HH:mm' }}</td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="attendances" [total]="attendances().length" />
      }

      @if (tab() === 'Beneficios') {
        <p class="hint">Semestre vigente: {{ benefitsSemester() }}. Gratificación = 1 remuneración + 9% bonificación extraordinaria EsSalud. CTS = remuneración computable / 12 × meses del semestre.</p>
        <table>
          <thead><tr><th>Empleado</th><th>Cargo</th><th class="num">Sueldo</th><th class="num">Meses</th><th class="num">Gratif.</th><th class="num">Bonif. 9%</th><th class="num">Gratif. total</th><th class="num">CTS semestre</th></tr></thead>
          <tbody>
            @for (b of pg.slice('benefits', benefits()); track b.employeeId) {
              <tr>
                <td>{{ b.employeeName }}</td>
                <td>{{ b.position }}</td>
                <td class="num">{{ b.salary | number: '1.2-2' }}</td>
                <td class="num">{{ b.monthsInSemester }}</td>
                <td class="num">{{ b.gratificacion | number: '1.2-2' }}</td>
                <td class="num">{{ b.bonificacionExtraordinaria | number: '1.2-2' }}</td>
                <td class="num"><strong>{{ b.gratificacionTotal | number: '1.2-2' }}</strong></td>
                <td class="num"><strong>{{ b.ctsSemestre | number: '1.2-2' }}</strong></td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="benefits" [total]="benefits().length" />
      }

      @if (tab() === 'Reclutamiento') {
        <h3>Plazas abiertas</h3>
        <form class="inline-form" (ngSubmit)="createOpening()">
          <input [(ngModel)]="newOpening.title" name="otitle" placeholder="Cargo" required />
          <input [(ngModel)]="newOpening.department" name="odept" placeholder="Área" style="width:120px" />
          <input [(ngModel)]="newOpening.positions" name="opos" type="number" min="1" placeholder="Vacantes" style="width:90px" />
          <input [(ngModel)]="newOpening.salary" name="osal" type="number" placeholder="Sueldo" style="width:100px" />
          <input [(ngModel)]="newOpening.description" name="odesc" placeholder="Descripción" />
          <button type="submit">Publicar</button>
        </form>
        <table>
          <thead><tr><th>Cargo</th><th>Área</th><th class="num">Vacantes</th><th class="num">Sueldo</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (o of pg.slice('openings', openings()); track o.id) {
              <tr>
                <td>{{ o.title }}</td>
                <td>{{ o.department }}</td>
                <td class="num">{{ o.positions }}</td>
                <td class="num">{{ o.salary | number: '1.2-2' }}</td>
                <td><span class="badge" [class.ok]="o.status === 'Open'">{{ o.status }}</span></td>
                <td>
                  @if (o.status === 'Open') {
                    <button class="btn-del" (click)="closeOpening(o)">Cerrar plaza</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="openings" [total]="openings().length" />

        <h3>Candidatos</h3>
        <form class="inline-form" (ngSubmit)="createCandidate()">
          <select [(ngModel)]="newCandidate.jobOpeningId" name="cop" required>
            <option value="">Plaza…</option>
            @for (o of openings(); track o.id) {
              <option [value]="o.id">{{ o.title }}</option>
            }
          </select>
          <input [(ngModel)]="newCandidate.name" name="cname" placeholder="Nombre" required />
          <input [(ngModel)]="newCandidate.email" name="cemail" placeholder="Email" />
          <input [(ngModel)]="newCandidate.phone" name="cphone" placeholder="Teléfono" style="width:110px" />
          <button type="submit">Registrar</button>
        </form>
        <table>
          <thead><tr><th>Candidato</th><th>Plaza</th><th>Contacto</th><th>Etapa</th><th></th></tr></thead>
          <tbody>
            @for (c of pg.slice('candidates', candidates()); track c.id) {
              <tr>
                <td>{{ c.name }}</td>
                <td>{{ c.jobOpening?.title }}</td>
                <td>{{ c.email }} {{ c.phone }}</td>
                <td><span class="badge" [class.ok]="c.stage === 'Hired'" [class.del]="c.stage === 'Rejected'">{{ c.stage }}</span></td>
                <td>
                  @if (c.stage !== 'Hired' && c.stage !== 'Rejected') {
                    <select [value]="c.stage" [name]="'st-' + c.id" (change)="moveStage(c, $any($event.target).value)">
                      @for (s of candidateStages; track s) {
                        <option [value]="s" [selected]="s === c.stage">{{ s }}</option>
                      }
                    </select>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="candidates" [total]="candidates().length" />
      }

      @if (tab() === 'Evaluaciones') {
        <form class="inline-form" (ngSubmit)="createReview()">
          <select [(ngModel)]="newReview.employeeId" name="remp" required>
            <option value="">Empleado…</option>
            @for (e of employees(); track e.id) {
              <option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</option>
            }
          </select>
          <input [(ngModel)]="newReview.period" name="rper" placeholder="Período (2025-S2)" required style="width:130px" />
          <input [(ngModel)]="newReview.score" name="rscore" type="number" min="0" max="100" placeholder="Puntaje" style="width:80px" />
          <input [(ngModel)]="newReview.reviewer" name="rrev" placeholder="Evaluador" />
          <input [(ngModel)]="newReview.goals" name="rgoals" placeholder="Objetivos" />
          <input [(ngModel)]="newReview.comments" name="rcomm" placeholder="Comentarios" />
          <button type="submit">Registrar</button>
        </form>
        <table>
          <thead><tr><th>Empleado</th><th>Período</th><th class="num">Puntaje</th><th>Calificación</th><th>Evaluador</th><th>Objetivos</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (r of pg.slice('reviews', reviews()); track r.id) {
              <tr>
                <td>{{ r.employee?.firstName }} {{ r.employee?.lastName }}</td>
                <td>{{ r.period }}</td>
                <td class="num">{{ r.score }}</td>
                <td><span class="badge" [class.ok]="r.score >= 75" [class.warn]="r.score >= 60 && r.score < 75" [class.del]="r.score < 60">{{ r.rating }}</span></td>
                <td>{{ r.reviewer }}</td>
                <td>{{ r.goals }}</td>
                <td><span class="badge" [class.ok]="r.status === 'Approved'">{{ r.status }}</span></td>
                <td>
                  @if (r.status === 'Draft') {
                    <button class="btn-ok" (click)="approveReview(r)">Aprobar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="reviews" [total]="reviews().length" />
      }

      @if (tab() === 'SST') {
        <h3>Incidentes y accidentes</h3>
        <form class="inline-form" (ngSubmit)="createIncident()">
          <input [(ngModel)]="newIncident.employeeName" name="iemp" placeholder="Empleado" required />
          <select [(ngModel)]="newIncident.type" name="itype">
            <option>Incidente</option><option>Accidente</option><option>EnfermedadOcupacional</option>
          </select>
          <select [(ngModel)]="newIncident.severity" name="isev">
            <option>Leve</option><option>Moderado</option><option>Grave</option>
          </select>
          <input [(ngModel)]="newIncident.location" name="iloc" placeholder="Lugar" required />
          <input [(ngModel)]="newIncident.description" name="idesc" placeholder="Descripción" required />
          <button type="submit">Reportar</button>
        </form>
        <table>
          <thead><tr><th>Fecha</th><th>Empleado</th><th>Tipo</th><th>Severidad</th><th>Lugar</th><th>Descripción</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (i of pg.slice('incidents', incidents()); track i.id) {
              <tr>
                <td>{{ i.occurredAtUtc | date: 'dd/MM/yyyy' }}</td>
                <td>{{ i.employeeName }}</td>
                <td>{{ i.type }}</td>
                <td><span class="badge" [class.del]="i.severity === 'Grave'" [class.warn]="i.severity === 'Moderado'">{{ i.severity }}</span></td>
                <td>{{ i.location }}</td>
                <td>{{ i.description }}</td>
                <td><span class="badge">{{ i.status }}</span></td>
                <td>
                  @if (i.status === 'Reportado') {
                    <button (click)="investigateIncident(i)">Investigar</button>
                  }
                  @if (i.status !== 'Cerrado') {
                    <button class="btn-ok" (click)="closeIncident(i)">Cerrar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="incidents" [total]="incidents().length" />

        <h3>Capacitaciones</h3>
        <form class="inline-form" (ngSubmit)="createTraining()">
          <input [(ngModel)]="newTraining.title" name="ttitle" placeholder="Título" required />
          <input [(ngModel)]="newTraining.topic" name="ttopic" placeholder="Tema" />
          <input [(ngModel)]="newTraining.scheduledAtUtc" name="tdate" type="datetime-local" required />
          <input [(ngModel)]="newTraining.trainerName" name="ttrainer" placeholder="Capacitador" />
          <input [(ngModel)]="newTraining.attendeeCount" name="tcount" type="number" min="0" placeholder="Asistentes" style="width:110px" />
          <button type="submit">Programar</button>
        </form>
        <table>
          <thead><tr><th>Fecha</th><th>Título</th><th>Tema</th><th>Capacitador</th><th>Asistentes</th><th>Estado</th><th></th></tr></thead>
          <tbody>
            @for (t of pg.slice('trainings', trainings()); track t.id) {
              <tr>
                <td>{{ t.scheduledAtUtc | date: 'dd/MM/yyyy' }}</td>
                <td>{{ t.title }}</td>
                <td>{{ t.topic }}</td>
                <td>{{ t.trainerName }}</td>
                <td>{{ t.attendeeCount }}</td>
                <td><span class="badge" [class.ok]="t.status === 'Realizada'" [class.del]="t.status === 'Cancelada'">{{ t.status }}</span></td>
                <td>
                  @if (t.status === 'Programada') {
                    <button class="btn-ok" (click)="completeTraining(t)">Realizada</button>
                    <button class="btn-del" (click)="cancelTraining(t)">Cancelar</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
        <erp-pager [pg]="pg" key="trainings" [total]="trainings().length" />
      }
    </section>
  `,
  // Estilos compartidos en styles.scss global
})
export class Hr implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly pg = new Pagers();

  protected readonly tabs = ['Empleados', 'Contratos', 'Planillas', 'Conceptos', 'Vacaciones', 'Asistencia', 'Beneficios', 'Evaluaciones', 'Reclutamiento', 'SST'];
  protected readonly tab = signal('Empleados');
  protected readonly employees = signal<Employee[]>([]);
  protected readonly contracts = signal<Contract[]>([]);
  protected readonly payrolls = signal<Payroll[]>([]);
  protected readonly attendances = signal<Attendance[]>([]);
  protected readonly vacations = signal<VacationRequest[]>([]);
  protected readonly concepts = signal<PayrollConcept[]>([]);
  protected readonly balance = signal<VacationBalance | null>(null);
  protected readonly incidents = signal<SafetyIncident[]>([]);
  protected readonly trainings = signal<SafetyTraining[]>([]);
  protected readonly reviews = signal<PerformanceReview[]>([]);
  protected newReview = { employeeId: '', period: '', score: 0, goals: '', comments: '', reviewer: '' };
  protected readonly benefits = signal<EmployeeBenefits[]>([]);
  protected readonly benefitsSemester = signal('');
  protected readonly openings = signal<JobOpening[]>([]);
  protected readonly candidates = signal<Candidate[]>([]);
  protected newOpening = { title: '', department: '', positions: 1, salary: 0, description: '' };
  protected newCandidate = { jobOpeningId: '', name: '', email: '', phone: '', notes: '' };
  protected readonly candidateStages = ['Applied', 'Screening', 'Interview', 'Offer', 'Hired', 'Rejected'];
  protected newIncident = { employeeName: '', type: 'Incidente', severity: 'Leve',
    description: '', location: '' };
  protected newTraining = { title: '', topic: '', scheduledAtUtc: '', trainerName: '', attendeeCount: 0 };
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
    this.http.get<SafetyIncident[]>('/hr/api/sst/incidents').subscribe((x) => this.incidents.set(x));
    this.http.get<SafetyTraining[]>('/hr/api/sst/trainings').subscribe((x) => this.trainings.set(x));
    this.http.get<PerformanceReview[]>('/hr/api/performancereviews').subscribe((x) => this.reviews.set(x));
    this.http.get<{ semester: string; benefits: EmployeeBenefits[] }>('/hr/api/benefits').subscribe((x) => {
      this.benefits.set(x.benefits);
      this.benefitsSemester.set(x.semester);
    });
    this.http.get<JobOpening[]>('/hr/api/recruitment/openings').subscribe((x) => this.openings.set(x));
    this.http.get<Candidate[]>('/hr/api/recruitment/candidates').subscribe((x) => this.candidates.set(x));
  }

  protected createOpening(): void {
    this.http.post<JobOpening>('/hr/api/recruitment/openings', this.newOpening).subscribe((x) => {
      this.openings.update((l) => [x, ...l]);
      this.newOpening = { title: '', department: '', positions: 1, salary: 0, description: '' };
    });
  }

  protected closeOpening(o: JobOpening): void {
    this.http.post(`/hr/api/recruitment/openings/${o.id}/close`, {}).subscribe(() => this.loadAll());
  }

  protected createCandidate(): void {
    if (!this.newCandidate.jobOpeningId || !this.newCandidate.name) return;
    this.http.post<Candidate>('/hr/api/recruitment/candidates', this.newCandidate).subscribe((x) => {
      this.candidates.update((l) => [x, ...l]);
      this.newCandidate = { jobOpeningId: '', name: '', email: '', phone: '', notes: '' };
      this.loadAll();
    });
  }

  protected moveStage(c: Candidate, stage: string): void {
    this.http.post(`/hr/api/recruitment/candidates/${c.id}/stage`, { stage })
      .subscribe({ next: () => this.loadAll(), error: (e) => alert(e.error?.error ?? 'Error') });
  }

  protected candidatesIn(stage: string): Candidate[] {
    return this.candidates().filter((c) => c.stage === stage);
  }

  protected createReview(): void {
    if (!this.newReview.employeeId || !this.newReview.period) return;
    this.http.post<PerformanceReview>('/hr/api/performancereviews', this.newReview).subscribe((x) => {
      this.reviews.update((l) => [x, ...l]);
      this.newReview = { employeeId: '', period: '', score: 0, goals: '', comments: '', reviewer: '' };
      this.loadAll();
    });
  }

  protected approveReview(r: PerformanceReview): void {
    this.http.post(`/hr/api/performancereviews/${r.id}/approve`, {}).subscribe(() => this.loadAll());
  }

  protected createIncident(): void {
    this.http.post<SafetyIncident>('/hr/api/sst/incidents', this.newIncident).subscribe((x) => {
      this.incidents.update((l) => [x, ...l]);
      this.newIncident = { employeeName: '', type: 'Incidente', severity: 'Leve', description: '', location: '' };
    });
  }

  protected investigateIncident(i: SafetyIncident): void {
    this.http.post(`/hr/api/sst/incidents/${i.id}/investigate`, {}).subscribe(() => this.loadAll());
  }

  protected closeIncident(i: SafetyIncident): void {
    const actions = prompt('Acciones correctivas tomadas:') ?? '';
    this.http.post(`/hr/api/sst/incidents/${i.id}/close`, { actionsTaken: actions })
      .subscribe(() => this.loadAll());
  }

  protected createTraining(): void {
    if (!this.newTraining.title || !this.newTraining.scheduledAtUtc) return;
    this.http.post<SafetyTraining>('/hr/api/sst/trainings', {
      ...this.newTraining,
      scheduledAtUtc: new Date(this.newTraining.scheduledAtUtc).toISOString(),
      attendeeCount: Number(this.newTraining.attendeeCount) || 0,
    }).subscribe((x) => {
      this.trainings.update((l) => [x, ...l]);
      this.newTraining = { title: '', topic: '', scheduledAtUtc: '', trainerName: '', attendeeCount: 0 };
    });
  }

  protected completeTraining(t: SafetyTraining): void {
    this.http.post(`/hr/api/sst/trainings/${t.id}/complete`, {}).subscribe(() => this.loadAll());
  }

  protected cancelTraining(t: SafetyTraining): void {
    this.http.post(`/hr/api/sst/trainings/${t.id}/cancel`, {}).subscribe(() => this.loadAll());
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
