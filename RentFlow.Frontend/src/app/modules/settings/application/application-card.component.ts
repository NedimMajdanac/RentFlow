import { Component, computed, input } from '@angular/core';
import { formatTimestamp } from '../../../core/utils/date-utils';
import { AppCurrency, ApplicationInfo } from '../settings.models';
import { currencySymbol, rateText } from '../shared/settings-labels';

/** Read-only: the base currency, the supported currencies with today's rate, and how amounts are rounded. Declared in SettingsModule. */
@Component({
  selector: 'app-application-card',
  standalone: false,
  template: `
    <section class="card" aria-labelledby="app-title">
      <h3 id="app-title">Valute i kursevi</h3>
      <p class="lead">Osnovna valuta je {{ baseSymbol() }}. Kursevi se uzimaju iz kursne liste, a datum uplate određuje koji kurs važi.</p>

      <dl class="rows">
        @for (c of application().currencies; track c.id) {
          <div class="row">
            <dt>{{ c.code }}{{ c.name ? ' – ' + c.name : '' }}</dt>
            <dd>
              <span [class]="'chip ' + (c.isBase || c.rateToBase !== null ? 'chip--ok' : 'chip--warn')">{{ rate(c) }}</span>
              @if (since(c); as s) { <small class="hint">Kurs važi od {{ s }}</small> }
            </dd>
          </div>
        }
      </dl>

      <p class="note">
        Iznosi se zaokružuju na {{ application().amountDecimals }} decimale, komercijalno (0,125 postaje 0,13), jednom, na kraju računa.
        Kurs koji je važio u trenutku evidentiranja čuva se uz svaku uplatu i povrat, pa se kasnija promjena kursa ne odražava na već evidentirane iznose.
      </p>
    </section>
  `,
  styleUrl: '../shared/settings-cards.css',
})
export class ApplicationCardComponent {
  readonly application = input.required<ApplicationInfo>();

  readonly baseSymbol = computed(() => currencySymbol(this.application().baseCurrencyCode));

  rate(c: AppCurrency): string {
    return rateText(c, this.application().baseCurrencyCode);
  }

  since(c: AppCurrency): string {
    return c.rateValidFromUtc ? formatTimestamp(c.rateValidFromUtc) : '';
  }
}