    import { Component, computed, input } from '@angular/core';
import { formatDateOnly } from '../../../core/utils/date-utils';
import { incomingLines, netLines, outgoingLines } from '../../ledger/shared/ledger-format';
import { DashboardFinance } from '../dashboard.models';

/** Money in and out, this month and in total, per currency. Declared in DashboardModule. */
@Component({
  selector: 'app-dash-finance',
  standalone: false,
  template: `
    <section class="section" aria-labelledby="dash-fin-title">
      <header class="section-head">
        <h2 id="dash-fin-title">Finansije</h2>
        <p>Potvrđene uplate i povrati. Valute se ne sabiraju.</p>
      </header>

      @if (empty()) {
        <div class="card"><p class="empty">Još nema potvrđenih uplata ni povrata.</p></div>
      } @else {
        <div class="lists">
          <section class="card" aria-label="Ovaj mjesec">
            <header class="card__head"><h3>Ovaj mjesec</h3><span class="count">od {{ since() }}</span></header>
            <ng-container *ngTemplateOutlet="block; context: { $implicit: month() }" />
          </section>

          <section class="card" aria-label="Ukupno">
            <header class="card__head"><h3>Ukupno</h3></header>
            <ng-container *ngTemplateOutlet="block; context: { $implicit: all() }" />
          </section>
        </div>
        <a class="link more-link" routerLink="/transactions/overview">Pregled svih transakcija</a>
      }

      <ng-template #block let-b>
        <dl class="money-rows">
          <div><dt>Dolazni novac</dt><dd>@for (l of b.incoming; track l) { <span>{{ l }}</span> } @empty { <span>—</span> }</dd></div>
          <div><dt>Odlazni novac</dt><dd>@for (l of b.outgoing; track l) { <span>{{ l }}</span> } @empty { <span>—</span> }</dd></div>
          <div class="net"><dt>Saldo</dt><dd>@for (l of b.net; track l) { <span>{{ l }}</span> } @empty { <span>—</span> }</dd></div>
        </dl>
      </ng-template>
    </section>
  `,
  styleUrls: ['../shared/dashboard-shared.css'],
  styles: `
    .money-rows { display: grid; gap: 0; margin: 0; }
    .money-rows div { display: flex; align-items: flex-start; justify-content: space-between; gap: 16px; padding: 10px 0; border-top: 1px solid #eef1f8; font-size: 14px; }
    .money-rows div:first-child { border-top: 0; padding-top: 0; }
    dt { color: #5d6b8a; }
    dd { display: flex; flex-direction: column; align-items: flex-end; gap: 2px; margin: 0; font-weight: 700; text-align: right; }
    .net dd { font-size: 16px; }
    .more-link { display: inline-block; margin-top: 14px; }
  `,
})
export class DashFinanceComponent {
  readonly finance = input.required<DashboardFinance>();

  readonly since = computed(() => formatDateOnly(this.finance().monthStart));
  readonly month = computed(() => this.lines(this.finance().thisMonth));
  readonly all = computed(() => this.lines(this.finance().allTime));
  readonly empty = computed(() => this.finance().allTime.length === 0);

  private lines(totals: DashboardFinance['thisMonth']) {
    return { incoming: incomingLines(totals), outgoing: outgoingLines(totals), net: netLines(totals) };
  }
}