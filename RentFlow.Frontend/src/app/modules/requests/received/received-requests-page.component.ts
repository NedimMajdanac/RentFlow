import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RequestsSwitchComponent } from '../shared/requests-switch.component';
import { ReceivedRequestsComponent } from './received-requests.component';

@Component({
  selector: 'app-received-requests-page',
  standalone: true,
  imports: [RouterLink, RequestsSwitchComponent, ReceivedRequestsComponent],
  template: `
    <div class="page">
      <header class="head">
        <div>
          <h1>Primljeni zahtjevi</h1>
          <p>Pregledajte zahtjeve za vaše oglase i odlučite o njima.</p>
        </div>
        <a class="btn" routerLink="/my-properties">Moje nekretnine</a>
      </header>

      <div class="switch"><app-requests-switch active="received" /></div>

      <app-received-requests />
    </div>
  `,
  styles: `
    :host { display: block; color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    h1, p { margin: 0; }
    .page { max-width: 1280px; margin: 0 auto; padding: 36px 40px 56px; }
    .head { display: flex; align-items: flex-start; justify-content: space-between; gap: 20px; }
    .head h1 { font-size: 40px; font-weight: 800; letter-spacing: -0.02em; }
    .head p { margin-top: 6px; color: #5d6b8a; font-size: 18px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 46px; padding: 0 26px; border-radius: 10px; background: #2158d8; color: #fff; font-size: 15px; font-weight: 600; text-decoration: none; white-space: nowrap; transition: background .15s; }
    .btn:hover { background: #1b47b0; }
    .switch { margin: 28px 0 18px; }
    @media (max-width: 900px) { .page { padding: 24px 16px 40px; } .head h1 { font-size: 30px; } .head p { font-size: 15px; } }
    @media (max-width: 600px) { .head { flex-direction: column; } }
  `,
})
export class ReceivedRequestsPageComponent {}