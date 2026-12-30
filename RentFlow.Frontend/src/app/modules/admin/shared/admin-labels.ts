import { ListingStatus } from '../../listings/listing.models';
import { ListingKind } from '../../properties/property.models';
import { CONTRACT_STATUS_LABELS, ContractStatus } from '../../contracts/contract.models';
import { SALE_STATUS_LABELS } from '../../sales/sale.models';

export const AGREEMENT_STATUS_PILLS: { value: ContractStatus; label: string }[] = [
  { value: 'Draft', label: 'U pripremi' },
  { value: 'Active', label: 'Aktivni / potpisani' },
  { value: 'Completed', label: 'Završeni' },
  { value: 'Terminated', label: 'Raskinuti' },
];

export const PARTY_LABELS: Record<ListingKind, { first: string; second: string }> = {
  Rent: { first: 'Zakupodavac', second: 'Najmoprimac' },
  Sale: { first: 'Prodavac', second: 'Kupac' },
};

export const LISTING_STATUS_LABELS: Record<ListingStatus, string> = {
  Draft: 'Nacrt',
  Active: 'Aktivan',
  Reserved: 'Rezervisan',
  Rented: 'Iznajmljen',
  Sold: 'Prodan',
  Closed: 'Zatvoren',
};

export const LISTING_STATUS_PILLS = (Object.keys(LISTING_STATUS_LABELS) as ListingStatus[]).map((value) => ({
  value,
  label: LISTING_STATUS_LABELS[value],
}));

export const LISTING_KIND_LABELS: Record<ListingKind, string> = { Rent: 'Najam', Sale: 'Prodaja' };

export const REQUEST_KIND_LABELS: Record<ListingKind, string> = { Rent: 'Najam', Sale: 'Kupovina' };

export function agreementStatusLabel(type: ListingKind, status: ContractStatus): string {
  return (type === 'Sale' ? SALE_STATUS_LABELS : CONTRACT_STATUS_LABELS)[status];
}