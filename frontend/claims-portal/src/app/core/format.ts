import { ClaimStatus, MarketCode, UserRole } from './models';

const CURRENCIES: Record<MarketCode, string> = {
  AU: 'AUD',
  SG: 'SGD',
  HK: 'HKD',
  MY: 'MYR',
  TH: 'THB',
  ID: 'IDR'
};

export function currencyForMarket(market: MarketCode | null | undefined): string {
  return market ? CURRENCIES[market] : 'AUD';
}

export function formatMoney(amount: number | null | undefined, market: MarketCode | null | undefined): string {
  if (amount === null || amount === undefined) {
    return '—';
  }

  // A null market means a mixed-currency portfolio total. Do not show a currency symbol:
  // the platform does not perform FX conversion.
  if (!market) {
    return new Intl.NumberFormat('en-SG', {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2
    }).format(amount);
  }

  return new Intl.NumberFormat('en-SG', {
    style: 'currency',
    currency: currencyForMarket(market),
    currencyDisplay: 'code',
    maximumFractionDigits: currencyForMarket(market) === 'IDR' ? 0 : 2
  }).format(amount);
}

export function statusLabel(status: ClaimStatus): string {
  switch (status) {
    case 'UnderReview':
      return 'Under review';
    case 'InformationRequired':
      return 'Awaiting information';
    case 'Assessment':
      return 'In assessment';
    default:
      return status;
  }
}

export function roleLabel(role: UserRole): string {
  switch (role) {
    case 'ClaimsOfficer':
      return 'Claims officer';
    default:
      return role;
  }
}

export function formatDate(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }

  return new Date(value).toLocaleDateString('en-GB', {
    day: '2-digit',
    month: 'short',
    year: 'numeric'
  });
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }

  return new Date(value).toLocaleString('en-GB', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  });
}

export function marketLabel(market: MarketCode | null | undefined): string {
  switch (market) {
    case 'AU':
      return 'Australia';
    case 'SG':
      return 'Singapore';
    case 'HK':
      return 'Hong Kong';
    case 'MY':
      return 'Malaysia';
    case 'TH':
      return 'Thailand';
    case 'ID':
      return 'Indonesia';
    default:
      return 'All markets';
  }
}
