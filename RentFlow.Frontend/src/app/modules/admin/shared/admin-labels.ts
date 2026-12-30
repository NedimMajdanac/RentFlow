import { ListingStatus } from '../../listings/listing.models';
import { ListingKind } from '../../properties/property.models';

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