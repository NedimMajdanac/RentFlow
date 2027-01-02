import { Component } from '@angular/core';

/** The frame of the admin area: the title, the tabs and the place for the screen of the selected tab. Declared in AdminModule. */
@Component({
  selector: 'app-admin-panel',
  standalone: false,
  template: `
    <div class="page">
      <header class="head">
        <h1>Administracija</h1>
        <p>Pregled korisnika, oglasa, zahtjeva, ugovora, transakcija i aktivnosti.</p>
      </header>

      <nav class="tabs" aria-label="Administracija">
        <a routerLink="/admin/users" routerLinkActive="tabs--on" ariaCurrentWhenActive="page">Korisnici</a>
        <a routerLink="/admin/listings" routerLinkActive="tabs--on" ariaCurrentWhenActive="page">Oglasi</a>
        <a routerLink="/admin/requests" routerLinkActive="tabs--on" ariaCurrentWhenActive="page">Zahtjevi</a>
        <a routerLink="/admin/agreements" routerLinkActive="tabs--on" ariaCurrentWhenActive="page">Ugovori</a>
        <a routerLink="/admin/transactions" routerLinkActive="tabs--on" ariaCurrentWhenActive="page">Transakcije</a>
        <a routerLink="/admin/activity" routerLinkActive="tabs--on" ariaCurrentWhenActive="page">Aktivnost</a>
      </nav>

      <router-outlet />
    </div>
  `,
  styles: `
    :host { display: block; color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    h1, p { margin: 0; }
    .page { max-width: 1280px; margin: 0 auto; padding: 36px 40px 56px; }
    .head h1 { font-size: 40px; font-weight: 800; letter-spacing: -0.02em; }
    .head p { margin-top: 6px; color: #5d6b8a; font-size: 18px; }
    .tabs { display: inline-flex; flex-wrap: wrap; max-width: 100%; gap: 4px; margin: 28px 0 20px; padding: 4px; border: 1px solid #e3e8f3; border-radius: 10px; background: #fff; }
    .tabs a { padding: 8px 20px; border-radius: 8px; color: #5d6b8a; font-size: 14px; font-weight: 600; text-decoration: none; }
    .tabs a:hover:not(.tabs--on) { background: #f4f7fd; color: #14213d; }
    .tabs a.tabs--on { background: #2158d8; color: #fff; }
    .tabs a:focus-visible { outline: 3px solid rgba(33, 88, 216, .4); outline-offset: 2px; }
    @media (max-width: 900px) { .page { padding: 24px 16px 40px; } .head h1 { font-size: 30px; } .head p { font-size: 15px; } }
  `,
})
export class AdminPanelComponent {}