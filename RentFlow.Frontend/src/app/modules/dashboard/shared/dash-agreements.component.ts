import { Component, input } from '@angular/core';
import { formatDateOnly } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { DashboardAgreement } from '../dashboard.models';
import { agreementKindLabel, agreementLink, endsText, otherPartyLabel } from './dashboard-format';

@Component({
  selector: 'app-dash-agreements',
  standalone: false,
  template: `
    <section class="card" [attr.aria-label]="title()">
      <header class="card__head">
        <h3>{{ title() }}</h3>
        <span class="count">{{ total() }}</span>
      </header>

      @if (items().length) {
        <ul class="list">
          @for (a of items(); track a.id) {
            <li class="item">
              <div class="item__main">
                <a [routerLink]="link(a)">{{ a.propertyTitle }}</a>
                <small>{{ a.documentNumber }} · {{ party(a) }}: {{ a.otherPartyName }}</small>
                <small>{{ money(a) }}@if (a.contractType === 'Rent') { / mj.} · {{ period(a) }}</small>
                @if (ends(a); as e) { <small [class.soon]="a.endsSoon">{{ e }}</small> }
              </div>
              <span [class]="'chip chip--' + a.contractType">{{ kind(a) }}</span>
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
export class DashAgreementsComponent {
  readonly title = input.required<string>();
  readonly items = input.required<DashboardAgreement[]>();
  readonly total = input.required<number>();
  readonly today = input.required<string>();
  readonly asOwner = input.required<boolean>();
  readonly emptyText = input.required<string>();
  readonly allLink = input.required<string>();
  readonly allLabel = input.required<string>();

  link(a: DashboardAgreement): (string | number)[] {
    return agreementLink(a);
  }

  kind(a: DashboardAgreement): string {
    return agreementKindLabel(a.contractType);
  }

  party(a: DashboardAgreement): string {
    return otherPartyLabel(a.contractType, this.asOwner());
  }

  ends(a: DashboardAgreement): string | null {
    return endsText(a, this.today());
  }

  money(a: DashboardAgreement): string {
    return formatMoney(a.amount, a.currencyCode);
  }

  period(a: DashboardAgreement): string {
    return a.endDate ? `${formatDateOnly(a.startDate)} – ${formatDateOnly(a.endDate)}` : `od ${formatDateOnly(a.startDate)}`;
  }
}