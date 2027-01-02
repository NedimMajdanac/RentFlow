import { ActivityEntityType, ActivityItem, ActivityTypeOption } from '../admin.models';

export interface EntityLink {
  commands: string[];
  queryParams: Record<string, number>;
}

export interface RelatedRecord {
  label: string;
  link: EntityLink | null;
}

export interface ActivityRow {
  item: ActivityItem;
  tone: string;
  related: RelatedRecord | null;
  sameUser: boolean;
}

export interface TypeGroup {
  group: string;
  items: ActivityTypeOption[];
}

const ENTITY_LABELS: Record<ActivityEntityType, string> = {
  User: 'Korisnik',
  Property: 'Nekretnina',
  Listing: 'Oglas',
  Request: 'Zahtjev',
  Contract: 'Ugovor',
  Transaction: 'Uplata',
  Refund: 'Povrat',
};

const GROUP_TONES: Record<string, string> = {
  Račun: 'account',
  Nekretnine: 'property',
  Oglasi: 'listing',
  Zahtjevi: 'request',
  Ugovori: 'contract',
  Uplate: 'payment',
  Povrati: 'refund',
};

export function groupTone(group: string): string {
  return GROUP_TONES[group] ?? 'other';
}

export function entityLabel(type: ActivityEntityType | null, id: number | null): string | null {
  if (!type) return null;
  const label = ENTITY_LABELS[type] ?? type;
  return id === null ? label : `${label} #${id}`;
}


export function entityLink(type: ActivityEntityType | null, id: number | null): EntityLink | null {
  if (id === null) return null;

  if (type === 'Contract') return { commands: ['/admin/agreements'], queryParams: { contractId: id } };
  if (type === 'Transaction') return { commands: ['/transactions/overview/all'], queryParams: { transactionId: id } };
  return null;
}

export function groupTypes(options: readonly ActivityTypeOption[]): TypeGroup[] {
  const groups: TypeGroup[] = [];

  for (const option of options) {
    let group = groups.find((g) => g.group === option.group);
    if (!group) {
      group = { group: option.group, items: [] };
      groups.push(group);
    }
    group.items.push(option);
  }
  return groups;
}

export function toRows(items: readonly ActivityItem[], filteredUserId: number | null): ActivityRow[] {
  return items.map((item) => {
    const label = entityLabel(item.entityType, item.entityId);
    return {
      item,
      tone: groupTone(item.group),
      related: label ? { label, link: entityLink(item.entityType, item.entityId) } : null,
      sameUser: filteredUserId !== null && filteredUserId === item.userId,
    };
  });
}

export function userLabel(user: { fullName: string; email: string | null }): string {
  return user.email ? `${user.fullName} · ${user.email}` : user.fullName;
}