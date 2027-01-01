import { Preferences } from '../../core/services/user-settings.service';

export type { ListViewMode, Preferences } from '../../core/services/user-settings.service';

export interface SettingsAccount {
  id: number;
  fullName: string;
  email: string;
  isAdmin: boolean;
  isVerified: boolean;
  memberSinceUtc: string;
}

export interface AppCurrency {
  id: number;
  code: string;
  name: string | null;
  isBase: boolean;
  rateToBase: number | null;
  rateValidFromUtc: string | null;
}

export interface ApplicationInfo {
  baseCurrencyCode: string;
  amountDecimals: number;
  currencies: AppCurrency[];
}

export interface SettingsData {
  account: SettingsAccount;
  preferences: Preferences;
  application: ApplicationInfo;
}

export interface ChangePasswordBody {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}