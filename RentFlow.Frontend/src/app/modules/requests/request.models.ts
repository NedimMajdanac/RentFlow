import { ListingStatus } from '../listings/listing.models';
import { ListingKind, PropertyType } from '../properties/property.models';

export type RequestStatus = 'Pending' | 'Accepted' | 'Rejected' | 'Cancelled';

export const REQUEST_STATUS_LABELS: Record<RequestStatus, string> = {
  Pending: 'Na čekanju',
  Accepted: 'Prihvaćen',
  Rejected: 'Odbijen',
  Cancelled: 'Otkazan',
};

export const REQUEST_STATUS_HINTS: Record<RequestStatus, string> = {
  Pending: 'Čeka odgovor vlasnika',
  Accepted: 'Vlasnik je prihvatio zahtjev',
  Rejected: 'Vlasnik je odbio zahtjev',
  Cancelled: 'Zahtjev je otkazan',
};

export const RECEIVED_STATUS_HINTS: Record<RequestStatus, string> = {
  Pending: 'Čeka vašu odluku',
  Accepted: 'Prihvatili ste zahtjev',
  Rejected: 'Odbili ste zahtjev',
  Cancelled: 'Podnosilac je otkazao zahtjev',
};

export const REQUEST_STATUS_OPTIONS = (Object.keys(REQUEST_STATUS_LABELS) as RequestStatus[]).map((value) => ({
  value,
  label: REQUEST_STATUS_LABELS[value],
}));

export interface CreateRequestBody {
  listingId: number;
  message: string | null;
  desiredStartDate: string | null;
  desiredEndDate: string | null;
}

export interface CreateRequestResult {
  id: number;
  status: RequestStatus;
  listingType: ListingKind;
  createdAtUtc: string;
}

export interface RequestListing {
  id: number;
  propertyId: number;
  title: string;
  listingType: ListingKind;
  status: ListingStatus;
  price: number;
  currencyCode: string;
  propertyType: PropertyType;
  cityName: string;
  mainImageUrl: string | null;
}

export interface MyRequest {
  id: number;
  status: RequestStatus;
  message: string | null;
  desiredStartDate: string | null;
  desiredEndDate: string | null;
  createdAtUtc: string;
  respondedAtUtc: string | null;
  responseNote: string | null;
  canCancel: boolean;
  contractId: number | null;
  ownerName: string;
  listing: RequestListing;
}

export interface MyRequestsQuery {
  status: RequestStatus | '';
  listingType: ListingKind | '';
  pageNumber: number;
  pageSize: number;
}


export interface RequestContact {
  phone: string | null;
  email: string;
}

export interface RequestParty {
  id: number;
  name: string;
  isVerified: boolean;
  profileImageUrl: string | null;
  memberSinceUtc: string;
  contact?: RequestContact | null;
}

export interface ReceivedRequest {
  id: number;
  status: RequestStatus;
  message: string | null;
  desiredStartDate: string | null;
  desiredEndDate: string | null;
  createdAtUtc: string;
  respondedAtUtc: string | null;
  responseNote: string | null;
  canRespond: boolean;
  contractId: number | null;
  requester: RequestParty;
  listing: RequestListing;
}

export interface ReceivedQuery {
  status: RequestStatus | '';
  propertyId: number | null;
  pageNumber: number;
  pageSize: number;
}

export interface RequestSummary {
  total: number;
  pending: number;
  accepted: number;
  rejected: number;
  cancelled: number;
}

export interface RequestDetails {
  id: number;
  status: RequestStatus;
  message: string | null;
  desiredStartDate: string | null;
  desiredEndDate: string | null;
  createdAtUtc: string;
  respondedAtUtc: string | null;
  responseNote: string | null;
  isRequester: boolean;
  isOwner: boolean;
  canCancel: boolean;
  canRespond: boolean;
  canAccept: boolean;
  acceptBlockedReason: string | null;
  canCreateContract: boolean;
  contractId: number | null;
  listing: RequestListing;
  requester: RequestParty;
  owner: RequestParty;
  canCreateSale: boolean;
}

export interface DecisionResult {
  status: RequestStatus;
  listingStatus: ListingStatus;
  respondedAtUtc: string | null;
}