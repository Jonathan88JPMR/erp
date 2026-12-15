import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';

export interface Company {
  id: string;
  name: string;
  sector: string;
  currency: string;
}

@Injectable({ providedIn: 'root' })
export class TenantService {
  private readonly http = inject(HttpClient);

  /** Empresa seleccionada actualmente (multi-empresa). */
  readonly currentCompany = signal<Company | null>(null);
  readonly companies = signal<Company[]>([]);

  /** Carga las empresas accesibles para el usuario autenticado. */
  loadCompanies(): void {
    this.http.get<Company[]>('/tenant/api/companies/mine').subscribe({
      next: (companies) => {
        this.companies.set(companies);
        const savedId = localStorage.getItem('erp.tenant');
        const saved = companies.find((c) => c.id === savedId);
        if (saved) {
          this.currentCompany.set(saved);
        } else if (companies.length > 0) {
          this.selectCompany(companies[0]);
        }
      },
      error: () => this.companies.set([]),
    });
  }

  selectCompany(company: Company): void {
    this.currentCompany.set(company);
    localStorage.setItem('erp.tenant', company.id);
  }

  selectById(id: string): void {
    const company = this.companies().find((c) => c.id === id);
    if (company) this.selectCompany(company);
  }

  get tenantId(): string | null {
    return this.currentCompany()?.id ?? localStorage.getItem('erp.tenant');
  }
}
