import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';

export interface Company {
  id: string;
  name: string;
  sector: string;
  currency: string;
  displayName?: string;
  logoData?: string;
  primaryColor?: string;
  secondaryColor?: string;
  featureFlags?: string;
}

const DEFAULT_PRIMARY = '#4f46e5';
const DEFAULT_SECONDARY = '#0ea5e9';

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
          this.applyBranding(saved);
        } else if (companies.length > 0) {
          this.selectCompany(companies[0]);
        }
      },
      error: () => this.companies.set([]),
    });
  }

  selectCompany(company: Company): void {
    this.currentCompany.set(company);
    this.applyBranding(company);
    localStorage.setItem('erp.tenant', company.id);
  }

  selectById(id: string): void {
    const company = this.companies().find((c) => c.id === id);
    if (company) this.selectCompany(company);
  }

  get tenantId(): string | null {
    return this.currentCompany()?.id ?? localStorage.getItem('erp.tenant');
  }

  /** FeatureFlags de la empresa actual (módulos/opciones activos por rubro). */
  readonly flags = computed<Record<string, unknown>>(() => {
    try {
      return JSON.parse(this.currentCompany()?.featureFlags ?? '{}');
    } catch {
      return {};
    }
  });

  /** Un módulo/opción está activo si FeatureFlags.modules lo marca true;
      sin clave "modules" (o vacía) todo está activo (compatibilidad). */
  isModuleEnabled(module: string): boolean {
    const mods = this.flags()['modules'] as Record<string, boolean> | undefined;
    if (!mods || Object.keys(mods).length === 0) return true;
    return mods[module] === true;
  }

  /** Aplica los colores de la empresa como CSS variables en :root. */
  private applyBranding(company: Company): void {
    const root = document.documentElement;
    const primary = company.primaryColor || DEFAULT_PRIMARY;
    const accent = company.secondaryColor || DEFAULT_SECONDARY;
    root.style.setProperty('--brand', primary);
    root.style.setProperty('--brand-dark', this.darken(primary, 0.15));
    root.style.setProperty('--accent', accent);
  }

  /** Oscurece un color hex para el estado hover/activo. */
  private darken(hex: string, amount: number): string {
    const m = /^#?([0-9a-f]{6})$/i.exec(hex);
    if (!m) return hex;
    const n = parseInt(m[1], 16);
    const f = (v: number) => Math.max(0, Math.round(v * (1 - amount)));
    const r = f((n >> 16) & 255);
    const g = f((n >> 8) & 255);
    const b = f(n & 255);
    return `#${((r << 16) | (g << 8) | b).toString(16).padStart(6, '0')}`;
  }
}
