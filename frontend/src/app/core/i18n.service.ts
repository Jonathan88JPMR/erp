import { Injectable, signal } from '@angular/core';

export type Language = 'es' | 'en';

const ES: Record<string, string> = {
  'app.title': 'ERP',
  'nav.dashboard': 'Panel de Control',
  'nav.accounting': 'Contabilidad',
  'nav.finance': 'Finanzas',
  'nav.logistics': 'Logística',
  'nav.hr': 'Recursos Humanos',
  'nav.treasury': 'Tesorería',
  'nav.sales': 'Ventas',
  'nav.crm': 'CRM Inmobiliario',
  'nav.systems': 'Sistemas',
  'common.logout': 'Cerrar sesión',
  'common.noCompanies': 'Sin empresas',
  'common.language': 'Idioma',
  'login.title': 'Iniciar sesión',
  'login.subtitle': 'Inicia sesión para continuar',
  'login.loading': 'Ingresando…',
  'login.user': 'Usuario',
  'login.password': 'Contraseña',
  'login.submit': 'Ingresar',
  'login.error': 'Credenciales inválidas',
  'dashboard.title': 'Panel de Control',
  'dashboard.customers': 'Clientes',
  'dashboard.opportunities': 'Oportunidades abiertas',
  'dashboard.receivables': 'CxC pendientes',
  'dashboard.employees': 'Empleados',
  'dashboard.draftEntries': 'Asientos borrador',
  'dashboard.notifications': 'Notificaciones',
};

const EN: Record<string, string> = {
  'app.title': 'ERP',
  'nav.dashboard': 'Dashboard',
  'nav.accounting': 'Accounting',
  'nav.finance': 'Finance',
  'nav.logistics': 'Logistics',
  'nav.hr': 'Human Resources',
  'nav.treasury': 'Treasury',
  'nav.sales': 'Sales',
  'nav.crm': 'Real Estate CRM',
  'nav.systems': 'Systems',
  'common.logout': 'Sign out',
  'common.noCompanies': 'No companies',
  'common.language': 'Language',
  'login.title': 'Sign in',
  'login.subtitle': 'Sign in to continue',
  'login.loading': 'Signing in…',
  'login.user': 'Username',
  'login.password': 'Password',
  'login.submit': 'Sign in',
  'login.error': 'Invalid credentials',
  'dashboard.title': 'Dashboard',
  'dashboard.customers': 'Customers',
  'dashboard.opportunities': 'Open opportunities',
  'dashboard.receivables': 'Pending receivables',
  'dashboard.employees': 'Employees',
  'dashboard.draftEntries': 'Draft journal entries',
  'dashboard.notifications': 'Notifications',
};

const DICTS: Record<Language, Record<string, string>> = { es: ES, en: EN };

/** i18n runtime ligero: signal de idioma + traducción por clave. Persiste en localStorage. */
@Injectable({ providedIn: 'root' })
export class I18nService {
  readonly lang = signal<Language>(this.restore());

  t(key: string): string {
    return DICTS[this.lang()][key] ?? DICTS.es[key] ?? key;
  }

  setLang(lang: Language): void {
    this.lang.set(lang);
    localStorage.setItem('erp.lang', lang);
    document.documentElement.lang = lang;
  }

  private restore(): Language {
    const stored = localStorage.getItem('erp.lang');
    if (stored === 'en' || stored === 'es') return stored;
    return navigator.language.startsWith('en') ? 'en' : 'es';
  }
}
