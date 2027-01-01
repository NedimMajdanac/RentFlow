import { Component, computed, input } from '@angular/core';
import { formatTimestamp } from '../../../core/utils/date-utils';
import { SettingsAccount } from '../settings.models';
import { roleLabel, verifiedText } from '../shared/settings-labels';

@Component({
  selector: 'app-account-card',
  standalone: false,
  template: `
    <section class="card" aria-labelledby="acc-title">
      <h3 id="acc-title">Podaci računa</h3>
      <p class="lead">Ime, kontakt podaci i slike mijenjaju se na profilu.</p>

      <dl class="rows">
        <div class="row"><dt>Ime i prezime</dt><dd>{{ account().fullName }}</dd></div>
        <div class="row"><dt>Email</dt><dd>{{ account().email }}</dd></div>
        <div class="row"><dt>Uloga</dt><dd><span class="chip">{{ role() }}</span></dd></div>
        <div class="row">
          <dt>Verifikacija</dt>
          <dd><span [class]="'chip ' + (account().isVerified ? 'chip--ok' : 'chip--warn')">{{ account().isVerified ? 'Verifikovan' : 'Nije verifikovan' }}</span></dd>
        </div>
        <div class="row"><dt>Član od</dt><dd>{{ since() }}</dd></div>
      </dl>

      <p class="note">{{ verified() }}</p>

      <div class="actions"><a class="btn btn--light" routerLink="/profile">Uredi profil</a></div>
    </section>
  `,
  styleUrl: '../shared/settings-cards.css',
})
export class AccountCardComponent {
  readonly account = input.required<SettingsAccount>();

  readonly role = computed(() => roleLabel(this.account().isAdmin));
  readonly verified = computed(() => verifiedText(this.account().isVerified));
  readonly since = computed(() => formatTimestamp(this.account().memberSinceUtc));
}