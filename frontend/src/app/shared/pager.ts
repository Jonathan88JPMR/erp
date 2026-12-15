import { Component, computed, input, signal, WritableSignal } from '@angular/core';

/**
 * Estado de paginación por tabla, keyable por nombre de lista.
 * Uso en componente: `protected readonly pg = new Pagers();`
 * Uso en template:  `@for (x of pg.slice('clientes', clientes()); ...)`
 *                   `<erp-pager [pg]="pg" key="clientes" [total]="clientes().length" />`
 */
export class Pagers {
  readonly size = 10;
  private readonly pages = new Map<string, WritableSignal<number>>();

  private sig(key: string): WritableSignal<number> {
    let s = this.pages.get(key);
    if (!s) {
      s = signal(1);
      this.pages.set(key, s);
    }
    return s;
  }

  page(key: string): number {
    return this.sig(key)();
  }

  setPage(key: string, n: number): void {
    this.sig(key).set(n);
  }

  pagesOf(key: string, total: number): number {
    return Math.max(1, Math.ceil(total / this.size));
  }

  slice<T>(key: string, items: T[]): T[] {
    const current = Math.min(this.page(key), this.pagesOf(key, items.length));
    return items.slice((current - 1) * this.size, current * this.size);
  }
}

@Component({
  selector: 'erp-pager',
  template: `
    @if (totalPages() > 1) {
      <div class="pager">
        <button [disabled]="page() === 1" (click)="go(-1)" aria-label="Anterior">‹</button>
        @for (n of numbers(); track n) {
          <button [class.active]="n === page()" (click)="pg().setPage(key(), n)">{{ n }}</button>
        }
        <button [disabled]="page() === totalPages()" (click)="go(1)" aria-label="Siguiente">›</button>
      </div>
    }
  `,
  styles: `
    .pager {
      display: flex;
      gap: 0.3rem;
      margin: -0.5rem 0 1rem;
      align-items: center;

      button {
        min-width: 2rem;
        padding: 0.3rem 0.5rem;
        border: 1px solid var(--border);
        background: var(--surface);
        border-radius: 0.4rem;
        cursor: pointer;
        font-size: 0.82rem;
        color: var(--text);

        &:hover:not(:disabled) { border-color: var(--brand); color: var(--brand); }
        &.active { background: var(--brand); color: #fff; border-color: var(--brand); }
        &:disabled { opacity: 0.4; cursor: default; }
      }
    }
  `,
})
export class Pager {
  readonly pg = input.required<Pagers>();
  readonly key = input.required<string>();
  readonly total = input.required<number>();
  /** Máximo de botones numerados visibles. */
  readonly window = 5;

  protected readonly page = computed(() => this.pg().page(this.key()));
  protected readonly totalPages = computed(() => this.pg().pagesOf(this.key(), this.total()));

  protected readonly numbers = computed(() => {
    const total = this.totalPages();
    const half = Math.floor(this.window / 2);
    let start = Math.max(1, this.page() - half);
    const end = Math.min(total, start + this.window - 1);
    start = Math.max(1, end - this.window + 1);
    return Array.from({ length: end - start + 1 }, (_, i) => start + i);
  });

  protected go(delta: number): void {
    this.pg().setPage(this.key(), Math.min(Math.max(1, this.page() + delta), this.totalPages()));
  }
}
