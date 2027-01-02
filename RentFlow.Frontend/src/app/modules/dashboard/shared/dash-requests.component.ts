import { Component, input } from '@angular/core';
import { formatTimestamp } from '../../../core/utils/date-utils';
import { DashboardRequest } from '../dashboard.models';
import { requestKindLabel, requestPeriod } from './dashboard-format';

@Component({
  selector: 'app-dash-requests',
  standalone: false,
  template: `
    <section class="card" [attr.aria-label]="title()">
      <header class="card__head">
        <h3>{{ title() }}</h3>
        <span class="count">{{ total() }}</span>
      </header>

      @if (items().length) {
        <ul class="list">
          @for (r of items(); track r.id) {
            <li class="item">
              <div class="item__main">
                <strong>{{ r.listingTitle }}</strong>
                <small>{{ personLabel() }}: {{ r.personName }} · {{ sent(r) }}</small>
                @if (period(r); as p) { <small>{{ p }}</small> }
              </div>
              <span [class]="'chip chip--' + r.listingType">{{ kind(r) }}</span>
            </li>
          }
        </ul>
        @if (total() > items().length) { <p class="more">Prikazano {{ items().length }} od {{ total() }}.</p> }
      } @else {
        <p class="empty">{{ emptyText() }}</p>
      }

      <a class="link" [routerLink]="allLink()">{{ allLabel() }}</a>
    </section>
  `,
  styleUrl: './dashboard-shared.css',
})
export class DashRequestsComponent {
  readonly title = input.required<string>();
  readonly items = input.required<DashboardRequest[]>();
  readonly total = input.required<number>();
  readonly personLabel = input.required<string>();
  readonly emptyText = input.required<string>();
  readonly allLink = input.required<string>();
  readonly allLabel = input.required<string>();

  kind(r: DashboardRequest): string {
    return requestKindLabel(r.listingType);
  }

  period(r: DashboardRequest): string {
    return requestPeriod(r);
  }

  sent(r: DashboardRequest): string {
    return formatTimestamp(r.createdAtUtc);
  }
}