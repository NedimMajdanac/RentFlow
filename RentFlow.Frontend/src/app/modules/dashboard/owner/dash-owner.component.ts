import { Component, computed, input } from '@angular/core';
import { DashboardOwner } from '../dashboard.models';
import { agreementHint, listingBreakdown, moneyLines, overdueText, propertyBreakdown } from '../shared/dashboard-format';

@Component({
  selector: 'app-dash-owner',
  standalone: false,
  template: `
    <section class="section" aria-labelledby="dash-owner-title">
      <header class="section-head">
        <h2 id="dash-owner-title">Moje nekretnine</h2>
        <p>Vaše nekretnine, oglasi, zahtjevi i ugovori u kojima ste vlasnik.</p>
      </header>

      <div class="stats">
        <app-dash-stat label="Nekretnine" [value]="data().properties.total" [hint]="propertyHint()" link="/my-properties" />
        <app-dash-stat label="Aktivni oglasi" [value]="data().listings.active" [hint]="listingHint()" link="/my-properties" />
        <app-dash-stat label="Pregledi oglasa" [value]="data().viewsLast30Days" hint="U posljednjih 30 dana" />
        <app-dash-stat label="Zahtjevi na čekanju" [value]="data().pendingRequests"
                       hint="Čekaju vašu odluku" link="/requests/received"
                       [tone]="data().pendingRequests > 0 ? 'warn' : 'default'" />
        <app-dash-stat label="Aktivni ugovori" [value]="data().activeAgreements" [hint]="agreementsHint()" link="/contracts" />
        <app-dash-stat label="Uplate za potvrdu" [value]="data().paymentsToConfirm"
                       hint="Prijavili su ih najmoprimci ili kupci" link="/transactions"
                       [tone]="data().paymentsToConfirm > 0 ? 'warn' : 'default'" />
        <app-dash-stat label="Dospjele rate" [value]="overdueValue()" [lines]="overdueLines()" [hint]="overdueHint()"
                       link="/contracts" [tone]="data().overdue.count > 0 ? 'warn' : 'default'" />
      </div>

      <div class="lists">
        <app-dash-requests title="Zahtjevi na čekanju" [items]="data().pendingRequestItems" [total]="data().pendingRequests"
                           personLabel="Podnosilac" emptyText="Nema zahtjeva koji čekaju vašu odluku."
                           allLink="/requests/received" allLabel="Svi primljeni zahtjevi" />
        <app-dash-agreements title="Aktivni ugovori" [items]="data().agreementItems" [total]="data().activeAgreements"
                             [today]="today()" [asOwner]="true" emptyText="Nemate aktivnih ugovora."
                             allLink="/contracts" allLabel="Svi ugovori" />
      </div>
    </section>
  `,
  styleUrl: '../shared/dashboard-shared.css',
})
export class DashOwnerComponent {
  readonly data = input.required<DashboardOwner>();
  readonly today = input.required<string>();

  readonly propertyHint = computed(() => propertyBreakdown(this.data().properties));
  readonly listingHint = computed(() => listingBreakdown(this.data().listings) || 'Nema drugih oglasa');
  readonly agreementsHint = computed(() => agreementHint(this.data().draftAgreements, this.data().endingSoon));
  readonly overdueLines = computed(() => moneyLines(this.data().overdue.amounts));
  readonly overdueValue = computed(() => (this.data().overdue.count === 0 ? '0' : ''));
  readonly overdueHint = computed(() => (this.data().overdue.count === 0 ? 'Nema kašnjenja' : overdueText(this.data().overdue)));
}