import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth.service';
import { I18nService, Language } from './core/i18n.service';
import { TenantService } from './core/tenant.service';
import { TranslatePipe } from './core/translate.pipe';

interface MenuItem {
  labelKey: string;
  route: string;
  module: string;
}

const MENU: MenuItem[] = [
  { labelKey: 'nav.dashboard', route: '/dashboard', module: 'dashboard' },
  { labelKey: 'nav.accounting', route: '/contabilidad', module: 'accounting' },
  { labelKey: 'nav.finance', route: '/finanzas', module: 'finance' },
  { labelKey: 'nav.logistics', route: '/logistica', module: 'logistics' },
  { labelKey: 'nav.hr', route: '/rrhh', module: 'hr' },
  { labelKey: 'nav.treasury', route: '/tesoreria', module: 'treasury' },
  { labelKey: 'nav.sales', route: '/ventas', module: 'sales' },
  { labelKey: 'nav.crm', route: '/crm', module: 'crm' },
  { labelKey: 'nav.systems', route: '/sistemas', module: 'systems' },
];

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TranslatePipe],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly tenant = inject(TenantService);
  protected readonly i18n = inject(I18nService);

  /** Menú lateral abierto (solo afecta móvil/tablet). */
  protected readonly menuOpen = signal(false);

  setLang(event: Event): void {
    this.i18n.setLang((event.target as HTMLSelectElement).value as Language);
  }

  /** Menú filtrado por permisos del JWT ("*" o "modulo.*") y por los
      feature flags del rubro de la empresa activa. */
  readonly visibleMenu = computed(() =>
    MENU.filter(
      (m) =>
        m.module === 'dashboard' ||
        (this.auth.hasModule(m.module) && this.tenant.isModuleEnabled(m.module)),
    ),
  );

  constructor() {
    // Recargar empresas cada vez que el estado de sesión cambia a autenticado.
    effect(() => {
      if (this.auth.isLoggedIn()) this.tenant.loadCompanies();
    });
  }

  ngOnInit(): void {
    if (this.auth.isLoggedIn()) this.tenant.loadCompanies();
  }
}
