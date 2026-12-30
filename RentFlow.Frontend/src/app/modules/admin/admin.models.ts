import { ListingStatus } from '../listings/listing.models';
import { ListingKind, PropertyType } from '../properties/property.models';
import { RequestStatus } from '../requests/request.models';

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