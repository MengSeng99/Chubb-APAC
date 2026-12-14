import {
  currencyForMarket,
  formatDate,
  formatDateTime,
  formatMoney,
  marketLabel,
  roleLabel,
  statusLabel
} from './format';

describe('format helpers', () => {
  describe('currencyForMarket', () => {
    it('maps each market to its currency', () => {
      expect(currencyForMarket('AU')).toBe('AUD');
      expect(currencyForMarket('SG')).toBe('SGD');
      expect(currencyForMarket('HK')).toBe('HKD');
      expect(currencyForMarket('MY')).toBe('MYR');
      expect(currencyForMarket('TH')).toBe('THB');
      expect(currencyForMarket('ID')).toBe('IDR');
    });

    it('falls back to AUD when the market is missing', () => {
      expect(currencyForMarket(null)).toBe('AUD');
      expect(currencyForMarket(undefined)).toBe('AUD');
    });
  });

  describe('formatMoney', () => {
    it('shows a dash when the amount is missing', () => {
      expect(formatMoney(null, 'AU')).toBe('—');
      expect(formatMoney(undefined, 'SG')).toBe('—');
    });

    it('shows the currency code for a single market', () => {
      const value = formatMoney(1200.5, 'SG');

      expect(value).toContain('SGD');
      expect(value).toContain('1,200.50');
    });

    it('shows no currency code for a mixed-currency total', () => {
      const value = formatMoney(5000, null);

      expect(value).not.toContain('SGD');
      expect(value).not.toContain('AUD');
      expect(value).toBe('5,000.00');
    });

    it('drops the decimals for IDR', () => {
      expect(formatMoney(2500000, 'ID')).not.toContain('.00');
    });
  });

  describe('statusLabel', () => {
    it('uses a readable label for the multi-word statuses', () => {
      expect(statusLabel('UnderReview')).toBe('Under review');
      expect(statusLabel('InformationRequired')).toBe('Awaiting information');
      expect(statusLabel('Assessment')).toBe('In assessment');
    });

    it('passes single-word statuses through', () => {
      expect(statusLabel('Submitted')).toBe('Submitted');
      expect(statusLabel('Settled')).toBe('Settled');
    });
  });

  describe('roleLabel', () => {
    it('uses a readable label for the officer role', () => {
      expect(roleLabel('ClaimsOfficer')).toBe('Claims officer');
    });

    it('passes other roles through', () => {
      expect(roleLabel('Manager')).toBe('Manager');
      expect(roleLabel('Claimant')).toBe('Claimant');
    });
  });

  describe('marketLabel', () => {
    it('names each market', () => {
      expect(marketLabel('AU')).toBe('Australia');
      expect(marketLabel('SG')).toBe('Singapore');
      expect(marketLabel('HK')).toBe('Hong Kong');
      expect(marketLabel('MY')).toBe('Malaysia');
      expect(marketLabel('TH')).toBe('Thailand');
      expect(marketLabel('ID')).toBe('Indonesia');
    });

    it('falls back to all markets', () => {
      expect(marketLabel(null)).toBe('All markets');
    });
  });

  describe('formatDate', () => {
    it('shows a dash when the date is missing', () => {
      expect(formatDate(null)).toBe('—');
      expect(formatDate('')).toBe('—');
    });

    it('formats a date as day, short month and year', () => {
      expect(formatDate('2026-02-03T10:15:00Z')).toBe('03 Feb 2026');
    });
  });

  describe('formatDateTime', () => {
    it('shows a dash when the date is missing', () => {
      expect(formatDateTime(undefined)).toBe('—');
    });

    it('includes the time', () => {
      expect(formatDateTime('2026-02-03T10:15:00Z')).toMatch(/^\d{2} \w{3} 2026, \d{2}:\d{2}$/);
    });
  });
});
