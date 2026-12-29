import { Component, input } from '@angular/core';

@Component({
  selector: 'app-transactions-switch',
  standalone: false,
  template: `
    <nav class="seg" aria-label="Vrsta transakcija">
      <a routerLink="/transactions" [class.seg--on]="active() === 'payments'" [attr.aria-current]="active() === 'payments' ? 'page' : null">Uplate</a>
      <a routerLink="/transactions/refunds" [class.seg--on]="active() === 'refunds'" [attr.aria-current]="active() === 'refunds' ? 'page' : null">Povrati</a>
      <a routerLink="/transactions/overview" [class.seg--on]="active() === 'overview'" [attr.aria-current]="active() === 'overview' ? 'page' : null">Pregled</a>
    </nav>
  `,
  styles: `
    :host { display: block; }
    .seg { display: inline-flex; gap: 4px; padding: 4px; border: 1px solid #e3e8f3; border-radius: 10px; background: #fff; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    .seg a { padding: 8px 20px; border-radius: 8px; color: #5d6b8a; font-size: 14px; font-weight: 600; text-decoration: none; }
    .seg a:hover:not(.seg--on) { background: #f4f7fd; color: #14213d; }
    .seg a.seg--on { background: #2158d8; color: #fff; }
    .seg a:focus-visible { outline: 3px solid rgba(33, 88, 216, .4); outline-offset: 2px; }
  `,
})
export class TransactionsSwitchComponent {
  readonly active = input.required<'payments' | 'refunds' | 'overview'>();
}