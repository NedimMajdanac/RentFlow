import { ListingStatus } from '../listings/listing.models';
import { ListingKind, PropertyType } from '../properties/property.models';
import { RequestStatus } from '../requests/request.models';
import { ContractStatus } from '../contracts/contract.models';

export interface AdminAgreement {
  id: number;
  contractType: ListingKind;
  documentNumber: string;
  status: ContractStatus;
  startDate: string;
  endDate: string | null;
  completedOn: string | null;
  amount: number;
  currencyCode: string;
  deposit: number | null;
  propertyId: number;
  propertyTitle: string;
  cityName: string;
  firstPartyId: number;
  firstPartyName: string;
  secondPartyId: number;
  secondPartyName: string;
  createdAtUtc: string;
  paymentCount: number;
  refundCount: number;
}

export interface AdminListing {
  id: number;
  title: string;
  listingType: ListingKind;
  status: ListingStatus;
  price: number;
  currencyCode: string;
  propertyType: PropertyType;
  cityName: string;
  ownerId: number;
  ownerName: string;
  createdAtUtc: string;
  canUnpublish: boolean;
  canClose: boolean;
}

export interface AdminRequest {
  id: number;
  status: RequestStatus;
  listingType: ListingKind;
  message: string | null;
  desiredStartDate: string | null;
  desiredEndDate: string | null;
  createdAtUtc: string;
  respondedAtUtc: string | null;
  responseNote: string | null;
  listingId: number;
  listingTitle: string;
  listingStatus: ListingStatus;
  requesterId: number;
  requesterName: string;
  ownerId: number;
  ownerName: string;
  canReject: boolean;
  canCancel: boolean;
}

export interface AdminListingActionResult {
  status: ListingStatus;
}

export interface AdminRequestActionResult {
  status: RequestStatus;
  listingStatus: ListingStatus;
  respondedAtUtc: string | null;
}

/** One user in the admin list (GET /api/admin/users). */
export interface AdminUser {
  id: number;
  fullName: string;
  email: string;
  city: string | null;
  isAdmin: boolean;
  isEnabled: boolean;
  isVerified: boolean;
  profileImageUrl: string | null;
  createdAtUtc: string;
}

export type ActivityEntityType = 'User' | 'Property' | 'Listing' | 'Request' | 'Contract' | 'Transaction' | 'Refund';

export interface ActivityItem {
  id: number;
  userId: number;
  userName: string;
  actorIsAdmin: boolean;
  type: string;
  typeLabel: string;
  group: string;
  description: string;
  entityType: ActivityEntityType | null;
  entityId: number | null;
  occurredAtUtc: string;
}

export interface ActivityTypeOption {
  value: string;
  label: string;
  group: string;
}

export interface ActivityUser {
  id: number;
  fullName: string;
  email: string | null;
}

export interface ActivityFilters {
  userId: number | null;
  type: string;
  from: string;
  to: string;
}

export const EMPTY_ACTIVITY_FILTERS: ActivityFilters = { userId: null, type: '', from: '', to: '' };