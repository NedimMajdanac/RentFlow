export type AdminAction = 'unpublish-listing' | 'close-listing' | 'reject-request' | 'cancel-request';

export interface ActionTexts {
  title: string;
  text: string;
  confirmLabel: string;
  danger: boolean;
  withNote: boolean;
  success: string;
}

export function actionTexts(action: AdminAction): ActionTexts {
  switch (action) {
    case 'unpublish-listing':
      return {
        title: 'Povući oglas?',
        text: 'Oglas postaje nacrt i više nije javan. Zahtjevi na čekanju za ovaj oglas bit će odbijeni.',
        confirmLabel: 'Povuci oglas',
        danger: false,
        withNote: false,
        success: 'Oglas je povučen.',
      };
    case 'close-listing':
      return {
        title: 'Zatvoriti oglas?',
        text: 'Oglas se zatvara i više nije javan. Zahtjevi na čekanju za ovaj oglas bit će odbijeni.',
        confirmLabel: 'Zatvori oglas',
        danger: true,
        withNote: false,
        success: 'Oglas je zatvoren.',
      };
    case 'reject-request':
      return {
        title: 'Odbiti zahtjev?',
        text: 'Podnosilac vidi da je zahtjev odbijen, uz vašu napomenu. Ovo se ne može poništiti.',
        confirmLabel: 'Odbij zahtjev',
        danger: true,
        withNote: true,
        success: 'Zahtjev je odbijen.',
      };
    case 'cancel-request':
      return {
        title: 'Otkazati zahtjev?',
        text: 'Zahtjev se otkazuje. Ako je bio prihvaćen, oglas se ponovo oslobađa. Ovo se ne može poništiti.',
        confirmLabel: 'Otkaži zahtjev',
        danger: true,
        withNote: false,
        success: 'Zahtjev je otkazan.',
      };
  }
}