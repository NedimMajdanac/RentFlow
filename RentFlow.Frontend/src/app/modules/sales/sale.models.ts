import { ContractActionResult, ContractProperty, ContractStatus } from '../contracts/contract.models';
import { ListingStatus } from '../listings/listing.models';
import { RequestParty } from '../requests/request.models';

export type SaleRole = 'Any' | 'Seller' | 'Buyer';

export const SALE_STATUS_LABELS: Record<ContractStatus, string> = {
  Draft: 'U pripremi',
  Active: 'Potpisana',
  Completed: 'Završena',
  Terminated: 'Raskinuta',
};

export const SALE_STATUS_HINTS: Record<ContractStatus, string> = {
  Draft: 'Čeka potpisivanje ugovora',
  Active: 'Čeka evidentiranje prodaje',
  Completed: 'Prodaja je završena',
  Terminated: 'Dogovor je raskinut',
};

export interface SaleListItem {
  id: number;
  status: ContractStatus;
  price: number;
  currencyCode: string;
  agreementDate: string;
  transactionDate: string | null;
  createdAtUtc: string;
  isSeller: boolean;
  otherPartyName: string;
  property: ContractProperty;
}

export interface SaleListQuery {
  status: ContractStatus | '';
  role: SaleRole;
  propertyId: number | null;
  pageNumber: number;
  pageSize: number;
}

export interface SaleDetails {
  id: number;
  requestId: number;
  status: ContractStatus;
  price: number;
  currencyId: number;
  currencyCode: string;
  listingPrice: number;
  listingCurrencyCode: string;
  listingNegotiable: boolean;
  agreementDate: string;
  transactionDate: string | null;
  createdAtUtc: string;

  isSeller: boolean;
  isBuyer: boolean;

  canEdit: boolean;
  canActivate: boolean;
  canComplete: boolean;
  canTerminate: boolean;

  property: ContractProperty;
  seller: RequestParty;
  buyer: RequestParty;

  documentNumber: string;
}

export interface SaleTermsBody {
  price: number;
  currencyId: number;
}

export interface CreateSaleBody extends SaleTermsBody {
  requestId: number;
}

export interface CompleteSaleResult {
  status: ContractStatus;
  listingStatus: ListingStatus;
  transactionDate: string;
}

export interface SaleInitial {
  price: string;
  currencyId: number | null;
  currencyCode: string | null;
}

export type { ContractActionResult };