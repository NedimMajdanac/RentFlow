import { Component, input } from '@angular/core';

@Component({
  selector: 'app-dash-stat',
  standalone: false,
  template: `
    <ng-template #body>
      <span class="label">{{ label() }}</span>
      @if (lines().length) {
        @for (l of lines(); track l) { <strong class="money">{{ l }}</strong> }
      } @else {
        <strong>{{ value() }}</strong>
      }
      @if (hint()) { <small>{{ hint() }}</small> }
    </ng-template>

    @if (link(); as l) {
      <a class="stat stat--link" [class.stat--warn]="tone() === 'warn'" [class.stat--good]="tone() === 'good'" [routerLink]="l">
        <ng-container *ngTemplateOutlet="body" />
      </a>
    } @else {
      <div class="stat" [class.stat--warn]="tone() === 'warn'" [class.stat--good]="tone() === 'good'">
        <ng-container *ngTemplateOutlet="body" />
      </div>
    }
  `,
  styles: `
    :host { display: block; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    .stat { display: flex; flex-direction: column; gap: 4px; height: 100%; padding: 18px 20px; border: 1px solid #e3e8f3; border-radius: 14px; background: #fff; color: #14213d; text-decoration: none; }
    .stat--link { transition: box-shadow .15s, transform .15s; }
    .stat--link:hover { box-shadow: 0 8px 24px rgba(15, 29, 59, .1); transform: translateY(-2px); }
    .stat--link:focus-visible { outline: 3px solid rgba(33, 88, 216, .4); outline-offset: 2px; }
    .stat--warn { border-color: #f3d58f; background: #fffaf0; }
    .stat--good { border-color: #bfe7cf; background: #f3fbf6; }
    .label { color: #5d6b8a; font-size: 14px; }
    strong { font-size: 30px; line-height: 1.15; font-weight: 800; overflow-wrap: anywhere; }
    strong.money { font-size: 20px; }
    small { color: #5d6b8a; font-size: 13px; line-height: 1.45; overflow-wrap: anywhere; }
    @media (prefers-reduced-motion: reduce) { .stat--link { transition: none; } }
  `,
})
export class DashStatComponent {
  readonly label = input.required<string>();
  readonly value = input<string | number>('');
  readonly lines = input<string[]>([]);
  readonly hint = input('');
  readonly link = input<string | unknown[] | null>(null);
  readonly tone = input<'default' | 'warn' | 'good'>('default');
}