import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-requests-switch',
  standalone: true,
  imports: [RouterLink],
  template: `
    <nav class="seg" aria-label="Vrsta zahtjeva">
      <a routerLink="/requests" [class.seg--on]="active() === 'sent'" [attr.aria-current]="active() === 'sent' ? 'page' : null">Poslani</a>
      <a routerLink="/requests/received" [class.seg--on]="active() === 'received'" [attr.aria-current]="active() === 'received' ? 'page' : null">Primljeni</a>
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
export class RequestsSwitchComponent {
  readonly active = input.required<'sent' | 'received'>();
}