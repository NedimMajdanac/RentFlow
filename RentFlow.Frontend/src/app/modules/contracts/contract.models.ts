import { ListingStatus } from '../listings/listing.models';
import { ListingKind, PropertyType } from '../properties/property.models';
import { RequestParty } from '../requests/request.models';

export type ContractStatus = 'Draft' | 'Active' | 'Completed' | 'Terminated';
export type ContractRole = 'Any' | 'Landlord' | 'Tenant';

export const CONTRACT_STATUS_LABELS: Record<ContractStatus, string> = {
  Draft: 'U pripremi',
  Active: 'Aktivan',
  Completed: 'Završen',
  Terminated: 'Raskinut',
};

export const CONTRACT_STATUS_HINTS: Record<ContractStatus, string> = {
  Draft: 'Čeka aktivaciju',
  Active: 'Najam je u toku',
  Completed: 'Najam je završen',
  Terminated: 'Ugovor je raskinut',
};

export const CONTRACT_STATUS_OPTIONS = (Object.keys(CONTRACT_STATUS_LABELS) as ContractStatus[]).map((value) => ({
  value,
  label: CONTRACT_STATUS_LABELS[value],
}));

export interface ContractProperty {
  propertyId: number;
  listingId: number;
  title: string;
  address: string;
  cityName: string;
  propertyType: PropertyType;
  mainImageUrl: string | null;
}

export interface ContractListItem {
  id: number;
  contractType: ListingKind;
  status: ContractStatus;
  startDate: string;
  endDate: string | null;
  amount: number;
  currencyCode: string;
  deposit: number | null;
  createdAtUtc: string;
  isLandlord: boolean;
  otherPartyName: string;
  property: ContractProperty;
}

export interface ContractListQuery {
  status: ContractStatus | '';
  role: ContractRole;
  propertyId: number | null;
  pageNumber: number;
  pageSize: number;
  type: ListingKind | null;
}

export interface ContractSummary {
  total: number;
  draft: number;
  active: number;
  completed: number;
  terminated: number;
}

export interface ContractDetails {
  id: number;
  requestId: number;
  contractType: ListingKind;
  status: ContractStatus;
  startDate: string;
  endDate: string | null;
  durationDays: number | null;
  durationMonths: number | null;
  amount: number;
  currencyId: number;
  currencyCode: string;
  deposit: number | null;
  createdAtUtc: string;

  isLandlord: boolean;
  isTenant: boolean;

  canEdit: boolean;
  canActivate: boolean;
  canTerminate: boolean;
  canComplete: boolean;

  property: ContractProperty;
  landlord: RequestParty;
  tenant: RequestParty;

  documentNumber: string;
}

export interface ContractTermsBody {
  startDate: string;
  endDate: string;
  amount: number;
  currencyId: number;
  deposit: number | null;
}

export interface CreateContractBody extends ContractTermsBody {
  requestId: number;
}

export interface ContractActionResult {
  status: ContractStatus;
  listingStatus: ListingStatus;
}

export interface TermsInitial {
  start: string;
  end: string;
  amount: string;
  currencyId: number | null;
  currencyCode: string | null;
  deposit: string;
}