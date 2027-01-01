import { Component, computed, input } from '@angular/core';
import { DashboardParticipant } from '../dashboard.models';
import { agreementHint, moneyLines, nextDueHint, nextDueValue, overdueText } from '../shared/dashboard-format';

@Component({
  selector: 'app-dash-participant',
  standalone: false,
  template: `
    <section class="section" aria-labelledby="dash-part-title">
      <header class="section-head">
        <h2 id="dash-part-title">Moji zahtjevi i ugovori</h2>
        <p>Zahtjevi koje ste poslali i ugovori u kojima ste najmoprimac ili kupac.</p>
      </header>

      <div class="stats">
        <app-dash-stat label="Zahtjevi na čekanju" [value]="data().requests.pending" hint="Čekaju odgovor vlasnika" link="/requests"
                       [tone]="data().requests.pending > 0 ? 'warn' : 'default'" />
        <app-dash-stat label="Prihvaćeni zahtjevi" [value]="data().requests.accepted"
                       [hint]="data().requests.total + ' poslanih ukupno'" link="/requests" />
        <app-dash-stat label="Aktivni ugovori" [value]="data().activeAgreements" [hint]="agreementsHint()" link="/contracts" />
        <app-dash-stat label="Sljedeća rata" [value]="nextValue()" [hint]="nextHint()"
                       [link]="nextLink()" [tone]="data().nextDue?.isOverdue ? 'warn' : 'default'" />
        <app-dash-stat label="Dospjele rate" [value]="overdueValue()" [lines]="overdueLines()" [hint]="overdueHint()"
                       link="/contracts" [tone]="data().overdue.count > 0 ? 'warn' : 'default'" />
        <app-dash-stat label="Uplate na čekanju" [value]="data().paymentsAnnounced"
                       hint="Vlasnik ih još nije potvrdio" link="/transactions" />
      </div>

      <div class="lists">
        <app-dash-requests title="Moji zahtjevi na čekanju" [items]="data().pendingRequestItems" [total]="data().requests.pending"
                           personLabel="Vlasnik" emptyText="Nemate zahtjeva koji čekaju odgovor."
                           allLink="/requests" allLabel="Svi moji zahtjevi" />
        <app-dash-agreements title="Aktivni ugovori" [items]="data().agreementItems" [total]="data().activeAgreements"
                             [today]="today()" [asOwner]="false" emptyText="Nemate aktivnih ugovora."
                             allLink="/contracts" allLabel="Svi ugovori" />
      </div>
    </section>
  `,
  styleUrl: '../shared/dashboard-shared.css',
})
export class DashParticipantComponent {
  readonly data = input.required<DashboardParticipant>();
  readonly today = input.required<string>();

  readonly agreementsHint = computed(() => agreementHint(this.data().draftAgreements, this.data().endingSoon));
  readonly nextValue = computed(() => nextDueValue(this.data().nextDue));
  readonly nextHint = computed(() => nextDueHint(this.data().nextDue));
  readonly nextLink = computed(() => {
    const n = this.data().nextDue;
    return n ? ['/contracts', n.contractId] : null;
  });
  readonly overdueLines = computed(() => moneyLines(this.data().overdue.amounts));
  readonly overdueValue = computed(() => (this.data().overdue.count === 0 ? '0' : ''));
  readonly overdueHint = computed(() => (this.data().overdue.count === 0 ? 'Nema kašnjenja' : overdueText(this.data().overdue)));
}