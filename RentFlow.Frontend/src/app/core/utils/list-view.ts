import { ListViewMode } from '../services/user-settings.service';


export function viewFromPreference<T>(preference: ListViewMode | null, modes: { cards: T; list: T }): T | null {
  if (preference === null) return null;
  return preference === 'List' ? modes.list : modes.cards;
}