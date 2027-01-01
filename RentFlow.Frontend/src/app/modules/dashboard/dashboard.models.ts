import { ContractStatus } from '../contracts/contract.models';
import { LedgerCurrencyTotal } from '../ledger/ledger.models';
import { ListingKind } from '../properties/property.models';

export interface DashboardMoney {
  currencyCode: string;
  amount: number;
}

export interface DashboardOverdue {
  count: number;
  amounts: DashboardMoney[];
}

export interface DashboardNextDue {
  contractId: number;
  propertyTitle: string;
  dueDate: string;
  remaining: number;
  currencyCode: string;
  isOverdue: boolean;
}

export interface PropertyStatusCounts {
  total: number;
  free: number;
  draft: number;
  active: number;
  reserved: number;
  rented: number;
  sold: number;
}

export interface ListingStatusCounts {
  total: number;
  draft: number;
  active: number;
  reserved: number;
  rented: number;
  sold: number;
  closed: number;
}

export interface RequestStatusCounts {
  total: number;
  pending: number;
  accepted: number;
  rejected: number;
  cancelled: number;
}

export interface DashboardRequest {
  id: number;
  listingId: number;
  listingTitle: string;
  listingType: ListingKind;
  personName: string;
  createdAtUtc: string;
  desiredStartDate: string | null;
  desiredEndDate: string | null;
}

export interface DashboardAgreement {
  id: number;
  contractType: ListingKind;
  documentNumber: string;
  status: ContractStatus;
  propertyTitle: string;
  otherPartyName: string;
  startDate: string;
  endDate: string | null;
  amount: number;
  currencyCode: string;
  endsSoon: boolean;
}

export interface DashboardOwner {
  properties: PropertyStatusCounts;
  listings: ListingStatusCounts;
  viewsLast30Days: number;
  pendingRequests: number;
  pendingRequestItems: DashboardRequest[];
  activeAgreements: number;
  draftAgreements: number;
  endingSoon: number;
  agreementItems: DashboardAgreement[];
  paymentsToConfirm: number;
  overdue: DashboardOverdue;
}

export interface DashboardParticipant {
  requests: RequestStatusCounts;
  pendingRequestItems: DashboardRequest[];
  activeAgreements: number;
  draftAgreements: number;
  endingSoon: number;
  agreementItems: DashboardAgreement[];
  paymentsAnnounced: number;
  overdue: DashboardOverdue;
  nextDue: DashboardNextDue | null;
}

export interface DashboardFinance {
  monthStart: string;
  thisMonth: LedgerCurrencyTotal[];
  allTime: LedgerCurrencyTotal[];
}

export interface DashboardData {
  firstName: string;
  today: string;
  isOwner: boolean;
  isParticipant: boolean;
  isAdmin: boolean;
  owner: DashboardOwner | null;
  participant: DashboardParticipant | null;
  finance: DashboardFinance;
}