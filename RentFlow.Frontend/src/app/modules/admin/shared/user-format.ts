/** "Amir Hadžić" -> "AH" */
export function initials(name: string): string {
  return name.split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w.charAt(0).toUpperCase()).join('');
}

export function roleLabel(isAdmin: boolean): string {
  return isAdmin ? 'Administrator' : 'Korisnik';
}

export function statusLabel(isEnabled: boolean): string {
  return isEnabled ? 'Aktivan' : 'Onemogućen';
}

/** A city that was not entered is shown as a dash. */
export function cityLabel(city: string | null): string {
  return city?.trim() ? city.trim() : '—';
}